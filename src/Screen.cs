using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Ridas.OreMonitor
{
    // Shared CPU atlas and scratch space. Only the final emissive map has to be uploaded.
    internal sealed class Atlas : IDisposable
    {
        public const int W=1152,H=704;
        sealed class Mark { public int W,H; public byte[] Alpha; }
        readonly Dictionary<string,Mark> marks=new Dictionary<string,Mark>();
        readonly Mark[] digits=new Mark[128];
        readonly Dictionary<string,Color32[]> icons=new Dictionary<string,Color32[]>();
        readonly Color32[] face, pixels=new Color32[W*H];
        static readonly Color32 gray=new Color32(181,198,207,255), amber=new Color32(255,155,15,255),
            white=new Color32(222,231,240,255), cyan=new Color32(16,213,239,255);
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        readonly AssetBundle resources;
        readonly Texture2D upload=new Texture2D(W,H,TextureFormat.RGBA32,false,false);
        public void Dispose() => Object.Destroy(upload);
        static Color32[] Decode(string path,int w,int h,byte[] png=null)
        {
            var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if(!ImageConversion.LoadImage(t,png??File.ReadAllBytes(path)) || t.width!=w || t.height!=h)
                    throw new InvalidDataException(path);
                return t.GetPixels32();
            }
            finally { Object.Destroy(t); }
        }
        public readonly Material Fade;
        public Atlas(string root,Material fade,AssetBundle resources)
        {
            this.resources=resources; Fade=fade;
            face=Decode(Path.Combine(root,"Face.png"),W,H);

            using var file=File.OpenRead(Path.Combine(root,"Marks.bin"));
            using var r=new BinaryReader(file);
            while(file.Position<file.Length)
            {
                string key=r.ReadString();
                var m=new Mark { W=r.ReadUInt16(), H=r.ReadUInt16() };
                if(m.W<1 || m.W>W || m.H<1 || m.H>H) throw new InvalidDataException(key);
                m.Alpha=r.ReadBytes(m.W*m.H);
                if(m.Alpha.Length!=m.W*m.H) throw new EndOfStreamException();
                marks.Add(key,m);
                if(key.Length==1 && key[0]<128) digits[key[0]]=m;
            }
        }
        static int U(int v) => (v*8+2)/5;
        static int Row(int y) => (H-1-y)*W;
        static Color32 Ink(Color32 c,int a) => new Color32((byte)(c.r*a/255),(byte)(c.g*a/255),(byte)(c.b*a/255),255);
        readonly Dictionary<int,Color32[]> inks=new Dictionary<int,Color32[]>();
        Color32[] Shades(Color32 colour)
        {
            int key=colour.r<<16|colour.g<<8|colour.b;
            if(!inks.TryGetValue(key,out var palette))
            {
                palette=new Color32[256];
                for(int i=0;i<256;i++) palette[i]=Ink(colour,i);
                inks.Add(key,palette);
            }
            return palette;
        }
        void Stamp(Mark m,int x,int y,int w,int h,Color32 ink)
        {
            var palette=Shades(ink);
            for(int j=0;j<h;j++)
            {
                int dst=Row(y+j)+x,src=j*m.H/h*m.W;
                int step=(m.W<<16)/w,pos=0;
                for(int i=0;i<w;i++,pos+=step)
                {
                    int a=m.Alpha[src+(pos>>16)];
                    if(a!=0) pixels[dst+i]=palette[a];
                }
            }
        }
        void Label(string key,int x,int y,Color32 c,bool right=false)
        {
            var m=marks[key];
            Stamp(m,U(x)-(right?m.W:0),U(y),m.W,m.H,c);
        }
        void Text(string text,int x,int y,int height,int limit,Color32 c)
        {
            if(text=="∞") { Label(text,x,y,c); return; }
            int sum=0;
            foreach(char ch in text) sum+=digits[ch].W;
            int h=U(height);
            double scale=Math.Min(h/117.0,(double)U(limit)/sum);
            int used=0;
            foreach(char ch in text)
            {
                Mark m=digits[ch];
                int left=(int)(used*scale);
                used+=m.W;
                Stamp(m,U(x)+left,U(y),(int)(used*scale)-left,h,c);
            }
        }
        void Ore(string key)
        {
            if(key==null) { Label("?",85,95,gray); return; }
            if(!icons.TryGetValue(key,out var a))
            {
                var source=resources.LoadAsset<TextAsset>("Icon_"+key);
                if(!source) throw new InvalidDataException("Missing ore icon "+key);
                var raw=Decode(key,256,256,source.bytes);
                a=new Color32[204*204];
                for(int j=0;j<204;j++)
                for(int i=0;i<204;i++)
                {
                    var c=raw[(255-(j*256+102)/204)*256+(i*256+102)/204];
                    // Composite over the approved face so transparent corners do not erase its outline.
                    var bg=face[Row(U(62)+j)+U(41)+i];
                    int inv=255-c.a;
                    a[j*204+i]=new Color32((byte)((c.r*c.a+bg.r*inv)/255),
                        (byte)((c.g*c.a+bg.g*inv)/255),(byte)((c.b*c.a+bg.b*inv)/255),255);
                }
                icons.Add(key,a);
            }
            for(int j=0;j<204;j++)
            {
                Array.Copy(a,j*204,pixels,Row(U(62)+j)+U(41),204);
            }
        }
        void Bar(double pct,Color32 c)
        {
            if(pct>100) return;
            if(pct<0) pct=0; // never disguise a refill as a full tank
            var dim=Ink(c,100);
            for(int j=U(228);j<U(262);j++)
            {
                int dst=Row(j);
                for(int i=U(46);i<U(558);i++)
                {
                    if(j<U(230) || j>=U(260) || i<U(48) || i>=U(556)) pixels[dst+i]=dim;
                    else if(i>=U(49) && i<U(555) && i-U(49)<pct*8.096 && ((i-U(49))*20)%810<749) pixels[dst+i]=c;
                }
            }
        }
        internal static string RateText(Reading r) => r.Rate<0?"---":r.Rate>0 && r.Rate<.1?"<0.1":r.Rate.ToString("#,0.#",Inv);
        public void Paint(RenderTexture t,Reading r,bool mips=true)
        {
            Array.Copy(face,pixels,face.Length);
            var state=r.State;
            Color32 colour=state==OreMonitorState.Scanning?white:state==OreMonitorState.Neutral?gray:OreMonitorSettings.Of(state).Led;
            Ore(OreCatalog.Icon(r.Kind));
            Label(OreCatalog.Name(r.Kind),197,55,amber);
            Label(r.Label,679,56,colour,true);
            bool finding=r.Quality==Quality.Finding;
            bool last=!finding && !r.Valid && r.Amount>=0;
            if(last) Label("LAST",198,102,gray);
            Text(finding || r.Amount<0?"--- ---":r.Amount.ToString("N0",Inv),197,116,80,274,last?gray:white);
            if(!finding && r.Baseline>0)
            {
                Label("BASE",494,111,gray);
                Text(r.Baseline.ToString("N0",Inv),493,138,47,186,gray);
            }
            else
            {
                Label("BASE",494,111,gray);
                Text("--- ---",493,138,47,186,gray);
            }
            var pct=r.Percent;
            string percent=r.PercentText;
            Text(percent,573,218,49,108,colour); Bar(pct,colour);
            Text(RateText(r),136,341,56,196,cyan);
            Text(r.Eta,466,341,54,211,state==OreMonitorState.Depleted?white:amber);
            upload.SetPixelData(pixels,0);
            upload.Apply(false,false);
            // Filter linear light on the GPU. Averaging encoded sRGB darkens fine type at distance.
            var previous=RenderTexture.active;
            try { Graphics.Blit(upload,t); if(mips) t.GenerateMips(); }
            finally { RenderTexture.active=previous; }
        }
    }

    public sealed class ScreenMap : IDisposable
    {
        public readonly Material Material;
        readonly RenderTexture texture;
        readonly Atlas atlas;
        Reading shown;
        bool painted;
        internal int Kept,Used; // last frame in which a monitor needed this screen, and in which it was in sight
        internal ScreenMap(Material source,Atlas atlas)
        {
            this.atlas=atlas;
            texture=new RenderTexture(Atlas.W,Atlas.H,0,RenderTextureFormat.RGB111110Float,RenderTextureReadWrite.Linear) {
                useMipMap=true,autoGenerateMips=false,
                name="Ore Monitor readout", wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=16 };
            texture.Create();
            Material=new Material(source){ name="Ore Monitor readout" };
            Material.SetTexture("_EmissiveColorMap",texture);
        }
        public bool Matches(Reading r) => painted && shown.Equals(r);
        const double Duration=.15;
        static readonly int PriorTex=Shader.PropertyToID("_PriorTex"), Transition=Shader.PropertyToID("_Transition");
        double began,drawn;
        RenderTexture prior,goal;
        Vector4 animation;
        public bool Animating => goal!=null;
        static int Width(Reading a) => a.Percent<=0 || a.Percent>100 ? 0 : (int)Math.Ceiling(a.Percent*8.096);
        static int Changes(Reading a,Reading b)
        {
            if(!b.Valid || a.Kind!=b.Kind) return 0;
            bool finding=a.Quality==Quality.Finding;
            int mask=0;
            if(finding || a.Amount!=b.Amount) mask|=1;
            if((finding && b.Baseline>0) || a.Baseline!=b.Baseline) mask|=2;
            if(a.PercentText!=b.PercentText) mask|=4;
            if(a.Rate!=b.Rate && Atlas.RateText(a)!=Atlas.RateText(b)) mask|=8;
            if(a.Eta!=b.Eta) mask|=16;
            if(a.Valid && a.Percent<=100 && b.Percent<=100 && Width(a)!=Width(b) &&
                b.State!=OreMonitorState.Depleted) mask|=32;
            if(mask!=0 && (!a.Valid || a.State!=b.State || !a.Working && a.Rate<0 || b.State==OreMonitorState.Scanning ||
                (b.Rate<=0 && a.Rate>0))) mask|=64;
            return mask;
        }
        static RenderTexture Temp() => RenderTexture.GetTemporary(Atlas.W,Atlas.H,0,RenderTextureFormat.RGB111110Float,RenderTextureReadWrite.Linear);
        public void Update(Reading r) => Update(r,double.NaN);
        public void Update(Reading r,double clock)
        {
            if(Matches(r)) { if(Animating) Advance(clock); return; }
            int mask=painted && !double.IsNaN(clock) ? Changes(shown,r) : 0;
            if(Animating) Advance(double.PositiveInfinity);
            if(mask==0)
            {
                // The verified rate can change without changing a single displayed glyph.
                if(!painted || double.IsNaN(clock) || !r.Valid || shown.State!=r.State || shown.Kind!=r.Kind || !shown.Valid)
                    atlas.Paint(texture,r);
            }
            else
            {
                began=clock; drawn=double.NegativeInfinity;
                animation=new Vector4(0,mask,Width(shown),Width(r));
                if((mask&64)==0 || (mask&32)!=0)
                {
                    prior=Temp(); Graphics.CopyTexture(texture,0,0,prior,0,0);
                }
                goal=Temp();
                atlas.Paint(goal,r,false);
                Advance(clock);
            }
            shown=r; painted=true;
        }
        // One GPU composite per changing shared screen, no per-frame glyph drawing or CPU upload.
        public void Advance(double clock)
        {
            if(!Animating || drawn==clock) return;
            drawn=clock;
            var prev=RenderTexture.active;
            try
            {
                double t=(clock-began)/Duration;
                if(!(t>=0 && t<1))
                {
                    Graphics.CopyTexture(goal,0,0,texture,0,0);
                    ReleaseTemps();
                }
                else
                {
                    animation.x=(float)t;
                    atlas.Fade.SetVector(Transition,animation);
                    atlas.Fade.SetTexture(PriorTex,prior);
                    Graphics.Blit(goal,texture,atlas.Fade);
                    atlas.Fade.SetTexture(PriorTex,null);
                    if(t>=.5 && prior && ((int)animation.y&32)==0)
                    { RenderTexture.ReleaseTemporary(prior); prior=null; }
                }
                texture.GenerateMips();
            }
            finally { RenderTexture.active=prev; }
        }
        void ReleaseTemps()
        {
            if(goal) RenderTexture.ReleaseTemporary(goal);
            if(prior) RenderTexture.ReleaseTemporary(prior);
            goal=prior=null;
        }
        public void Suspend()
        {
            if(Animating) { ReleaseTemps(); painted=false; }
        }
        public void Dispose() { ReleaseTemps(); Object.Destroy(Material); Object.Destroy(texture); }
    }
}
