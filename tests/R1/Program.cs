using System.Reflection;
using System.Runtime.Loader;
using System.Xml.Serialization;
using System.Xml.Linq;

class Program
{
    static void Main(string[] args)
    {
        // Only resolve managed references for in-memory XML/model tests. Never start a player.
        var managed = Path.Combine(args[0], "FortressCraftPhoenix_Data", "Managed");
        AssemblyLoadContext.Default.Resolving += (ctx,name) =>
        {
            var path = Path.Combine(managed, name.Name+".dll");
            return File.Exists(path) && !name.Name.StartsWith("System") ? ctx.LoadFromAssemblyPath(path) : null;
        };
        Run(Path.Combine(args[0],"Default","Data"),args[1]);
    }
    static T Parse<T>(string path)
    {
        using var f = File.OpenRead(path);
        var xs = new XmlSerializer(typeof(T));
        xs.UnknownElement += (s,e) => throw new Exception("Unrecognized "+e.Element.Name);
        xs.Deserialize(f);
        return (T)XMLParser.ReadXML(path, typeof(T));
    }
    static void Check(bool ok, string message)
    {
        if(!ok) throw new Exception("FAIL "+message);
        System.Console.WriteLine("PASS "+message);
    }
    static void Run(string data, string dir)
    {
        var mod=Parse<ModConfiguration>(dir+"/mod.config");
        Check(mod.Id=="Ridas.OreMonitor" && mod.Name=="Ore Monitor" && mod.Version==1 && !mod.IsLocalMod && !mod.IsServerOnlyMod, "native integer ModConfiguration");
        var version=new DirectoryInfo(Path.GetFullPath(dir));
        Check(version.Name=="1" && version.Parent.Name==mod.Id && File.Exists(dir+"/plugin_Ridas.OreMonitor.dll"),"numeric package root");
        // Confine native enumeration to this disposable child process and the extracted fixture.
        var mods=version.Parent.Parent.FullName;
        if (!mods.StartsWith(Path.GetFullPath("build/R1")+Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new Exception("not a local test directory");
        typeof(ModManager).GetField("mCachedModPath",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,mods);
        Check(ModManager.GetLatestVersionForMod(mod.Id)==1 && ModManager.HasPlugins(mod.Id),"native GetLatestVersionForMod and HasPlugins");
        Check(!ModManager.LoadModConfiguration(mod.Id,mod.Version,true),"XML mod correctly excluded from client-only registration");
        mod.Path=version.FullName;
        ModManager.mModConfigurations.Mods.Add(mod);
        ModManager.LoadBlockPreviewIconData();
        Check(ModManager.mBlockPreviewDataByKey[mod.Id].SequenceEqual(File.ReadAllBytes("assets/icons/Inventory_64.png")),"native BlockPreview PNG exact bytes");
        bool rejected=false;
        try { XMLParser.DeserializeObject(File.ReadAllText(dir+"/mod.config").Replace("<Version>1</Version>","<Version>0.3.0-dev.3</Version>"),typeof(ModConfiguration)); }
        catch(InvalidOperationException e) when(e.InnerException is FormatException) { rejected=true; }
        Check(rejected,"semantic mod.config version rejected by native XML parser");
        var block=Parse<OverrideTerrainDataEntry[]>(dir+"/Xml/TerrainData.xml").Single().ToStandardFormat();
        var item=Parse<List<OverrideItemEntry>>(dir+"/Xml/Items.xml").Single().ToStandardFormat();
        var recipe=Parse<List<OverrideCraftData>>(dir+"/Xml/ManufacturerRecipes.xml").Single().ToStandardFormat();
        Check(block.hasEntity && block.hasObject && !block.isMultiBlockMachine && block.CubeType==0 && block.Hidden && block.IconName==item.Sprite && block.IconName==mod.Id, "dynamic entity cube & preview keys");
        Check(item.ItemAction==ItemActions.Custom && item.Type==ItemType.ItemStack && item.ItemID<=0 && !item.Hidden && item.Key==recipe.CraftedKey && item.Key==block.TypeDroppedOnDig && block.ItemDroppedOnDig && block.QuantityDroppedOnDig==1, "custom stack and 1:1 dig return link");
        var copper=Parse<List<ItemEntry>>(data+"/Items.xml").Single(i=>i.Key=="CopperBar");
        Check(copper.Name=="Copper Bar" && copper.ItemID>0 && !copper.Hidden,"installed Copper Bar ID "+copper.ItemID);
        Check(XDocument.Load(data+"/RecipeSets.xml").Descendants("RecipeSet").Any(x=>(string)x.Element("Id")=="Manufacturer" && (string)x.Element("FileName")=="ManufacturerRecipes.xml"),"native Manufacturer set");
        Check(recipe.Costs.Count==1 && recipe.Costs[0].Key==copper.Key && recipe.Costs[0].Amount==1 && recipe.CraftedAmount==1 && !recipe.CanCraftAnywhere && recipe.RequiredModule==eManufacturingPlantModule.None && recipe.Tier==0 && recipe.ResearchCost==0 && (recipe.ResearchRequirements?.Count??0)==0 && (recipe.ScanRequirements?.Count??0)==0,"1 Copper Bar -> 1 Ore Monitor, no unlock");
        var list=new List<CraftData>{recipe};
        var modules=new Dictionary<eManufacturingPlantModule,bool>{{eManufacturingPlantModule.None,true}};
        Check(CraftingManager.IsResearched(null,recipe) && CraftingManager.GetEligibleRecipes(null,list,0,false,eManufacturingPlantModule.None,modules).Single()==recipe && CraftingManager.GetEligibleRecipes(null,list,0,true,eManufacturingPlantModule.None,modules).Count==0,"game CraftingManager, no player research, station only");
        var mappings=new ModMappings();
        mappings.Distribute();
        item.ItemID=mappings.NextFreeItemId;
        block.CubeType=mappings.NextFreeCubeType;
        ItemEntry.mEntriesByKey[copper.Key]=copper;
        ItemEntry.mEntriesByKey[item.Key]=item;
        CraftData.LinkEntries(list,"Manufacturer");
        Check(recipe.CraftableItemType==item.ItemID && recipe.Costs[0].ItemType==copper.ItemID,"game LinkEntries, fixture item ID "+item.ItemID);
        ItemEntry.mEntries=new ItemEntry[item.ItemID+1];
        ItemEntry.mEntries[item.ItemID]=item;
        ItemEntry.mEntries[copper.ItemID]=copper;
        ItemEntry.mbEntriesLoaded=true;
        TerrainData.mEntries=new TerrainDataEntry[65535];
        TerrainData.mEntriesByKey=new();
        TerrainData.mEntryValuesByKey=new();
        TerrainData.mEntries[block.CubeType]=block;
        TerrainData.mEntriesByKey.Add(block.Key,block);
        block.SetParent();
        TerrainData.mbEntriesLoaded=true;
        CubeHelper.mabIsCubeTypeCustom=new bool[65535];
        CubeHelper.mabHasObject=new bool[65535];
        CubeHelper.mabHasEntity=new bool[65535];
        CubeHelper.mabHasObject[block.CubeType]=CubeHelper.HasObjectOld(block.CubeType);
        CubeHelper.mabHasEntity[block.CubeType]=CubeHelper.HasEntityOld(block.CubeType);
        CubeHelper.maCategory=new MaterialCategories[65535];
        var crafted=ItemManager.SpawnItem(recipe);
        Check(crafted is ItemStack && crafted.mnItemID==item.ItemID && crafted.GetAmount()==1 && ItemManager.GetItemIcon(crafted)==mod.Id,"game SpawnItem(recipe) and inventory icon key");
        Check(CubeHelper.IsCubeSelectable(block.CubeType) && CubeHelper.HasEntity(block.CubeType) && CubeHelper.UsesFlags(block.CubeType) && EntityManager.GetEntityTypeFromBlock(block.CubeType)==eSegmentEntity.Mod,"selectable oriented mod slot "+block.CubeType);
        var returned=TerrainData.GetCubeDropType(block.CubeType,block.DefaultValue);
        Check(BuildPermissionScript.ShouldDropBlock(block.CubeType) && returned.mnItemID==crafted.mnItemID && returned.GetAmount()==1, "game ShouldDropBlock + GetCubeDropType -> one reusable monitor");
        var plugin = Assembly.LoadFrom(Path.GetFullPath(dir+"/plugin_Ridas.OreMonitor.dll"));
        var types=plugin.GetTypes();
        var entry=types.Single(t=>t.IsSubclassOf(typeof(FortressCraftMod)));
        Check(entry.FullName=="Ridas.OreMonitor.OreMonitorMod" && plugin.GetName().Name==mod.Id,"loader plugin discovery and identity");
        var ore=(Func<ushort,bool>)entry.GetMethod("IsOre").CreateDelegate(typeof(Func<ushort,bool>));
        var terrain=(TerrainDataEntry[])XMLParser.ReadXML(data+"/TerrainData.xml",typeof(TerrainDataEntry[]));
        foreach(var e in terrain){
            TerrainData.mEntries[e.CubeType]=e;
            CubeHelper.maCategory[e.CubeType]=e.Category;
        }
        var accepted=terrain.Where(e=>ore(e.CubeType)).ToList();
        Check(accepted.Any(e=>e.Key=="CopperOre") && accepted.All(e=>e.Category==MaterialCategories.Ore && !e.hasEntity && e.tags.Contains(TerrainData.eTags.Voxel)) && !ore(block.CubeType) && !ore(1) && !ore(20), "real terrain definitions "+terrain.Length+" accepted "+accepted.Count+" "+string.Join(",",accepted.Select(e=>e.Key)));
        var denied=terrain.Where(e=>new[]{"Rock","Bedrock","ConcreteWall","SuperHardRock","ReinforcedRock","ManufacturingPlant_Base","ConstructionCrate","Torch"}.Contains(e.Key)).ToList();
        Check(denied.Count==8 && denied.All(e=>!ore(e.CubeType)) && !ore(ushort.MaxValue),"reject all rock and construction controls, machine, torch, invalid ID");
        var attribute=plugin.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
        Check(attribute.InformationalVersion.StartsWith("0.3.0-dev.4") && plugin.GetCustomAttribute<AssemblyCompanyAttribute>().Company=="Ridas", "author and distribution version");
        var bundleHash=plugin.GetType("Ridas.OreMonitor.BundleIdentity").GetField("Sha256",BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue() as string;
        using (var stream=File.OpenRead(dir+"/OreMonitor/oremonitor_assets"))
            Check(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream))==bundleHash, "DLL pinned runtime bundle SHA-256");
        var entityType=types.Single(t=>t.Name=="OreMonitorEntity");
        foreach(byte face in new byte[]{1,2,4,8,16,32}){
            SegmentEntity Make(byte f,bool loading) => (SegmentEntity)Activator.CreateInstance(entityType,new object[]{null,new ModCreateSegmentEntityParameters(eSegmentEntity.Mod,null,4611686017890516993L,4611686017890516994L,4611686017890516995L,block.CubeType,f,0,loading,false)});
            var original=Make(face,false);
            var restored=Make(0,true);
            using var ms=new MemoryStream();
            original.Write(new BinaryWriter(ms)); ms.Position=0;
            restored.Read(new BinaryReader(ms),original.GetVersion());
            using var check=new MemoryStream();
            restored.Write(new BinaryWriter(check));
            Check(restored.ShouldSave() && restored.mnX==original.mnX && restored.mnY==original.mnY && restored.mnZ==original.mnZ && check.ToArray().SequenceEqual(new[]{face}),"entity face "+face+" persistence, no supporting block");
            restored.CleanUp(); restored.OnDelete(); restored.CleanUp();
        }
    }
}



