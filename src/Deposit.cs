using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Globalization;

namespace Ridas.OreMonitor
{
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly long X,Y,Z;
        public Cell(long x,long y,long z) { X=x; Y=y; Z=z; }
        public Cell Next(int i) => new Cell(X+(i==0?1:i==1?-1:0),Y+(i==2?1:i==3?-1:0),Z+(i==4?1:i==5?-1:0));
        public bool Equals(Cell b) => X==b.X && Y==b.Y && Z==b.Z;
        public override bool Equals(object o) => o is Cell p && Equals(p);
        public override int GetHashCode() => unchecked((X.GetHashCode()*73856093 ^ Y.GetHashCode()*19349663) ^ Z.GetHashCode()*83492791);
    }
    public interface IVoxels
    {
        // false includes pending, absent and invalid cells. Air has a real type of 1.
        bool Read(Cell p, out ushort cube, out ushort units);
    }

    // A breadth-first tree. Bit i is set only when this cell first discovered neighbour i.
    // After completion it is immutable, including across a split. One byte per original member on disk.
    public sealed class Footprint
    {
        public const int Limit=65536;
        internal readonly List<Cell> Cells=new List<Cell>();
        internal readonly HashSet<Cell> Index=new HashSet<Cell>();
        readonly List<byte> links=new List<byte>();
        internal byte[] Tree;
        public int Count => Cells.Count;
        public Cell Root => Cells[0];
        public bool Contains(Cell p) => Index.Contains(p);
        internal Footprint(Cell root) { Add(root); }
        internal bool Add(Cell p)
        {
            if (Count>=Limit || !Index.Add(p)) return false;
            Cells.Add(p);
            return true;
        }
        internal void FinishCell(byte childBits)
        {
            links.Add(childBits);
            if (links.Count==Count) Tree=links.ToArray();
        }
        // DiskArchiver uses one fixed 983040-byte buffer for all entities in a segment.
        // Cache compressed links once on serialization, never compress in the render pump.
        internal const int MaxBytes=4096;
        volatile byte[] packed;
        internal byte[] Pack()
        {
            if(Tree.Length<=MaxBytes) return Tree;
            if(packed!=null) return packed;
            using var buffer=new MemoryStream();
            using(var deflate=new DeflateStream(buffer,CompressionLevel.Optimal,true))
                deflate.Write(Tree,0,Tree.Length);
            return packed=buffer.Length>MaxBytes ? Array.Empty<byte>() : buffer.ToArray();
        }
        internal void Write(BinaryWriter w,byte[] content)
        {
            w.Write(Root.X); w.Write(Root.Y); w.Write(Root.Z);
            w.Write(Tree.Length); w.Write((ushort)content.Length); w.Write(content);
        }
        internal static Footprint Read(BinaryReader r, Cell support)
        {
            var origin=new Cell(r.ReadInt64(),r.ReadInt64(),r.ReadInt64());
            int n=r.ReadInt32();
            if (n<1 || n>Limit || Math.Abs((decimal)origin.X-support.X)>=n ||
                Math.Abs((decimal)origin.Y-support.Y)>=n || Math.Abs((decimal)origin.Z-support.Z)>=n) throw new InvalidDataException();
            var map=new Footprint(origin);
            int length=r.ReadUInt16();
            if(length==0 || length>MaxBytes || (n<=MaxBytes && length!=n)) throw new InvalidDataException();
            var bytes=r.ReadBytes(length);
            if(bytes.Length!=length) throw new EndOfStreamException();
            if(n<=MaxBytes) map.Tree=bytes;
            else
            {
                using var ds=new DeflateStream(new MemoryStream(bytes),CompressionMode.Decompress);
                map.Tree=new BinaryReader(ds).ReadBytes(n);
                if(map.Tree.Length!=n || ds.ReadByte()!=-1) throw new InvalidDataException();
                map.packed=bytes;
            }
            for(int i=0;i<n;i++)
            {
                if (i>=map.Count || map.Tree[i]>63) throw new InvalidDataException();
                for(int j=0;j<6;j++) if ((map.Tree[i] & (1<<j))!=0 &&
                    (map.Count>=n || !map.Add(map.Cells[i].Next(j)))) throw new InvalidDataException();
            }
            if (map.Count!=n || !map.Contains(support)) throw new InvalidDataException();
            return map;
        }
    }

    // A reference is published atomically to the disk thread. No scene objects or rate history.
    public sealed class Record
    {
        public readonly ushort Kind;
        public readonly long Baseline, Last;
        public readonly Footprint Map;
        public readonly bool Lost;
        public Record(ushort kind=0,Footprint map=null,long baseline=0,long last=-1,bool lost=false)
        { Kind=kind; Map=map; Baseline=baseline; Last=last; Lost=lost; }
        public void Write(BinaryWriter w)
        {
            bool room=!w.BaseStream.CanSeek || w.BaseStream.Position<524288;
            var bytes=room?Map?.Pack():null;
            bool keep=bytes!=null && bytes.Length>0;
            w.Write(Kind); w.Write(Lost || (Map!=null && !keep)); w.Write(keep);
            w.Write(Baseline); w.Write(Last);
            if(keep) Map.Write(w,bytes);
        }
        public static Record Read(BinaryReader r,Cell support)
        {
            ushort kind=r.ReadUInt16(); bool lost=r.ReadBoolean();
            bool hasMap=r.ReadBoolean();
            long b=r.ReadInt64(),q=r.ReadInt64();
            if(!hasMap)
            {
                if(!lost && (b!=0 || q!=-1)) throw new InvalidDataException();
                return new Record(kind,null,b,q,lost);
            }
            var f=Footprint.Read(r,support);
            long max=(long)f.Count*ushort.MaxValue;
            if (OreCatalog.Key(kind)==null || b<=0 || b>max || q<0 || q>max) throw new InvalidDataException();
            return new Record(kind,f,b,q,lost);
        }
    }

    public enum Quality { Finding, Sampling, Complete, Stale, Conflict, Limit, Unknown }
    public readonly struct Reading : IEquatable<Reading>
    {
        public readonly ushort Kind;
        public readonly Quality Quality;
        public readonly long Amount, Baseline;
        public readonly double Rate; // -1 means unavailable
        public bool Valid => Quality==Quality.Complete || Quality==Quality.Sampling;
        public double Percent => !Valid || Baseline<=0 ? -1 : Amount*100.0/Baseline;
        // Working keeps the RESUMING session alive through brief interruptions. Extracting
        // is the most recent progress signal, so an animation can stop without changing state.
        public readonly bool Working, Extracting;
        internal readonly bool Intermittent;
        public string PercentText
        {
            get
            {
                if(!Valid || Baseline<=0) return "---%";
                decimal p=100m*Amount/Baseline;
                if(Amount>0 && p<.01m) return "<0.01%";
                if(Amount<Baseline && p>99.99m) return ">99.99%";
                if(Amount>Baseline && p<100.01m) return ">100.00%";
                return p.ToString("0.00",CultureInfo.InvariantCulture)+"%";
            }
        }
        public OreMonitorState State => Quality==Quality.Finding ? OreMonitorState.Scanning :
            !Valid ? OreMonitorState.Neutral :
            Amount==0 ? OreMonitorState.Depleted :
            Baseline>0 && Amount<=Baseline/20 ? OreMonitorState.LowResource :
            // Extraction is proven but no reliable rate exists yet, after a stop or when the measurement had to begin again.
            Rate>0 ? OreMonitorState.Active : Working ? OreMonitorState.Resuming : Rate==0 ? OreMonitorState.Paused : OreMonitorState.Scanning;
        public string Label => State==OreMonitorState.Scanning ? "SCANNING" : State==OreMonitorState.Resuming ? "RESUMING" : State!=OreMonitorState.Neutral ? OreMonitorSettings.Of(State).Label :
            Quality switch { Quality.Finding=>"SCANNING",Quality.Sampling=>"MEASURING",Quality.Stale=>"STALE",
                Quality.Conflict=>"CHANGED", Quality.Limit=>"SCAN LIMIT", _=>"UNAVAILABLE" };
        public string Eta
        {
            get
            {
                if(!Valid) return "---";
                if(Amount==0) return "0 min";
                if(Rate==0) return "∞";
                if(!(Rate>0) || double.IsInfinity(Rate)) return "---";
                double mins=Math.Ceiling(Amount/Rate);
                if (mins>=long.MaxValue) return "---";
                return ((long)mins/60).ToString(CultureInfo.InvariantCulture)+"h "+((long)mins%60).ToString("00",CultureInfo.InvariantCulture)+"m";
            }
        }
        public Reading(ushort kind, Quality quality, long amount=-1,long baseline=0,double rate=-1,bool working=false)
            : this(kind,quality,amount,baseline,rate,working,working || rate>0,false) { }
        internal Reading(ushort kind, Quality quality,long amount,long baseline,double rate,bool working,bool extracting,bool intermittent)
        {
            Kind=kind; Amount=amount; Baseline=baseline; Working=working;
            Quality=amount<0 && (quality==Quality.Complete || quality==Quality.Sampling) ? Quality.Unknown : quality;
            Rate=(Quality!=Quality.Complete && Quality!=Quality.Sampling) ? -1 :
                amount==0 ? 0 : rate>=0 && !double.IsInfinity(rate) ? rate : -1;
            Extracting=extracting && amount>0 && (Quality==Quality.Complete || Quality==Quality.Sampling);
            Intermittent=intermittent;
        }
        public bool Equals(Reading b) => Kind==b.Kind && Amount==b.Amount && Baseline==b.Baseline && Rate==b.Rate &&
            Working==b.Working && Extracting==b.Extracting && Intermittent==b.Intermittent && Quality==b.Quality;
    }

    // Loss per minute. Every native extractor takes its ore once per run of its timer (OreExtractor), so only a span of whole runs
    // holds the same number of cuts from every machine: one run while the history is young, then two, the approved minute.
    // A run is 150 updates of 200 ms, but their thread counts 200 ms however long it slept (LowFrequencyThread). Measured on the clock of
    // the monitor it took 29.88 to 29.90 s. A crowded factory needs longer, so any length between these two limits has to give the same rate.
    internal sealed class Window
    {
        const double Cycle=30, Shortest=29.6, Longest=30.6;
        const int Size=128, Mask=Size-1;
        readonly double[] time=new double[Size];
        readonly long[] value=new long[Size];
        int head,count;
        double due=double.NaN;
        public void Reset() { head=count=0; due=double.NaN; }
        public double Sample(double now,long amount,double maxGap)
        {
            int prev=(head+count-1)&Mask;
            if(count>0 && (now<=time[prev] || now-time[prev]>maxGap || amount>value[prev])) Reset();
            // Keep one sample from the beginning of the longest span or just before it.
            while(count>1 && now-time[(head+1)&Mask]>=2*Longest) { head=(head+1)&Mask; count--; }
            if(count>=Size) Reset();
            int i=(head+count++)&Mask;
            time[i]=now; value[i]=amount;
            double age=now-time[head];
            int runs=age>=2*Longest ? 2 : 1;
            if(age<runs*Longest) return -1;
            // The span began somewhere between these two samples. If nothing was cut there, the loss since then is exact for every length of
            // a run. If something was, wait for a better moment. A crowded deposit may never have one, but there one cut hardly matters.
            int from=head, to;
            while(now-time[(from+1)&Mask]>=runs*Longest) from=(from+1)&Mask;
            for(to=from;now-time[to]>runs*Shortest;) to=(to+1)&Mask;
            if(double.IsNaN(due)) due=now+Cycle;
            if(value[from]!=value[to] && now<due) return -1;
            due=now+Cycle;
            return ((value[from]+value[to])*.5-amount)*2/runs;
        }
    }
}
