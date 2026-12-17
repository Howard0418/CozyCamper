using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CozyCamper.Editor
{
    /// <summary>
    /// Automatically wires imported Forst Conifers [BOTD] URP prefabs into Resources/Realistic/ConiferCatalog.asset
    /// whenever scripts compile in the Unity Editor.
    /// </summary>
    [InitializeOnLoad]
    public static class ConiferCatalogSync
    {
        private const string AssetPath = "Assets/Resources/Realistic/ConiferCatalog.asset";

        static ConiferCatalogSync()
        {
            EditorApplication.delayCall += SyncCatalog;
        }

        [MenuItem("CozyCamper/Sync Realistic Conifers Catalog")]
        public static void SyncCatalog()
        {
            string[] prefabPaths =
            {
                "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Small BOTD URP.prefab",
                "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Medium BOTD URP.prefab",
                "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Tall BOTD URP.prefab",
                "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Bare BOTD URP.prefab"
            };

            var loaded = new List<GameObject>();
            foreach (string p in prefabPaths)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go != null) loaded.Add(go);
            }
            if (loaded.Count == 0) return;

            var windGo = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Forst/CTI Runtime Components/CTI Runtime Components URP 14plus/Prefabs/CTI Windzone URP.prefab");

            var catalog = AssetDatabase.LoadAssetAtPath<ConiferCatalog>(AssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ConiferCatalog>();
                AssetDatabase.CreateAsset(catalog, AssetPath);
            }

            catalog.coniferPrefabs = loaded.ToArray();
            catalog.windzonePrefab = windGo;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }
    }
}
