using System.Reflection;
using System.Runtime.Loader;
using System.Xml.Linq;
using System.Xml.Serialization;
using UnityEngine;

// Contracts of one extracted package against the installed game's own assemblies. Never starts the game.
// args: game folder, package folder (…/Ridas.OreMonitor/1), dev.4 package folder for save compatibility
class Program
{
    const string Version = "0.3.0-dev.5";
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

    static void Run(string data, string dir, string dev4)
    {
        // ---- Loader and package
        var mod = Parse<ModConfiguration>(dir + "/mod.config");
        var version = new DirectoryInfo(dir);
        Check("native ModConfiguration with integer version 1", mod.Id == "Ridas.OreMonitor" && mod.Name == "Ore Monitor" && mod.Version == 1 && !mod.IsLocalMod && !mod.IsServerOnlyMod);
        Check("numeric package root and plugin file name", version.Name == "1" && version.Parent.Name == mod.Id && File.Exists(dir + "/plugin_Ridas.OreMonitor.dll"));
        var expected = new[] { "BlockPreview/Ridas.OreMonitor.png", "OreMonitor/Menu_256.png", "OreMonitor/oremonitor_assets", "Xml/Items.xml", "Xml/ManufacturerRecipes.xml", "Xml/TerrainData.xml", "mod.config", "plugin_Ridas.OreMonitor.dll" };
        Check("only the eight runtime files", Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(dir, f).Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal).SequenceEqual(expected));
        var mods = version.Parent.Parent.FullName;
        if (!mods.StartsWith(Path.GetFullPath("build/R2") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new Exception("not a local test directory");
        typeof(ModManager).GetField("mCachedModPath", Any).SetValue(null, mods);
        Check("native GetLatestVersionForMod and HasPlugins", ModManager.GetLatestVersionForMod(mod.Id) == 1 && ModManager.HasPlugins(mod.Id));
        Check("not a client-only mod", !ModManager.LoadModConfiguration(mod.Id, mod.Version, true));
        mod.Path = version.FullName; ModManager.mModConfigurations.Mods.Add(mod); ModManager.LoadBlockPreviewIconData();
        var icon = ModManager.mBlockPreviewDataByKey[mod.Id];
        Check("native BlockPreview icon is a 64x64 RGBA PNG", icon[25] == 6 && icon[18] == 0 && icon[19] == 64 && icon[22] == 0 && icon[23] == 64);
        Check("inventory icon was redrawn for this version", !icon.SequenceEqual(File.ReadAllBytes(dev4 + "/BlockPreview/Ridas.OreMonitor.png")));

        // ---- Items, block, recipe: unchanged and confirmed by the owner in dev.4
        foreach (var x in new[] { "Items", "TerrainData", "ManufacturerRecipes" })
            Check("definition identical to the owner-tested dev.4: " + x, File.ReadAllBytes($"{dir}/Xml/{x}.xml").SequenceEqual(File.ReadAllBytes($"{dev4}/Xml/{x}.xml")));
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

        // ---- Work order numbers
        object State(string name) => ((Array)Get(T("OreMonitorSettings"), "States")).GetValue(Convert.ToInt32(Enum.Parse(T("OreMonitorState"), name)));
        foreach (var (name, range, interval, volume, led) in new[] { ("Active", 5f, 0f, .08f, "39FF14"), ("Paused", 20f, 30f, .20f, null), ("LowResource", 20f, 15f, .25f, null), ("Depleted", 20f, 5f, .30f, null) })
            Check($"state {name}: {range} m, {(interval == 0 ? "loop" : interval + " s")}, {volume:P0}", () => { var s = State(name); var c = (Color32)Get(s, "Led"); return (float)Get(s, "Range") == range && (float)Get(s, "Interval") == interval && (float)Get(s, "Volume") == volume && (led == null || $"{c.r:X2}{c.g:X2}{c.b:X2}" == led); });
        Check("LEDs: yellow paused, red low resource, white depleted", () => { Color32 y = (Color32)Get(State("Paused"), "Led"), r = (Color32)Get(State("LowResource"), "Led"), w = (Color32)Get(State("Depleted"), "Led"); return y.r > 200 && y.g > 150 && y.b < 60 && r.r > 200 && r.g < 60 && r.b < 60 && Math.Min(w.r, Math.Min(w.g, w.b)) > 200; });
        Check("display clear until 10 m, dark from 40 m", () => (float)Get(T("OreMonitorSettings"), "DisplayClearUntil") == 10 && (float)Get(T("OreMonitorSettings"), "DisplayDarkFrom") == 40);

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

        // ---- Entity: orientation, saves, DEMO switch
        const long X = 4611686017890516993L, Y = X + 1, Z = X + 2;
        SegmentEntity Make(Assembly a, byte flags, bool loading) => (SegmentEntity)Activator.CreateInstance(a.GetType("Ridas.OreMonitor.OreMonitorEntity"), new object[] { null, new ModCreateSegmentEntityParameters(eSegmentEntity.Mod, null, X, Y, Z, block.CubeType, flags, 0, loading, false) });
        byte[] Save(SegmentEntity e) { using var ms = new MemoryStream(); e.Write(new BinaryWriter(ms)); return ms.ToArray(); }
        SegmentEntity Load(Assembly a, byte flags, byte[] saved, int v) { var e = Make(a, flags, true); e.Read(new BinaryReader(new MemoryStream(saved)), v); return e; }
        var old = new AssemblyLoadContext("dev4"); old.Resolving += (c, n) => AssemblyLoadContext.Default.LoadFromAssemblyName(n);
        var previous = old.LoadFromAssemblyPath(dev4 + "/plugin_Ridas.OreMonitor.dll");
        Check("a saved monitor returns to its cell, face and yaw without any supporting block", () => faces.All(f => Enumerable.Range(0, 4).All(k => { byte flags = (byte)(f | k << 6); var e = Make(plugin, flags, false); var back = Load(plugin, flags, Save(e), e.GetVersion()); return e.ShouldSave() && back.mnX == X && back.mnY == Y && back.mnZ == Z && (byte)Get(back, "Flags") == flags; })));
        Check("a world saved with dev.4 loads in dev.5", () => faces.All(f => (byte)Get(Load(plugin, f, Save(Make(previous, f, false)), 1), "Flags") == f));
        Check("a world saved with dev.5 still loads in dev.4 (rollback)", () => faces.All(f => Save(Make(plugin, (byte)(f | 128), false)).SequenceEqual(Save(Make(previous, f, false))) && Make(plugin, f, false).GetVersion() == Make(previous, f, false).GetVersion()));
        Check("native rotate action changes only the yaw", () => { var e = Make(plugin, 1, false); e.OnUpdateRotation(CubeHelper.RotateFlags(1, true)); return (byte)Get(e, "Flags") == (1 | 3 << 6); });
        Check("monitor does not block movement or use the network", () => { var e = Make(plugin, 4, false); return e.IsPassable() && !e.ShouldNetworkUpdate(); });
        Check("starts Active, then Interact cycles Paused, LowResource, Depleted, Active", () =>
        {
            var e = Make(plugin, 4, false); var seen = new List<string> { Get(e, "State").ToString() };
            for (int i = 0; i < 4; i++) { e.DoRightAction(null, 0); seen.Add(Get(e, "State").ToString()); }
            return seen.SequenceEqual(new[] { "Active", "Paused", "LowResource", "Depleted", "Active" });
        });
        Check("DEMO switch is one Interact press, Extract stays free", () => { var e = Make(plugin, 4, false); return e.GetCursorActions(out var left, out var right) && !left.Enabled && left.Text == null && right.Enabled && right.Activation == MachineCursorActivation.Press && right.LegacyButton == null && right.Text.Contains("DEMO"); });
        Check("aiming text names the DEMO state", () => { var e = Make(plugin, 4, false); e.DoRightAction(null, 0); return e.GetPopupText().Contains("DEMO") && e.GetPopupText().Contains("PAUSED"); });
        Check("DEMO state is not written to the save", () => { var e = Make(plugin, 4, false); var a = Save(e); e.DoRightAction(null, 0); return a.SequenceEqual(Save(e)); });
        Check("removal can be repeated safely", () => { var e = Make(plugin, 4, false); e.UnitySuspended(); e.CleanUp(); e.OnDelete(); e.CleanUp(); return true; });
    }
}
