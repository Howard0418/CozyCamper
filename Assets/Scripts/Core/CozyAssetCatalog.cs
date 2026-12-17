using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyCamper
{
    public enum AssetStyleMode
    {
        StylizedFallback = 0,
        RealisticPBR = 1
    }

    [Serializable]
    public struct PrefabAssetEntry
    {
        public string key;
        public string realisticResourcePath;
        public string fallbackResourcePath;
        public float defaultScale;
    }

    [Serializable]
    public struct PbrMaterialEntry
    {
        public string key;
        public string albedoPath;
        public string normalPath;
        public string roughnessOrMaskPath;
        public float tiling;
        public float smoothness;
        public float metallic;
    }

    /// <summary>
    /// Data-driven asset & PBR material registry for progressive realistic art upgrades (M1–M5).
    /// Resolves realistic PBR prefabs/textures under Resources/Realistic/ when available,
    /// and cleanly falls back to existing CC0/procedural assets with zero runtime errors.
    /// </summary>
    public static class CozyAssetCatalog
    {
        public static AssetStyleMode ActiveStyle { get; set; } = AssetStyleMode.RealisticPBR;

        private static readonly Dictionary<string, PrefabAssetEntry> Prefabs = new Dictionary<string, PrefabAssetEntry>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, PbrMaterialEntry> Materials = new Dictionary<string, PbrMaterialEntry>(StringComparer.OrdinalIgnoreCase);
        private static bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Prefabs.Clear();
            Materials.Clear();
            _initialized = false;
        }

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            // Default semantic bindings: M1–M5 simply drops realistic PBR assets into Resources/Realistic/...
            RegisterPrefab("van.exterior", "Realistic/Vehicles/CamperVan_PBR", "Models/CamperVan", 1.0f);
            RegisterPrefab("nature.pine", "Realistic/Nature/Pine_LOD", "Models/Nature/tree_pineDefaultA", 2.8f);
            RegisterPrefab("nature.oak", "Realistic/Nature/Oak_LOD", "Models/Nature/tree_oak", 2.8f);
            RegisterPrefab("nature.rock", "Realistic/Models/boulder/boulder", "Models/Nature/rock_largeA", 1.4f);
            RegisterPrefab("nature.log", "Realistic/Models/fallen_log/fallen_log", "Models/Nature/log_stack", 1.2f);
            RegisterPrefab("furniture.bed", "Realistic/Furniture/CamperBed_PBR", "Models/Furniture/bedSingle", 1.0f);
            RegisterPrefab("furniture.kitchen", "Realistic/Furniture/CamperKitchen_PBR", "Models/Furniture/kitchenStove", 1.0f);
            RegisterPrefab("furniture.table", "Realistic/Models/wood_table/wood_table", "Models/Furniture/table", 1.0f);
            RegisterPrefab("furniture.cabinet", "Realistic/Models/wood_cabinet/wood_cabinet", "Models/Furniture/bookcaseOpen", 1.0f);
            RegisterPrefab("furniture.lamp", "Realistic/Models/lantern/lantern", "Models/Furniture/lampRoundFloor", 1.0f);

            RegisterMaterial("terrain.grass", "Realistic/Textures/grass_albedo", "Realistic/Textures/grass_normal", "Realistic/Textures/grass_rough", 24f, 0.12f, 0f);
            RegisterMaterial("terrain.dirt", "Realistic/Textures/dirt_albedo", "Realistic/Textures/dirt_normal", "Realistic/Textures/dirt_rough", 24f, 0.15f, 0f);
            RegisterMaterial("terrain.rock", "Realistic/Textures/rock_albedo", "Realistic/Textures/rock_normal", "Realistic/Textures/rock_rough", 18f, 0.22f, 0f);
            RegisterMaterial("terrain.asphalt", "Realistic/Textures/asphalt_albedo", "Realistic/Textures/asphalt_normal", "Realistic/Textures/asphalt_rough", 20f, 0.28f, 0f);
            RegisterMaterial("cabin.oak", "Realistic/Textures/oak_albedo", "Realistic/Textures/oak_normal", "Realistic/Textures/oak_rough", 3f, 0.35f, 0f);
        }

        public static void RegisterPrefab(string key, string realisticPath, string fallbackPath, float defaultScale = 1f)
        {
            Prefabs[key] = new PrefabAssetEntry
            {
                key = key,
                realisticResourcePath = realisticPath,
                fallbackResourcePath = fallbackPath,
                defaultScale = defaultScale
            };
        }

        public static void RegisterMaterial(string key, string albedoPath, string normalPath, string roughPath, float tiling = 1f, float smoothness = 0.25f, float metallic = 0f)
        {
            Materials[key] = new PbrMaterialEntry
            {
                key = key,
                albedoPath = albedoPath,
                normalPath = normalPath,
                roughnessOrMaskPath = roughPath,
                tiling = tiling,
                smoothness = smoothness,
                metallic = metallic
            };
        }

        public static string ResolvePrefabPath(string key)
        {
            EnsureInitialized();
            if (!Prefabs.TryGetValue(key, out var entry)) return null;

            if (ActiveStyle == AssetStyleMode.RealisticPBR && !string.IsNullOrEmpty(entry.realisticResourcePath))
            {
                if (Resources.Load<GameObject>(entry.realisticResourcePath) != null)
                    return entry.realisticResourcePath;
            }
            return entry.fallbackResourcePath;
        }

        public static bool TryGetPbrMaterialEntry(string key, out PbrMaterialEntry entry)
        {
            EnsureInitialized();
            return Materials.TryGetValue(key, out entry);
        }
    }
}
