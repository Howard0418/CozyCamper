using UnityEngine;

namespace CozyCamper
{
    /// <summary>
    /// Holds runtime references to imported Conifers [BOTD] URP prefabs & Windzone.
    /// Automatically populated by ConiferCatalogSync in the Editor.
    /// </summary>
    public class ConiferCatalog : ScriptableObject
    {
        public GameObject[] coniferPrefabs;
        public GameObject windzonePrefab;
    }
}
