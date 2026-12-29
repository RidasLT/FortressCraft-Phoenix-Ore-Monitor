// Read-only reader for the game's data.unity3d (UnityFS v8, LZ4/LZ4HC) and Unity 6 serialized files.
// The game archive is opened with FileAccess.Read and never written. Output goes to build/R2.
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

static class Program
{
    static int Main(string[] a)
    {
        if (a.Length < 2) { Console.WriteLine("nodes|extract|objects|names <archive or file> ..."); return 2; }
        switch (a[0])
        {
            case "nodes":
                using (var fs = new Archive(a[1]))
                    foreach (var n in fs.Nodes) Console.WriteLine($"{n.Size,14} {n.Offset,14} {n.Flags} {n.Path}");
                return 0;
            case "extract":
                using (var fs = new Archive(a[1]))
                    foreach (string wanted in a.Skip(3))
                        foreach (var n in fs.Nodes.Where(x => x.Path == wanted))
                            fs.Save(n, Path.Combine(a[2], n.Path.Replace('/', '_')));
                return 0;
            case "objects":
                {
                    var s = new Serialized(a[1]);
                    Console.WriteLine($"{s.Version} {s.Unity} objects={s.Objects.Count} types={s.Types.Count} tree={s.Tree}");
                    foreach (var g in s.Objects.GroupBy(o => s.Types[o.Type].Class).OrderBy(g => g.Key))
                        Console.WriteLine($"class {g.Key,6} count {g.Count(),7} bytes {g.Sum(x => (long)x.Size),12}");
                    for (int i = 0; i < s.Externals.Count; i++) Console.WriteLine($"external {i + 1} {s.Externals[i]}");
                    return 0;
                }
            case "names":
                {
                    // names <file> <class> [filter]
                    var s = new Serialized(a[1]); int cls = int.Parse(a[2]); string f = a.Length > 3 ? a[3] : "";
                    foreach (var o in s.Objects.Where(o => s.Types[o.Type].Class == cls))
                    {
                        string name = s.Name(o, cls);
                        if (name.Contains(f, StringComparison.OrdinalIgnoreCase)) Console.WriteLine($"{o.Id} {o.Size} {name}");
                    }
                    return 0;
                }
            case "dump":
                {
                    // dump <file> <pathId> <out>
                    var s = new Serialized(a[1]); long id = long.Parse(a[2]);
                    var o = s.Objects.Single(x => x.Id == id);
                    File.WriteAllBytes(a[3], s.Data.AsSpan((int)o.Start, (int)o.Size).ToArray());
                    Console.WriteLine($"class {s.Types[o.Type].Class} size {o.Size}");
                    return 0;
                }
        }
        return 2;
    }
}

sealed class Archive : IDisposable
{
    public record struct Node(string Path, long Offset, long Size, uint Flags);
    record struct Block(long From, long To, int Raw, int Packed, int Kind);
    readonly SafeFileHandle file;
    readonly List<Block> blocks = new();
    public readonly List<Node> Nodes = new();

    public Archive(string path)
    {
        file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var head = new byte[512]; RandomAccess.Read(file, head, 0);
        int p = 0;
        string Str() { int q = Array.IndexOf(head, (byte)0, p); string s = Encoding.ASCII.GetString(head, p, q - p); p = q + 1; return s; }
        uint U32() { uint v = BinaryPrimitives.ReadUInt32BigEndian(head.AsSpan(p)); p += 4; return v; }
        if (Str() != "UnityFS") throw new InvalidDataException("not UnityFS");
        uint version = U32(); Str(); Str(); long total = BinaryPrimitives.ReadInt64BigEndian(head.AsSpan(p)); p += 8;
        uint packed = U32(), raw = U32(), flags = U32();
        if (total != RandomAccess.GetLength(file)) throw new InvalidDataException("size");
        if (version >= 7) p = (p + 15) & ~15;
        long at = (flags & 0x80) != 0 ? total - packed : p;
        var info = Unpack(ReadAt(at, (int)packed), (int)raw, (int)(flags & 0x3f));
        long data = (flags & 0x80) != 0 ? p : p + packed;
        if ((flags & 0x200) != 0) data = (data + 15) & ~15L;
        int i = 16;
        int n = BinaryPrimitives.ReadInt32BigEndian(info.AsSpan(i)); i += 4;
        long u = 0, c = data;
        for (int k = 0; k < n; k++)
        {
            int ur = BinaryPrimitives.ReadInt32BigEndian(info.AsSpan(i)), pr = BinaryPrimitives.ReadInt32BigEndian(info.AsSpan(i + 4));
            int fl = BinaryPrimitives.ReadUInt16BigEndian(info.AsSpan(i + 8)); i += 10;
            blocks.Add(new Block(u, c, ur, pr, fl & 0x3f)); u += ur; c += pr;
        }
        n = BinaryPrimitives.ReadInt32BigEndian(info.AsSpan(i)); i += 4;
        for (int k = 0; k < n; k++)
        {
            long off = BinaryPrimitives.ReadInt64BigEndian(info.AsSpan(i)), size = BinaryPrimitives.ReadInt64BigEndian(info.AsSpan(i + 8));
            uint fl = BinaryPrimitives.ReadUInt32BigEndian(info.AsSpan(i + 16)); i += 20;
            int q = Array.IndexOf(info, (byte)0, i); Nodes.Add(new Node(Encoding.UTF8.GetString(info, i, q - i), off, size, fl)); i = q + 1;
        }
    }

    byte[] ReadAt(long at, int size)
    {
        var b = new byte[size]; int got = 0;
        while (got < size) { int r = RandomAccess.Read(file, b.AsSpan(got), at + got); if (r <= 0) throw new EndOfStreamException(); got += r; }
        return b;
    }

    static byte[] Unpack(byte[] src, int size, int kind)
    {
        if (kind == 0) return src;
        if (kind != 2 && kind != 3) throw new NotSupportedException("compression " + kind);
        var dst = new byte[size]; int s = 0, d = 0;
        while (true)
        {
            int token = src[s++], lit = token >> 4;
            if (lit == 15) { int x; do { x = src[s++]; lit += x; } while (x == 255); }
            Buffer.BlockCopy(src, s, dst, d, lit); s += lit; d += lit;
            if (s >= src.Length) break;
            int off = src[s] | src[s + 1] << 8; s += 2;
            int len = (token & 15); if (len == 15) { int x; do { x = src[s++]; len += x; } while (x == 255); }
            len += 4; int from = d - off;
            if (off >= len) { Buffer.BlockCopy(dst, from, dst, d, len); d += len; }
            else for (int k = 0; k < len; k++) dst[d++] = dst[from++];
        }
        if (d != size) throw new InvalidDataException("LZ4 size");
        return dst;
    }

    public void Save(Node node, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        long end = node.Offset + node.Size;
        var need = blocks.Where(b => b.From < end && b.From + b.Raw > node.Offset).ToArray();
        using var o = File.OpenHandle(target, FileMode.Create, FileAccess.Write, FileShare.None, FileOptions.None, node.Size);
        Parallel.ForEach(need, new ParallelOptions { MaxDegreeOfParallelism = 8 }, b =>
        {
            var data = Unpack(ReadAt(b.To, b.Packed), b.Raw, b.Kind);
            long from = Math.Max(b.From, node.Offset), to = Math.Min(b.From + b.Raw, end);
            RandomAccess.Write(o, data.AsSpan((int)(from - b.From), (int)(to - from)), from - node.Offset);
        });
        Console.WriteLine($"{node.Path} -> {target} {node.Size} bytes, {need.Length} blocks");
    }

    public void Dispose() => file.Dispose();
}

sealed class Serialized
{
    public record struct Obj(long Id, long Start, uint Size, int Type);
    public record struct TypeInfo(int Class, short Script);
    public readonly byte[] Data; public readonly uint Version; public readonly string Unity; public readonly bool Tree;
    public readonly List<TypeInfo> Types = new(); public readonly List<Obj> Objects = new();
    public readonly List<(int File, long Id)> Scripts = new(); public readonly List<string> Externals = new();
    int p;
    int I32() { int v = BinaryPrimitives.ReadInt32LittleEndian(Data.AsSpan(p)); p += 4; return v; }
    long I64() { long v = BinaryPrimitives.ReadInt64LittleEndian(Data.AsSpan(p)); p += 8; return v; }
    string Str() { int q = Array.IndexOf(Data, (byte)0, p); string s = Encoding.UTF8.GetString(Data, p, q - p); p = q + 1; return s; }

    public Serialized(string path)
    {
        Data = File.ReadAllBytes(path);
        Version = BinaryPrimitives.ReadUInt32BigEndian(Data.AsSpan(8));
        if (Version < 22) throw new NotSupportedException("serialized version " + Version);
        long dataOffset = BinaryPrimitives.ReadInt64BigEndian(Data.AsSpan(32));
        if (Data[16] != 0) throw new NotSupportedException("big endian");
        p = 48; Unity = Str(); I32(); Tree = Data[p++] != 0;
        int n = I32();
        for (int i = 0; i < n; i++)
        {
            int cls = I32(); p++; short script = BinaryPrimitives.ReadInt16LittleEndian(Data.AsSpan(p)); p += 2;
            if (cls == 114) p += 16;
            p += 16;
            if (Tree) { int nodes = I32(), strings = I32(); p += nodes * 32 + strings; int deps = I32(); p += deps * 4; }
            Types.Add(new TypeInfo(cls, script));
        }
        n = I32();
        for (int i = 0; i < n; i++)
        {
            p = (p + 3) & ~3; long id = I64(), start = I64(); uint size = (uint)I32(); int type = I32();
            Objects.Add(new Obj(id, dataOffset + start, size, type));
        }
        n = I32();
        for (int i = 0; i < n; i++) { int f = I32(); p = (p + 3) & ~3; Scripts.Add((f, I64())); }
        n = I32();
        for (int i = 0; i < n; i++) { Str(); p += 16; I32(); Externals.Add(Str()); }
    }

    public string Name(Obj o, int cls)
    {
        // MonoBehaviour: PPtr GameObject, enabled, PPtr script, name. Named assets start with the name.
        int at = (int)o.Start + (cls == 114 ? 12 + 4 + 12 : 0);
        if (cls == 1) { int comps = BinaryPrimitives.ReadInt32LittleEndian(Data.AsSpan(at)); at += 4 + comps * 12 + 4; }
        if (at + 4 > Data.Length) return "?";
        int len = BinaryPrimitives.ReadInt32LittleEndian(Data.AsSpan(at));
        return len is < 0 or > 4096 || at + 4 + len > Data.Length ? "?" : Encoding.UTF8.GetString(Data, at + 4, len);
    }
}
