using System;

namespace CozyCamper
{
    /// <summary>
    /// Core GDD item identifiers for gathering, inventory, crafting, and building.
    /// </summary>
    public enum ItemId
    {
        Wood = 0,
        Stone = 1,
        Fiber = 2,
        Berry = 3,
        Quartz = 4,
        Scrap = 5,
        TentCloth = 10,
        SolarCell = 11,
        ForestSoup = 20,
        HerbalTea = 21
    }

    [Serializable]
    public struct ItemStack
    {
        public ItemId Id;
        public int Count;

        public bool IsEmpty => Count <= 0;
    }

    public static class ItemCatalog
    {
        public static string GetDisplayName(ItemId id) => id switch
        {
            ItemId.Wood => "木材",
            ItemId.Stone => "石材",
            ItemId.Fiber => "植物纖維",
            ItemId.Berry => "野漿果",
            ItemId.Quartz => "晶礦",
            ItemId.Scrap => "回收金屬",
            ItemId.TentCloth => "帳篷布",
            ItemId.SolarCell => "光伏片",
            ItemId.ForestSoup => "森林果醬湯",
            ItemId.HerbalTea => "暖心草藥茶",
            _ => id.ToString()
        };
    }
}
