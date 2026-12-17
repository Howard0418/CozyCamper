using UnityEngine;

namespace CozyCamper
{
    /// <summary>
    /// Camper van exterior paint & functional upgrades (Battery capacity & Off-road Chassis).
    /// </summary>
    public class VanCustomizationSystem
    {
        public static readonly string[] PaintNames = { "奶油白", "薄荷綠", "暖陽橘", "霧海藍" };
        public static readonly Color[] PaintColors =
        {
            new Color(0.98f, 0.96f, 0.91f),
            new Color(0.76f, 0.94f, 0.86f),
            new Color(0.98f, 0.82f, 0.66f),
            new Color(0.76f, 0.88f, 0.98f)
        };

        public int PaintIndex { get; private set; }
        public int BatteryLevel { get; private set; } = 1; // 1..3
        public int ChassisLevel { get; private set; } = 1; // 1..3
        public bool HasAwning { get; private set; }
        public bool HasRoofSolar { get; private set; }

        public float MaxBattery => BatteryLevel == 1 ? 100f : (BatteryLevel == 2 ? 160f : 220f);
        public float MaxSpeed => ChassisLevel == 1 ? 15.0f : (ChassisLevel == 2 ? 17.5f : 20.0f);
        public float PowerDrainMult => ChassisLevel >= 3 ? 0.80f : 1.0f;
        public float ExteriorSolarBonus => HasRoofSolar ? 1.5f : 0f;

        public void Reset()
        {
            PaintIndex = 0;
            BatteryLevel = 1;
            ChassisLevel = 1;
            HasAwning = false;
            HasRoofSolar = false;
        }

        public void LoadState(int paint, int batLvl, int chasLvl, CamperVanController van, bool awning = false, bool roofSolar = false)
        {
            PaintIndex = Mathf.Clamp(paint, 0, PaintColors.Length - 1);
            BatteryLevel = Mathf.Clamp(batLvl, 1, 3);
            ChassisLevel = Mathf.Clamp(chasLvl, 1, 3);
            HasAwning = awning;
            HasRoofSolar = roofSolar;
            ApplyToVan(van);
        }

        public void ToggleAwning(CamperVanController van)
        {
            HasAwning = !HasAwning;
            ApplyToVan(van);
            CozyAudio.Instance?.PlayModeSwitch();
            CozyGameManager.Instance?.ShowToast(HasAwning ? "🏕 已展開車側條紋露營遮陽棚！" : "🏕 已收起車側露營遮陽棚", new Color(0.28f, 0.72f, 0.48f));
            CozyGameManager.Instance?.Quests.NotifyExteriorGearInstalled(HasAwning, HasRoofSolar, CozyGameManager.Instance);
            CozyGameManager.Instance?.SaveGame(true);
        }

        public void ToggleRoofSolar(CamperVanController van)
        {
            HasRoofSolar = !HasRoofSolar;
            ApplyToVan(van);
            CozyAudio.Instance?.PlayModeSwitch();
            CozyGameManager.Instance?.ShowToast(HasRoofSolar ? "☀ 已加裝流線車頂太陽能板（+1.5%/s 充電）！" : "☀ 已卸除車頂太陽能板", new Color(0.24f, 0.68f, 0.88f));
            CozyGameManager.Instance?.Quests.NotifyExteriorGearInstalled(HasAwning, HasRoofSolar, CozyGameManager.Instance);
            CozyGameManager.Instance?.SaveGame(true);
        }

        public void SetPaint(int index, CamperVanController van)
        {
            PaintIndex = Mathf.Clamp(index, 0, PaintColors.Length - 1);
            ApplyToVan(van);
            CozyAudio.Instance?.PlayModeSwitch();
            CozyGameManager.Instance?.ShowToast($"🎨 已更換車體塗裝：【{PaintNames[PaintIndex]}】", new Color(0.28f, 0.72f, 0.55f));
            CozyGameManager.Instance?.SaveGame(true);
        }

        public bool TryUpgradeBattery(InventorySystem inv, CamperVanController van)
        {
            if (BatteryLevel >= 3)
            {
                CozyGameManager.Instance?.ShowToast("蓄電池已達最高等級 Lv.3！", new Color(0.3f, 0.75f, 0.45f));
                return false;
            }
            int quartzCost = BatteryLevel == 1 ? 2 : 4;
            int stoneCost = BatteryLevel == 1 ? 2 : 0;
            int scrapCost = BatteryLevel == 1 ? 0 : 2;

            if (!inv.Has(ItemId.Quartz, quartzCost) || !inv.Has(ItemId.Stone, stoneCost) || !inv.Has(ItemId.Scrap, scrapCost))
            {
                CozyGameManager.Instance?.ShowToast($"材料不足！需要 晶礦×{quartzCost} 石×{stoneCost} 金屬×{scrapCost}", new Color(0.92f, 0.35f, 0.3f));
                return false;
            }

            inv.TryConsume(ItemId.Quartz, quartzCost);
            inv.TryConsume(ItemId.Stone, stoneCost);
            inv.TryConsume(ItemId.Scrap, scrapCost);
            BatteryLevel++;
            ApplyToVan(van);
            van?.AddBattery(60f);
            CozyAudio.Instance?.PlayHarvest();
            CozyGameManager.Instance?.ShowToast($"⚡ 蓄電池升級至 Lv.{BatteryLevel}（最大電量 {MaxBattery:0}）！", new Color(0.24f, 0.78f, 0.45f));
            CozyGameManager.Instance?.SaveGame(true);
            return true;
        }

        public bool TryUpgradeChassis(InventorySystem inv, CamperVanController van)
        {
            if (ChassisLevel >= 3)
            {
                CozyGameManager.Instance?.ShowToast("越野底盤已達最高等級 Lv.3！", new Color(0.3f, 0.75f, 0.45f));
                return false;
            }
            int woodCost = ChassisLevel == 1 ? 3 : 0;
            int scrapCost = ChassisLevel == 1 ? 2 : 4;
            int quartzCost = ChassisLevel == 1 ? 0 : 2;

            if (!inv.Has(ItemId.Wood, woodCost) || !inv.Has(ItemId.Scrap, scrapCost) || !inv.Has(ItemId.Quartz, quartzCost))
            {
                CozyGameManager.Instance?.ShowToast($"材料不足！需要 木×{woodCost} 金屬×{scrapCost} 晶礦×{quartzCost}", new Color(0.92f, 0.35f, 0.3f));
                return false;
            }

            inv.TryConsume(ItemId.Wood, woodCost);
            inv.TryConsume(ItemId.Scrap, scrapCost);
            inv.TryConsume(ItemId.Quartz, quartzCost);
            ChassisLevel++;
            ApplyToVan(van);
            CozyAudio.Instance?.PlayHarvest();
            CozyGameManager.Instance?.ShowToast($"🚙 越野底盤升級至 Lv.{ChassisLevel}（極速 {MaxSpeed:0.0}）！", new Color(0.24f, 0.78f, 0.45f));
            CozyGameManager.Instance?.SaveGame(true);
            return true;
        }

        public void ApplyToVan(CamperVanController van)
        {
            if (van == null) return;
            van.ApplyCustomization(PaintColors[PaintIndex], MaxBattery, MaxSpeed, PowerDrainMult);
            van.ApplyExteriorGear(HasAwning, HasRoofSolar);
        }
    }
}
