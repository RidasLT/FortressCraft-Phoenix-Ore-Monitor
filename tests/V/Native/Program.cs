using System.Reflection;
using System.Runtime.Loader;
using System.Xml.Linq;
using System.Xml.Serialization;
using UnityEngine;

// Contracts of one extracted package against the installed game's own assemblies. Never starts the game.
// args: game folder, package folder (…/Ridas.OreMonitor/1), dev.5 package folder for save compatibility
class Program
{
    const string Version = "0.5.0";
    static int passed, failed;
    static int Main(string[] args)
    {
        var managed = Path.Combine(args[0], "FortressCraftPhoenix_Data", "Managed");
        AssemblyLoadContext.Default.Resolving += (ctx, name) =>
        {
            var path = Path.Combine(managed, name.Name + ".dll");
            return File.Exists(path) && !name.Name.StartsWith("System") ? ctx.LoadFromAssemblyPath(path) : null;
        };
        Run(Path.Combine(args[0], "Default", "Data"), Path.GetFullPath(args[1]), Path.GetFullPath(args[2]));
        System.Console.WriteLine($"RESULT {passed} passed, {failed} failed");
        return failed;
    }
    static void Check(string what, bool ok) { if (ok) passed++; else failed++; System.Console.WriteLine((ok ? "PASS " : "FAIL ") + what); }
    static void Check(string what, Func<bool> test)
    {
        try { Check(what, test()); }
        catch (Exception e) { Check($"{what}  [{(e.InnerException ?? e).GetType().Name}: {(e.InnerException ?? e).Message.Split('\n')[0]}]", false); }
    }
    static T Parse<T>(string path)
    {
        using var f = File.OpenRead(path);
        var xs = new XmlSerializer(typeof(T));
        xs.UnknownElement += (s, e) => throw new Exception("Unrecognized " + e.Element.Name);
        xs.Deserialize(f);
        return (T)XMLParser.ReadXML(path, typeof(T));
    }
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static object Get(object target, string member)
    {
        var type = target as Type ?? target.GetType(); var self = target is Type ? null : target;
        var f = type.GetField(member, Any); if (f != null) return f.IsLiteral ? f.GetRawConstantValue() : f.GetValue(self);
        var p = type.GetProperty(member, Any); if (p != null) return p.GetValue(self);
        throw new MissingMemberException(type.Name, member);
    }
    static object Call(Type type, string method, params object[] a) => (type.GetMethod(method, Any) ?? throw new MissingMethodException(type.Name, method)).Invoke(null, a);

    static void Run(string data, string dir, string dev5)
    {
        // ---- Loader and package
        var mod = Parse<ModConfiguration>(dir + "/mod.config");
        var version = new DirectoryInfo(dir);
        Check("native ModConfiguration with integer version 1", mod.Id == "Ridas.OreMonitor" && mod.Name == "Ore Monitor" && mod.Version == 1 && !mod.IsLocalMod && !mod.IsServerOnlyMod);
        Check("numeric package root and plugin file name", version.Name == "1" && version.Parent.Name == mod.Id && File.Exists(dir + "/plugin_Ridas.OreMonitor.dll"));
        var expected = new[] { "BlockPreview/Ridas.OreMonitor.png", "OreMonitor/Menu_256.png", "OreMonitor/oremonitor_assets", "Xml/Items.xml", "Xml/ManufacturerRecipes.xml", "Xml/TerrainData.xml", "mod.config", "plugin_Ridas.OreMonitor.dll" };
        var extra=new[] { "OreMonitor/oremonitor_fade","OreMonitor/Marks.bin","OreMonitor/Face.png" };
        Check("only 11 runtime files including bundled icons", Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(dir, f).Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal).SequenceEqual(expected.Concat(extra).OrderBy(f=>f,StringComparer.Ordinal)));
        var mods = version.Parent.Parent.FullName;
        if (!mods.StartsWith(Path.GetFullPath("build/V") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new Exception("not a local test directory");
        typeof(ModManager).GetField("mCachedModPath", Any).SetValue(null, mods);
        Check("native GetLatestVersionForMod and HasPlugins", ModManager.GetLatestVersionForMod(mod.Id) == 1 && ModManager.HasPlugins(mod.Id));
        Check("not a client-only mod", !ModManager.LoadModConfiguration(mod.Id, mod.Version, true));
        mod.Path = version.FullName; ModManager.mModConfigurations.Mods.Add(mod); ModManager.LoadBlockPreviewIconData();
        var icon = ModManager.mBlockPreviewDataByKey[mod.Id];
        Check("native BlockPreview icon is a 64x64 RGBA PNG", icon[25] == 6 && icon[18] == 0 && icon[19] == 64 && icon[22] == 0 && icon[23] == 64);
        Check("approved inventory icon unchanged", icon.SequenceEqual(File.ReadAllBytes(dev5 + "/BlockPreview/Ridas.OreMonitor.png")));

        // ---- Items, block, recipe: unchanged and confirmed by the owner in dev.5
        foreach (var x in new[] { "Items", "TerrainData", "ManufacturerRecipes" })
            Check("only description may change: " + x, () => {
                var a=XDocument.Load($"{dir}/Xml/{x}.xml"); var b=XDocument.Load($"{dev5}/Xml/{x}.xml");
                if(a.Descendants("Description").Any(z=>z.Value.Contains("DEMO"))) return false;
                a.Descendants("Description").Remove(); b.Descendants("Description").Remove();
                return XNode.DeepEquals(a,b);
            });
        var block = Parse<OverrideTerrainDataEntry[]>(dir + "/Xml/TerrainData.xml").Single().ToStandardFormat();
        var item = Parse<List<OverrideItemEntry>>(dir + "/Xml/Items.xml").Single().ToStandardFormat();
        var recipe = Parse<List<OverrideCraftData>>(dir + "/Xml/ManufacturerRecipes.xml").Single().ToStandardFormat();
        Check("custom item places the block, digging returns one item", item.ItemAction == ItemActions.Custom && item.Type == ItemType.ItemStack && item.Key == recipe.CraftedKey && item.Key == block.TypeDroppedOnDig && block.ItemDroppedOnDig && block.QuantityDroppedOnDig == 1 && block.hasEntity && block.hasObject);
        var copper = Parse<List<ItemEntry>>(data + "/Items.xml").Single(i => i.Key == "CopperBar");
        Check("1 Copper Bar -> 1 Ore Monitor, Manufacturing Plant only, no research or scan", recipe.Costs.Count == 1 && recipe.Costs[0].Key == copper.Key && recipe.Costs[0].Amount == 1 && recipe.CraftedAmount == 1 && !recipe.CanCraftAnywhere && recipe.RequiredModule == eManufacturingPlantModule.None && recipe.ResearchCost == 0 && (recipe.ResearchRequirements?.Count ?? 0) == 0 && (recipe.ScanRequirements?.Count ?? 0) == 0);
        Check("the game has the Manufacturer recipe set", XDocument.Load(data + "/RecipeSets.xml").Descendants("RecipeSet").Any(x => (string)x.Element("Id") == "Manufacturer" && (string)x.Element("FileName") == "ManufacturerRecipes.xml"));
        var mappings = new ModMappings(); mappings.Distribute();
        item.ItemID = mappings.NextFreeItemId; block.CubeType = mappings.NextFreeCubeType;
        ItemEntry.mEntriesByKey[copper.Key] = copper; ItemEntry.mEntriesByKey[item.Key] = item;
        var list = new List<CraftData> { recipe }; CraftData.LinkEntries(list, "Manufacturer");
        ItemEntry.mEntries = new ItemEntry[item.ItemID + 1]; ItemEntry.mEntries[item.ItemID] = item; ItemEntry.mEntries[copper.ItemID] = copper; ItemEntry.mbEntriesLoaded = true;
        TerrainData.mEntries = new TerrainDataEntry[65535]; TerrainData.mEntriesByKey = new(); TerrainData.mEntryValuesByKey = new();
        TerrainData.mEntries[block.CubeType] = block; TerrainData.mEntriesByKey.Add(block.Key, block); block.SetParent(); TerrainData.mbEntriesLoaded = true;
        CubeHelper.mabIsCubeTypeCustom = new bool[65535]; CubeHelper.mabHasObject = new bool[65535]; CubeHelper.mabHasEntity = new bool[65535]; CubeHelper.maCategory = new MaterialCategories[65535];
        CubeHelper.mabHasObject[block.CubeType] = CubeHelper.HasObjectOld(block.CubeType); CubeHelper.mabHasEntity[block.CubeType] = CubeHelper.HasEntityOld(block.CubeType);
        var crafted = ItemManager.SpawnItem(recipe); var returned = TerrainData.GetCubeDropType(block.CubeType, block.DefaultValue);
        Check("game crafts one stackable monitor with its icon key", crafted is ItemStack && crafted.mnItemID == item.ItemID && crafted.GetAmount() == 1 && ItemManager.GetItemIcon(crafted) == mod.Id);
        Check("selectable oriented block that drops one reusable monitor", CubeHelper.IsCubeSelectable(block.CubeType) && CubeHelper.HasEntity(block.CubeType) && CubeHelper.UsesFlags(block.CubeType) && BuildPermissionScript.ShouldDropBlock(block.CubeType) && returned.mnItemID == crafted.mnItemID && returned.GetAmount() == 1);

        // ---- Plugin identity
        var plugin = AssemblyLoadContext.Default.LoadFromAssemblyPath(dir + "/plugin_Ridas.OreMonitor.dll");
        var entry = plugin.GetTypes().Single(t => t.IsSubclassOf(typeof(FortressCraftMod)));
        Type T(string name) => plugin.GetType("Ridas.OreMonitor." + name) ?? throw new TypeLoadException("no type " + name);
        Check("plugin discovery, assembly identity and namespace", entry.FullName == "Ridas.OreMonitor.OreMonitorMod" && plugin.GetName().Name == mod.Id && plugin.GetCustomAttribute<AssemblyCompanyAttribute>().Company == "Ridas");
        Check("one version everywhere: assembly, settings, mod description", () => plugin.GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion.Split('+')[0] == Version && (string)Get(T("OreMonitorSettings"), "Version") == Version && mod.Description.Contains(Version));
        Check("plugin pins this exact asset bundle", () => { using var s = File.OpenRead(dir + "/OreMonitor/oremonitor_assets"); return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(s)) == (string)Get(T("BundleIdentity"), "Sha256"); });

        // ---- Ore only
        var ore = (Func<ushort, bool>)entry.GetMethod("IsOre").CreateDelegate(typeof(Func<ushort, bool>));
        var terrain = (TerrainDataEntry[])XMLParser.ReadXML(data + "/TerrainData.xml", typeof(TerrainDataEntry[]));
        foreach (var e in terrain) { TerrainData.mEntries[e.CubeType] = e; CubeHelper.maCategory[e.CubeType] = e.Category; }
        var accepted = terrain.Where(e => ore(e.CubeType)).ToList();
        Check($"accepts {accepted.Count} real ores of {terrain.Length} blocks: {string.Join(",", accepted.Select(e => e.Key))}", accepted.Any(e => e.Key == "CopperOre") && accepted.All(e => e.Category == MaterialCategories.Ore && !e.hasEntity) && !ore(block.CubeType));
        var denied = terrain.Where(e => new[] { "Rock", "Bedrock", "ConcreteWall", "SuperHardRock", "ReinforcedRock", "ManufacturingPlant_Base", "ConstructionCrate", "Torch" }.Contains(e.Key)).ToList();
        Check("refuses rock, buildings, machines, torch, invalid ID", denied.Count == 8 && denied.All(e => !ore(e.CubeType)) && !ore(ushort.MaxValue) && !ore(1));

        Check("all 17 verified voxel names match native XML",accepted.Count==17 && accepted.All(e=>(string)Call(T("OreCatalog"),"Name",e.CubeType)==e.Name.ToUpperInvariant()));
        foreach(var p in new Dictionary<ushort,string>{{84,"Iron"},{85,"Lithium"},{86,"Gold"},{87,"Coal"},{88,"Copper"},{89,"Tin"},{90,"Chromium"},{91,"Molybdenum"},{150,"Nickel"},{151,"Titanium"},{152,"Diamond"}})
            Check("icon "+p.Key+" -> "+p.Value,ore(p.Key) && (string)Call(T("OreCatalog"),"Icon",p.Key)==p.Value);
        Check("native raw output variants are not deposit blocks",new ushort[]{88,89,84,85,86,150,151}.Select((c,i)=>OreExtractor.ConvertToRawOre(c)==1300+i && !ore((ushort)(1300+i))).All(x=>x));
        Check("unknown has no icon",Call(T("OreCatalog"),"Icon",(ushort)5000)==null);
        // ---- Work order numbers
        object State(string name) => ((Array)Get(T("OreMonitorSettings"), "States")).GetValue(Convert.ToInt32(Enum.Parse(T("OreMonitorState"), name)));
        foreach (var (name, range, interval, volume, led) in new[] { ("Active", 5f, 0f, 1f, "39FF14"), ("Paused", 20f, 30f, 1f, null), ("LowResource", 20f, 15f, 1f, null), ("Depleted", 20f, 5f, 1f, null) })
            Check($"state {name}: {range} m, {(interval == 0 ? "loop" : interval + " s")}, {volume:P1}", () => { var s = State(name); var c = (Color32)Get(s, "Led"); return (float)Get(s, "Range") == range && (float)Get(s, "Interval") == interval && (float)Get(s, "Volume") == volume && (led == null || $"{c.r:X2}{c.g:X2}{c.b:X2}" == led); });
        Check("LED base colours: yellow paused, red low resource, depleted begins with white", () => { Color32 y = (Color32)Get(State("Paused"), "Led"), r = (Color32)Get(State("LowResource"), "Led"), w = (Color32)Get(State("Depleted"), "Led"); return y.r > 200 && y.g > 150 && y.b < 60 && r.r > 200 && r.g < 60 && r.b < 60 && Math.Min(w.r, Math.Min(w.g, w.b)) > 200; });
        Check("display clear until 10 m, switched off from 35 m", () => (float)Get(T("OreMonitorSettings"), "DisplayClearUntil") == 10 && (float)Get(T("OreMonitorSettings"), "DisplayDarkFrom") == 35);

        // ---- Six faces and upright text
        var place = T("OreMonitorPlacement"); var faces = new byte[] { 1, 2, 4, 8, 16, 32 };
        Vector3 Normal(byte f) => (Vector3)Call(place, "Normal", (int)f);
        Check("six different outward normals", faces.Select(Normal).Distinct().Count() == 6 && faces.All(f => Normal(f).sqrMagnitude == 1));
        Check("no placement when the picked face does not match the cell offset", faces.All(f => { var n = Normal(f); return (bool)Call(place, "Allowed", true, true, (int)f, (long)n.x, (long)n.y, (long)n.z) && !(bool)Call(place, "Allowed", true, true, (int)f, -(long)n.x, -(long)n.y, -(long)n.z) && !(bool)Call(place, "Allowed", false, true, (int)f, (long)n.x, (long)n.y, (long)n.z) && !(bool)Call(place, "Allowed", true, false, (int)f, (long)n.x, (long)n.y, (long)n.z); }));
        Check("back plate lies on the ore face, one block cell", faces.All(f => (Vector3)Call(place, "Pivot", new Vector3(7, 8, 9), Normal(f)) == new Vector3(7.5f, 8.5f, 9.5f) - Normal(f) * .5f));
        Vector3 Up(byte f, int yaw) => (Vector3)Call(place, "Up", Normal(f), yaw);
        Check("text is upright on walls", () => faces.Where(f => Normal(f).y == 0).All(f => Up(f, 0) == Vector3.up && (int)Call(place, "Yaw", Normal(f), new Vector3(.3f, .9f, .1f)) == 0));
        Check("four quarter turns stay in the face plane", () => faces.All(f => Enumerable.Range(0, 4).Select(k => Up(f, k)).Distinct().Count() == 4 && Enumerable.Range(0, 4).All(k => Vector3.Dot(Up(f, k), Normal(f)) == 0 && Up(f, k).sqrMagnitude == 1)));
        Check("native clockwise step turns the text clockwise for the viewer", () => faces.All(f => Vector3.Cross(Normal(f), Up(f, 1)) == Up(f, 0)));
        Check("top and bottom: text faces the player from all four sides", () => new byte[] { 1, 2 }.All(f => new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }.All(look =>
        {
            // Looking down at a top face the view's up vector leans forward, looking up at a ceiling it leans back.
            var viewUp = (Vector3.up * .6f + look * (f == 1 ? .8f : -.8f)); int yaw = (int)Call(place, "Yaw", Normal(f), viewUp);
            return Vector3.Dot(Up(f, yaw), look) * (f == 1 ? 1 : -1) > .99f;
        })));
        Check("face and yaw share the native cube flags", () => faces.All(f => Enumerable.Range(0, 4).All(k => { byte flags = (byte)Call(place, "Flags", (int)f, k); return (flags & 63) == f && flags >> 6 == k && CubeHelper.RotateFlags(flags, true) == (byte)(f | (k + 3) % 4 << 6); })));

        // ---- Entity: orientation, saves, automatic readout
        const long X = 4611686017890516993L, Y = X + 1, Z = X + 2;
        SegmentEntity Make(Assembly a, byte flags, bool loading) => (SegmentEntity)Activator.CreateInstance(a.GetType("Ridas.OreMonitor.OreMonitorEntity"), new object[] { null, new ModCreateSegmentEntityParameters(eSegmentEntity.Mod, null, X, Y, Z, block.CubeType, flags, 0, loading, false) });
        byte[] Save(SegmentEntity e) { using var ms = new MemoryStream(); e.Write(new BinaryWriter(ms)); return ms.ToArray(); }
        SegmentEntity Load(Assembly a, byte flags, byte[] saved, int v) { var e = Make(a, flags, true); e.Read(new BinaryReader(new MemoryStream(saved)), v); return e; }
        var old = new AssemblyLoadContext("dev5"); old.Resolving += (c, n) => AssemblyLoadContext.Default.LoadFromAssemblyName(n);
        var previous = old.LoadFromAssemblyPath(dev5 + "/plugin_Ridas.OreMonitor.dll");
        Check("a saved monitor returns to its cell, face and yaw without any supporting block", () => faces.All(f => Enumerable.Range(0, 4).All(k => { byte flags = (byte)(f | k << 6); var e = Make(plugin, flags, false); var back = Load(plugin, flags, Save(e), e.GetVersion()); return e.ShouldSave() && back.mnX == X && back.mnY == Y && back.mnZ == Z && (byte)Get(back, "Flags") == flags; })));
        Check("actual dev.5 v1 payload migrates on every face and yaw", () => faces.All(f => Enumerable.Range(0,4).All(k=>{
            byte flags=(byte)(f|k<<6);
            var e=Make(previous,flags,false);
            var migrated=Load(plugin,flags,Save(e),e.GetVersion());
            return (byte)Get(migrated,"Flags")==flags && migrated.GetVersion()==2 && !(bool)Get(Get(migrated,"Checkpoint"),"Lost");
        })));
        var iv=new AssemblyLoadContext("dev1"); iv.Resolving+=(c,n)=>AssemblyLoadContext.Default.LoadFromAssemblyName(n);
        var dev1=iv.LoadFromAssemblyPath(Path.GetFullPath("build/IVR4/dev1/Ridas.OreMonitor/1/plugin_Ridas.OreMonitor.dll"));
        Check("actual dev.1 v2 entity payload round trip",()=>faces.All(f=>{
            var oldEntity=Make(dev1,f,false);
            var b=Save(oldEntity);
            var next=Load(plugin,f,b,oldEntity.GetVersion());
            return next.GetVersion()==2 && (byte)Get(next,"Flags")==f && b.SequenceEqual(Save(next));
        }));
        Check("unknown and truncated records become unavailable",()=>new[]{Load(plugin,1,new byte[]{1},2),Load(plugin,1,new byte[]{1},99)}.All(e=>(bool)Get(Get(e,"Checkpoint"),"Lost")));
        Check("native rotate action changes only the yaw", () => { var e = Make(plugin, 1, false); e.OnUpdateRotation(CubeHelper.RotateFlags(1, true)); return (byte)Get(e, "Flags") == (1 | 3 << 6); });
        Check("monitor does not block movement or use the network", () => { var e = Make(plugin, 4, false); return e.IsPassable() && !e.ShouldNetworkUpdate(); });
        Check("neutral unbound popup and no E-key override",()=>Make(plugin,4,false).GetPopupText().Contains("SCANNING") && T("OreMonitorEntity").GetMethod("DoRightAction").DeclaringType==typeof(SegmentEntity));
        Check("native Segment stores multiple units per voxel and rejects unloaded or unfinished data",()=>{
            var s=(Segment)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Segment));
            s.mQueueLock=new object(); s.baseX=X&~15L; s.baseY=Y&~15L; s.baseZ=Z&~15L; s.maCubes=new ushort[4096]; s.maCubeData=new CubeData[4096];
            s.mbInitialGenerationComplete=true; s.mbInLocalFrustrum=true; int index=s.GetIndex(X,Y,Z);
            s.maCubes[index]=88; s.maCubeData[index].mValue=4095;
            object[] a={s,Activator.CreateInstance(T("Cell"),X,Y,Z),(ushort)0,(ushort)0};
            bool Read()=>(bool)Call(T("NativeVoxels"),"TryRead",a);
            if(!Read() || (ushort)a[2]!=88 || (ushort)a[3]!=4095) return false;
            s.maCubeData[index].mValue=4070; if(!Read() || (ushort)a[3]!=4070) return false;
            s.mbInitialGenerationComplete=false; if(Read()) return false;
            s.mbInitialGenerationComplete=true;s.mbInLocalFrustrum=false;if(Read()) return false;
            s.mbInLocalFrustrum=true;s.mbDestroyed=true; return !Read();
        });
        Check("two native segments -> survey -> entity -> disk -> missing support -> renewed observation",()=>{
            long left=X&~15L;
            var fr=(WorldFrustrum)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(WorldFrustrum));
            fr.mnLoadDim=2; fr.mnLoadDimSquare=4; fr.maSegments=new Segment[8];
            fr.mArrayOffsetX=fr.mArrayOffsetY=fr.mArrayOffsetZ=left;
            Segment MakeSeg(int index)
            {
                var seg=(Segment)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Segment));
                seg.mQueueLock=new object();seg.baseX=left+index*16;seg.baseY=seg.baseZ=left;
                seg.maCubes=Enumerable.Repeat((ushort)1,4096).ToArray();seg.maCubeData=new CubeData[4096];
                seg.mbInitialGenerationComplete=seg.mbInLocalFrustrum=true;
                return fr.maSegments[index]=seg;
            }
            var one=MakeSeg(0);var two=MakeSeg(1);
            int l=one.GetIndex(left+15,Y,Z),r=two.GetIndex(left+16,Y,Z);
            one.maCubes[l]=two.maCubes[r]=88;
            one.maCubeData[l].mValue=3100;two.maCubeData[r].mValue=2700;
            object New(string name,params object[] args)=>Activator.CreateInstance(T(name),args);
            object Invoke(object x,string method,params object[] args)=>x.GetType().GetMethod(method,Any).Invoke(x,args);
            var native=New("NativeVoxels"); T("NativeVoxels").GetField("Local").SetValue(native,fr);
            var registry=New("Surveys");
            SegmentEntity Device(bool load)=>(SegmentEntity)Activator.CreateInstance(T("OreMonitorEntity"),new object[]{null,new ModCreateSegmentEntityParameters(eSegmentEntity.Mod,null,left+15,Y+1,Z,block.CubeType,1,0,load,false)});
            var e=Device(false);
            var w=Invoke(registry,"Attach",Get(e,"Support"),Get(e,"Checkpoint"),null);
            double late=0;
            object Sample(object o,double t){Invoke(registry,"Tick",native,t+late,1024,100.0);return Get(o,"Data");}
            // Ten pictures a second go by. One single jump of the clock would be a picture that stood still, in which nobody could ask the machines.
            void Frames(double t,double seconds){for(int i=(int)Math.Round(seconds*10);i>0;i--){late+=.1;Invoke(registry,"Tick",native,t+late,1024,100.0);}}
            var v=Sample(w,0);
            if((long)Get(v,"Amount")!=5800L)throw new Exception("first "+Get(v,"Label"));
            one.maBuildOrders=new BuildOrderQueue(); one.maBuildOrders.EnqueueAndIgnoreOverFlow(new BuildOrder{x=15,y=(byte)(Y&15),z=(byte)(Z&15),type=1});
            // The game holds the chunk: the last confirmed amount stays for up to a second, nothing of the new state is taken over, then the readout gives up.
            two.maCubeData[r].mValue=2675;
            foreach(double t in new[]{1,1.5,1.95}) { v=Sample(w,t); if(!(bool)Get(v,"Valid") || (long)Get(v,"Amount")!=5800L) throw new Exception($"busy chunk at {t}: {Get(v,"Label")} {Get(v,"Amount")}"); }
            if((bool)Get(Sample(w,2.05),"Valid")) throw new Exception("pending accepted");
            one.maBuildOrders=null; late=2;
            v=Sample(w,2); Invoke(e,"Publish",w,v,true);
            var bytes=Save(e);
            if(!e.GetPopupText().Contains("5775"))throw new Exception("publication");
            Invoke(registry,"Detach",w);
            var loaded=Device(true);loaded.Read(new BinaryReader(new MemoryStream(bytes)),2);
            var again=Invoke(registry,"Attach",Get(loaded,"Support"),Get(loaded,"Checkpoint"),null);
            one.maCubes[l]=1;one.maCubeData[l].mValue=0;
            two.mbLoading=true; if((bool)Get(Sample(again,3),"Valid"))throw new Exception("loading accepted");
            two.mbLoading=false; v=Sample(again,4);
            var saved1=(SegmentEntity)Activator.CreateInstance(dev1.GetType("Ridas.OreMonitor.OreMonitorEntity"),new object[]{null,new ModCreateSegmentEntityParameters(eSegmentEntity.Mod,null,left+15,Y+1,Z,block.CubeType,1,0,true,false)});
            saved1.Read(new BinaryReader(new MemoryStream(bytes)),2);
            var migrated=Device(true);migrated.Read(new BinaryReader(new MemoryStream(Save(saved1))),2);
            Check("dev.1 saved two-cell footprint still holds BASE and last amount", (long)Get(Get(migrated,"Checkpoint"),"Baseline")==5800 && (long)Get(Get(migrated,"Checkpoint"),"Last")==5775 && Save(migrated).SequenceEqual(bytes));
            var list=EntityManager.maOreExtractors;
            OreExtractor Machine()
            {
                var m=(OreExtractor)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(OreExtractor));
                m.mnX=left+20+list.Count;m.mnY=Y;m.mnZ=Z;m.mCube=100;m.mSegment=two;m.ExtractionX=left+16;m.ExtractionY=Y;m.ExtractionZ=Z;
                m.mnOreType=OreExtractor.ConvertToRawOre(88);m.meState=OreExtractor.eState.eMining;
                m.mrTimeUntilNextOre=30;list.Add(m); return m;
            }
            var a=Machine();var b=Machine();
            bool Is(int t,string label)=>Get(Sample(again,t),"Label").ToString()==label;
            try
            {
                // IV.R4: work proven a few seconds apart gives no rate yet. dev.4 called that ACTIVE with dashes, now it is RESUMING.
                // A machine proves itself at the second look at its timer. Until then the last verified state stays, but not for ever.
                Check("cold machine is not proof of work",Is(5,"PAUSED"));
                Frames(5,2); bool held=Is(5,"PAUSED"); Frames(5,2.2);
                Check("a machine that never proves itself does not stay PAUSED",held && Is(5,"SCANNING") && (double)Get(Get(again,"Data"),"Rate")<0);
                a.mrTimeUntilNextOre=29;
                Check("native timer advances without inferred output",Is(6,"RESUMING") && (double)Get(Get(again,"Data"),"Rate")<0);
                a.meState=OreExtractor.eState.eOutOfStorage; b.mrTimeUntilNextOre=28;
                Check("another miner continues after storage full",Is(7,"RESUMING"));
                b.meState=OreExtractor.eState.eOutOfPower; two.maCubeData[r].mValue--;
                Check("last stop with a final loss overrides active history",Is(8,"PAUSED") && (double)Get(Get(again,"Data"),"Rate")==0);
                a.meState=OreExtractor.eState.eMining;
                Check("unblocked machine: verified PAUSED for one more look, no invented rate",Is(9,"PAUSED") && (double)Get(Get(again,"Data"),"Rate")==0);
                // V: isolate the following hard faults. An additional machine still short of power
                // would be able to recover and should keep RESUMING even if its neighbour is stuck.
                b.meState=OreExtractor.eState.eOutOfStorage;
                a.mrTimeUntilNextOre=28; Check("power recovery",Is(10,"RESUMING"));
                a.meState=OreExtractor.eState.eDrillStuck; Check("stuck",Is(11,"PAUSED"));
                a.meState=OreExtractor.eState.eMining;Sample(again,12);a.mrTimeUntilNextOre=27; Check("again working",Is(13,"RESUMING"));
                a.ExtractionX+=5;Check("changed target not counted",Is(14,"PAUSED"));
                a.ExtractionX-=5;Sample(again,15);a.mrTimeUntilNextOre=26;Check("returned",Is(16,"RESUMING"));
                var remote=MakeSeg(1); fr.maSegments[1]=two;
                a.mSegment=remote;remote.mbLoading=true;
                Check("unknown loaded registry entry cannot confirm pause",Is(17,"SCANNING"));
                list.Remove(a);two.maCubes[two.GetIndex(a.mnX,Y,Z)]=a.mCube;
                Check("CleanUp with machine block still present is not removal",Is(18,"SCANNING"));
                two.maCubes[two.GetIndex(a.mnX,Y,Z)]=1;
                Check("confirmed removal and second miner stopped",Is(19,"PAUSED"));
                list.Remove(b);Check("both removed",Is(20,"PAUSED"));
                list.Add(a);a.mSegment=two;a.mrTimeUntilNextOre=1;Sample(again,21);
                var counter=typeof(OreExtractor).GetProperty("MonitorOreRemoved",Any);
                counter.SetValue(a,10L); a.mrTimeUntilNextOre=30;
                Check("native removal counter verifies timer wrap",Is(22,"RESUMING"));
                a.meState=OreExtractor.eState.eOutOfStorageVeinDepleted;
                Check("blocked clean-up state with nonzero deposit",Is(23,"PAUSED"));
                a.meState=OreExtractor.eState.eVeinDepleted; a.mrTimeUntilNextOre=0;Sample(again,24);
                counter.SetValue(a,11L);Check("final block pass with timer staying at zero",Is(25,"RESUMING"));
                typeof(OreExtractor).GetField("GunkTimer",Any).SetValue(a,15f);
                Check("gunk overrides work",Is(26,"PAUSED"));
                typeof(OreExtractor).GetField("GunkTimer",Any).SetValue(a,0f);
                a.meState=OreExtractor.eState.eMining;a.mrTimeUntilNextOre=30;a.mValue=1;a.mnCutterTier=1;
                a.mrPowerUsage=1;a.mrCurrentPower=10;a.OreCollectionRate=1;
                Sample(again,27);
                var mine=typeof(OreExtractor).GetMethod("UpdateMining",Any);
                LowFrequencyThread.mrPreviousUpdateTimeStep=1;
                mine.Invoke(a,null);
                Check("actual native UpdateMining energy debit and timed work (isolated)",a.mrCurrentPower==9 && a.mrTimeUntilNextOre==29 && Is(28,"RESUMING"));
                // Actual method unconditionally checks the singleton for a server thread on state change.
                NetworkManager.instance=(NetworkManager)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(NetworkManager));
                a.mrCurrentPower=0;mine.Invoke(a,null);
                Check("actual native UpdateMining insufficient power stops movement immediately (isolated)",a.State==OreExtractor.eState.eOutOfPower && Is(29,"RESUMING") && !(bool)Get(Get(again,"Data"),"Extracting") && (double)Get(Get(again,"Data"),"Rate")<0);
                bool heldShort=true;
                for(int t=30;t<=36;t++) heldShort&=Is(t,"RESUMING") && !(bool)Get(Get(again,"Data"),"Extracting");
                Check("native sustained power loss confirms PAUSED after 8 s",heldShort && Is(37,"PAUSED") && (double)Get(Get(again,"Data"),"Rate")==0);
            }
            finally {list.Remove(a);list.Remove(b);}
            return (long)Get(v,"Baseline")==5800 && (long)Get(v,"Amount")==2675 && (double)Get(v,"Rate")==0 && Get(v,"Label").ToString()=="PAUSED" && (bool)Get(v,"Valid");
        });
        Check("removal can be repeated safely", () => { var e = Make(plugin, 4, false); e.UnitySuspended(); e.CleanUp(); e.OnDelete(); e.CleanUp(); return true; });
    }
}
