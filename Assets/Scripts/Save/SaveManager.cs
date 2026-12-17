using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CozyCamper
{
    [Serializable]
    public class CozySaveData
    {
        public int saveVersion = 2;
        public string savedAtUtc;
        public int wood = 6;
        public int stone = 4;
        public int berries = 3;
        public float battery = 100f;
        public float vanX;
        public float vanZ;
        public float vanYaw = 15f;
        public int timePreset;
        public int weatherType;
        public int paintIndex;
        public int batteryLevel = 1;
        public int chassisLevel = 1;
        public bool hasAwning;
        public bool hasRoofSolar;
        public List<SavedRoofModule> modules = new List<SavedRoofModule>();
        public List<int> unlockedRegions = new List<int>();
        public List<ItemStack> inventoryStacks = new List<ItemStack>();
        public List<SavedQuestProgress> quests = new List<SavedQuestProgress>();
    }

    /// <summary>
    /// Dedicated atomic JSON Save/Load manager with automatic backup fallback to prevent save corruption.
    /// </summary>
    public static class SaveManager
    {
        private static string PrimaryPath => Path.Combine(Application.persistentDataPath, "cozy_camper_save.json");
        private static string BackupPath => Path.Combine(Application.persistentDataPath, "cozy_camper_save.bak");
        private static string TempPath => Path.Combine(Application.persistentDataPath, "cozy_camper_save.tmp");

        public static bool HasSaveFile => File.Exists(PrimaryPath) || File.Exists(BackupPath);

        public static bool Save(CozyGameManager gm)
        {
            if (gm == null || gm.Van == null || gm.RoofBuilder == null) return false;

            try
            {
                var data = new CozySaveData
                {
                    saveVersion = 2,
                    savedAtUtc = DateTime.UtcNow.ToString("O"),
                    wood = gm.Wood,
                    stone = gm.Stone,
                    berries = gm.Berries,
                    battery = gm.Van.Battery,
                    vanX = gm.Van.transform.position.x,
                    vanZ = gm.Van.transform.position.z,
                    vanYaw = gm.Van.Yaw,
                    timePreset = (int)gm.TimePreset,
                    weatherType = gm.Environment != null ? (int)gm.Environment.CurrentWeather : 0,
                    paintIndex = gm.Customization.PaintIndex,
                    batteryLevel = gm.Customization.BatteryLevel,
                    chassisLevel = gm.Customization.ChassisLevel,
                    hasAwning = gm.Customization.HasAwning,
                    hasRoofSolar = gm.Customization.HasRoofSolar,
                    modules = gm.RoofBuilder.ExportSavedModules(),
                    unlockedRegions = RegionSystem.ExportUnlockedIds(),
                    inventoryStacks = gm.Inventory.ExportNonEmpty(),
                    quests = gm.Quests.ExportProgress()
                };

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(TempPath, json);

                if (File.Exists(PrimaryPath))
                {
                    File.Copy(PrimaryPath, BackupPath, true);
                    File.Delete(PrimaryPath);
                }
                File.Move(TempPath, PrimaryPath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Save failed: {ex.Message}");
                return false;
            }
        }

        public static bool TryLoad(out CozySaveData data)
        {
            if (TryReadFile(PrimaryPath, out data)) return true;
            if (TryReadFile(BackupPath, out data)) return true;
            data = null;
            return false;
        }

        private static bool TryReadFile(string path, out CozySaveData data)
        {
            data = null;
            if (!File.Exists(path)) return false;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return false;
                data = JsonUtility.FromJson<CozySaveData>(json);
                return data != null;
            }
            catch
            {
                data = null;
                return false;
            }
        }

        public static void DeleteSave()
        {
            if (File.Exists(PrimaryPath)) File.Delete(PrimaryPath);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }
    }
}
