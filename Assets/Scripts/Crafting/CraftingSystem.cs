using UnityEngine;

namespace CozyCamper
{
    public class CraftRecipe
    {
        public string Name;
        public string EffectDesc;
        public bool RequiresKitchen;
        public ItemId IngredientA;
        public int CountA;
        public ItemId IngredientB;
        public int CountB;
        public ItemId OutputItem;
        public int OutputCount;
    }

    /// <summary>
    /// Data-driven crafting & cozy camp cooking system with positive lifestyle buffs.
    /// </summary>
    public class CraftingSystem
    {
        public static readonly CraftRecipe[] Recipes =
        {
            new CraftRecipe
            {
                Name = "🍲 森林果醬湯",
                EffectDesc = "立即補電 +25%・步行加速 60 秒",
                RequiresKitchen = true,
                IngredientA = ItemId.Berry, CountA = 2,
                IngredientB = ItemId.Wood, CountB = 0,
                OutputItem = ItemId.ForestSoup, OutputCount = 0 // Consumed immediately for buff
            },
            new CraftRecipe
            {
                Name = "🍵 暖心草藥茶",
                EffectDesc = "90 秒內採集產量 +1",
                RequiresKitchen = true,
                IngredientA = ItemId.Berry, CountA = 1,
                IngredientB = ItemId.Fiber, CountB = 1,
                OutputItem = ItemId.HerbalTea, OutputCount = 0 // Consumed immediately for buff
            },
            new CraftRecipe
            {
                Name = "🧵 帳篷布料",
                EffectDesc = "合成進階布料存入背包",
                RequiresKitchen = false,
                IngredientA = ItemId.Wood, CountA = 1,
                IngredientB = ItemId.Fiber, CountB = 2,
                OutputItem = ItemId.TentCloth, OutputCount = 1
            },
            new CraftRecipe
            {
                Name = "🔆 高效光伏片",
                EffectDesc = "存入背包並緊急快充房車 +30% 電量",
                RequiresKitchen = false,
                IngredientA = ItemId.Stone, CountA = 1,
                IngredientB = ItemId.Quartz, CountB = 2,
                OutputItem = ItemId.SolarCell, OutputCount = 1
            }
        };

        public string GetCostText(CraftRecipe r)
        {
            string s = $"{ItemCatalog.GetDisplayName(r.IngredientA)}×{r.CountA}";
            if (r.CountB > 0) s += $" + {ItemCatalog.GetDisplayName(r.IngredientB)}×{r.CountB}";
            if (r.RequiresKitchen) s += " (需烹飪爐)";
            return s;
        }

        public bool TryCraft(int index, CozyGameManager gm)
        {
            if (gm == null || index < 0 || index >= Recipes.Length) return false;
            var r = Recipes[index];

            if (r.RequiresKitchen && !gm.RoofBuilder.HasKitchen)
            {
                gm.ShowToast("請先按 [B] 在車內擺放【2 迷你流理台爐】才能料理喔！", new Color(0.92f, 0.52f, 0.22f));
                return false;
            }

            if (!gm.Inventory.Has(r.IngredientA, r.CountA) || (r.CountB > 0 && !gm.Inventory.Has(r.IngredientB, r.CountB)))
            {
                gm.ShowToast($"材料不足！需要 {GetCostText(r)}", new Color(0.92f, 0.35f, 0.3f));
                return false;
            }

            gm.Inventory.TryConsume(r.IngredientA, r.CountA);
            if (r.CountB > 0) gm.Inventory.TryConsume(r.IngredientB, r.CountB);

            if (r.OutputCount > 0)
            {
                gm.Inventory.Add(r.OutputItem, r.OutputCount);
            }

            if (r.OutputItem == ItemId.ForestSoup)
            {
                gm.Van.AddBattery(25f);
                gm.ApplySpeedBuff(60f);
                gm.ShowToast("🍲 享用森林果醬湯！補電 +25%、步行加速 60 秒！", new Color(0.95f, 0.58f, 0.18f));
            }
            else if (r.OutputItem == ItemId.HerbalTea)
            {
                gm.ApplyHarvestBuff(90f);
                gm.ShowToast("🍵 享用暖心草藥茶！90 秒內採集產量 +1！", new Color(0.32f, 0.78f, 0.45f));
            }
            else if (r.OutputItem == ItemId.SolarCell)
            {
                gm.Van.AddBattery(30f);
                gm.ShowToast("🔆 製作高效光伏片完成！同步快充房車 +30% 電量！", new Color(0.28f, 0.72f, 0.92f));
            }
            else
            {
                gm.ShowToast($"✨ 製作完成：{r.Name} ×{r.OutputCount}", new Color(0.32f, 0.76f, 0.52f));
            }

            CozyAudio.Instance?.PlayHarvest();
            CozyVisuals.SpawnPopParticles(gm.Van.InteriorFloorOrigin.position + Vector3.up * 0.7f, new Color(1f, 0.82f, 0.35f), 10, 0.14f);
            if (r.RequiresKitchen) gm.Quests.NotifyCooked(gm);
            gm.SaveGame(true);
            return true;
        }
    }
}
