namespace Ridas.OreMonitor
{
    public static class OreCatalog
    {
        public static string Key(ushort id) => id switch {
            84=>"IronOre",85=>"LithiumOre",86=>"GoldOre",87=>"CoalOre",88=>"CopperOre",89=>"TinOre",
            90=>"ChromiumOre",91=>"MolybdenumOre",93=>"Magmacite",94=>"Uranium",150=>"NickelOre",
            151=>"TitaniumOre",152=>"CrystalDeposit",153=>"BiomassGrowth",170=>"EnrichedCoal",
            171=>"InfusedCoal",610=>"ResinInfusedCoal",_=>null };
        public static string Icon(ushort id) => id switch {
            84=>"Iron",85=>"Lithium",86=>"Gold",87=>"Coal",88=>"Copper",89=>"Tin",90=>"Chromium",
            91=>"Molybdenum",150=>"Nickel",151=>"Titanium",152=>"Diamond",_=>null };
        public static string Name(ushort id) => id switch {
            87=>"COAL",93=>"MAGMACITE",94=>"URANIUM",152=>"CRYSTAL DEPOSIT",153=>"BIOMASS",
            170=>"ENRICHED COAL",171=>"INFUSED COAL",610=>"RESIN-INFUSED COAL",
            _=>Icon(id) is string s ? s.ToUpperInvariant()+" ORE" : "UNKNOWN" };
    }
}
