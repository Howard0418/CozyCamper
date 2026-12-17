using System.Collections.Generic;
using UnityEngine;

namespace CozyCamper
{
    public enum RoofModuleType
    {
        CozyBed = 0,
        CampKitchen = 1,
        DiningTable = 2,
        StorageCabinet = 3,
        IndoorPlant = 4,
        CabinLamp = 5,
        CozyRug = 6,
        GreenPowerKit = 7
    }

    [System.Serializable]
    public struct SavedRoofModule
    {
        public int gx;
        public int gz;
        public int type;
        public int rotSteps;
    }

    public class RoofModuleSpec
    {
        public RoofModuleType Type;
        public string Name;
        public string EffectDesc;
        public int WoodCost;
        public int StoneCost;
        public int BerryCost;
        public int FiberCost;
    }

    /// <summary>
    /// Camper van interior modular furniture & living space designer (3x4 cabin floor grid).
    /// Press B to open the cutaway roof view and decorate inside the van!
    /// </summary>
    public class RoofBuildSystem : MonoBehaviour
    {
        public const int GridW = 3; // X: 0..2 (across van width)
        public const int GridL = 4; // Z: 0..3 (along cabin length)
        public const float CellSize = 0.74f;

        public static readonly RoofModuleSpec[] Catalog =
        {
            new RoofModuleSpec { Type = RoofModuleType.CozyBed,        Name = "溫暖木床鋪",   EffectDesc = "解鎖 [H] 車內睡覺休息",     WoodCost = 2, StoneCost = 0, BerryCost = 0, FiberCost = 1 },
            new RoofModuleSpec { Type = RoofModuleType.CampKitchen,    Name = "迷你流理台爐", EffectDesc = "解鎖 [G]/[K] 車內烹飪",     WoodCost = 2, StoneCost = 2, BerryCost = 0, FiberCost = 0 },
            new RoofModuleSpec { Type = RoofModuleType.DiningTable,    Name = "折疊木餐桌椅", EffectDesc = "溫馨用餐＆閱讀角落",       WoodCost = 2, StoneCost = 0, BerryCost = 0, FiberCost = 1 },
            new RoofModuleSpec { Type = RoofModuleType.StorageCabinet, Name = "木質收納櫃",   EffectDesc = "溫馨原木抽屜儲物櫃",       WoodCost = 2, StoneCost = 1, BerryCost = 0, FiberCost = 0 },
            new RoofModuleSpec { Type = RoofModuleType.IndoorPlant,    Name = "窗邊向日葵盆", EffectDesc = "車內綠意・定時收成漿果",   WoodCost = 1, StoneCost = 0, BerryCost = 1, FiberCost = 0 },
            new RoofModuleSpec { Type = RoofModuleType.CabinLamp,      Name = "車內暖光壁燈", EffectDesc = "溫馨黃光（夜晚超療癒）",   WoodCost = 1, StoneCost = 1, BerryCost = 0, FiberCost = 0 },
            new RoofModuleSpec { Type = RoofModuleType.CozyRug,        Name = "編織暖心地毯", EffectDesc = "柔和雙色地毯裝飾",         WoodCost = 0, StoneCost = 0, BerryCost = 0, FiberCost = 2 },
            new RoofModuleSpec { Type = RoofModuleType.GreenPowerKit,  Name = "車載綠能電池", EffectDesc = "提供 +5.0%/s 再生電力",    WoodCost = 1, StoneCost = 2, BerryCost = 0, FiberCost = 0 }
        };

        private class PlacedModule
        {
            public RoofModuleType Type;
            public int RotationSteps;
            public GameObject Root;
            public Light LanternLight;
            public Transform CropVisual;
            public float CropTimer;
        }

        public int SelectedIndex { get; private set; }
        public int CursorX { get; private set; } = 1;
        public int CursorZ { get; private set; } = 1;
        public int RotationSteps { get; private set; }
        public float SolarPowerPerSecond { get; private set; }
        public float WindPowerPerSecond { get; private set; }
        public bool HasKitchen { get; private set; }
        public bool HasRestArea { get; private set; }
        public int PlacedCount => _placed.Count;

        private Transform _interiorOrigin;
        private readonly Dictionary<Vector2Int, PlacedModule> _placed = new Dictionary<Vector2Int, PlacedModule>();
        private GameObject _gridOverlayRoot;
        private GameObject _ghostRoot;
        private int _lastGhostType = -1;

        public void Init(Transform interiorFloorOrigin)
        {
            _interiorOrigin = interiorFloorOrigin;
            BuildGridOverlay();
            SetBuildOverlayVisible(false);
        }

        private void BuildGridOverlay()
        {
            _gridOverlayRoot = new GameObject("InteriorGridOverlay");
            _gridOverlayRoot.transform.SetParent(_interiorOrigin, false);
            var gridMat = CozyVisuals.GetGhostMat("int_grid_cell", new Color(1f, 0.94f, 0.65f, 0.28f));

            for (int x = 0; x < GridW; x++)
            {
                for (int z = 0; z < GridL; z++)
                {
                    Vector3 p = GridToLocal(x, z);
                    CozyVisuals.CreatePart(PrimitiveType.Cube, $"Cell_{x}_{z}", _gridOverlayRoot.transform, p + Vector3.up * 0.015f, new Vector3(CellSize * 0.9f, 0.015f, CellSize * 0.9f), gridMat);
                }
            }
        }

        public void SetBuildOverlayVisible(bool visible)
        {
            if (_gridOverlayRoot != null) _gridOverlayRoot.SetActive(visible);
            if (!visible && _ghostRoot != null)
            {
                Destroy(_ghostRoot);
                _ghostRoot = null;
                _lastGhostType = -1;
            }
            else if (visible)
            {
                RefreshGhost();
            }
        }

        public Vector3 GridToLocal(int gx, int gz)
        {
            float lx = (gx - (GridW - 1) * 0.5f) * CellSize;
            float lz = (gz - (GridL - 1) * 0.5f) * CellSize;
            return new Vector3(lx, 0f, lz);
        }

        public void TickBuildMode(float dt)
        {
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    SelectedIndex = i;
                    RefreshGhost();
                }
            }

            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) CursorX = Mathf.Max(0, CursorX - 1);
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) CursorX = Mathf.Min(GridW - 1, CursorX + 1);
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) CursorZ = Mathf.Min(GridL - 1, CursorZ + 1);
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) CursorZ = Mathf.Max(0, CursorZ - 1);

            if (Input.GetKeyDown(KeyCode.R))
            {
                RotationSteps = (RotationSteps + 1) % 4;
            }

            RefreshGhost();
            if (_ghostRoot != null)
            {
                _ghostRoot.transform.localPosition = GridToLocal(CursorX, CursorZ);
                _ghostRoot.transform.localRotation = Quaternion.Euler(0f, RotationSteps * 90f, 0f);
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0))
            {
                TryPlaceAtCursor();
            }
            else if (Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.Backspace) || Input.GetMouseButtonDown(1))
            {
                TryRemoveAtCursor();
            }
        }

        public void TickRoofProduction(float dt, bool isNightOrSunset)
        {
            foreach (var kv in _placed)
            {
                var mod = kv.Value;
                if (mod.LanternLight != null)
                {
                    mod.LanternLight.intensity = isNightOrSunset ? 3.8f : 1.0f;
                }
                if (mod.Type == RoofModuleType.IndoorPlant && mod.CropVisual != null)
                {
                    mod.CropTimer += dt;
                    float grow01 = Mathf.Clamp01(mod.CropTimer / 18f);
                    mod.CropVisual.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.0f, grow01);
                    if (mod.CropTimer >= 18f)
                    {
                        mod.CropTimer = 0f;
                        CozyGameManager.Instance.AddResource(ResourceType.Berry, 1);
                        CozyAudio.Instance?.PlayHarvest();
                        CozyVisuals.SpawnPopParticles(mod.Root.transform.position + Vector3.up * 0.4f, new Color(1f, 0.85f, 0.25f), 6, 0.1f);
                        CozyGameManager.Instance.ShowToast("🌻 車內盆栽收成 +1 漿果！", new Color(0.95f, 0.72f, 0.18f));
                    }
                }
            }
        }

        private void RefreshGhost()
        {
            if (_ghostRoot != null && _lastGhostType == SelectedIndex) return;
            if (_ghostRoot != null) Destroy(_ghostRoot);

            _lastGhostType = SelectedIndex;
            _ghostRoot = new GameObject("InteriorBuildGhost");
            _ghostRoot.transform.SetParent(_interiorOrigin, false);
            BuildFurnitureGeometry(Catalog[SelectedIndex].Type, _ghostRoot.transform, true, out _, out _);
        }

        private void TryPlaceAtCursor()
        {
            var key = new Vector2Int(CursorX, CursorZ);
            if (_placed.ContainsKey(key))
            {
                CozyGameManager.Instance.ShowToast("這格已經擺放家具囉！（按右鍵或 X 可拆除）", new Color(0.95f, 0.55f, 0.25f));
                return;
            }

            var spec = Catalog[SelectedIndex];
            var gm = CozyGameManager.Instance;
            if (!gm.Inventory.Has(ItemId.Wood, spec.WoodCost) || !gm.Inventory.Has(ItemId.Stone, spec.StoneCost)
                || !gm.Inventory.Has(ItemId.Berry, spec.BerryCost) || !gm.Inventory.Has(ItemId.Fiber, spec.FiberCost))
            {
                gm.ShowToast($"材料不足！需要 木:{spec.WoodCost} 石:{spec.StoneCost} 果:{spec.BerryCost} 纖:{spec.FiberCost}", new Color(0.92f, 0.35f, 0.3f));
                return;
            }
            gm.Inventory.TryConsume(ItemId.Wood, spec.WoodCost);
            gm.Inventory.TryConsume(ItemId.Stone, spec.StoneCost);
            gm.Inventory.TryConsume(ItemId.Berry, spec.BerryCost);
            gm.Inventory.TryConsume(ItemId.Fiber, spec.FiberCost);

            PlaceModuleInternal(CursorX, CursorZ, spec.Type, RotationSteps);
            CozyAudio.Instance?.PlayBuildPlace();
            CozyVisuals.SpawnPopParticles(_placed[key].Root.transform.position + Vector3.up * 0.35f, new Color(0.95f, 0.84f, 0.55f), 8, 0.11f);
            gm.ShowToast($"已佈置車內家具：【{spec.Name}】！", new Color(0.28f, 0.78f, 0.45f));
            gm.Quests.NotifyInteriorPlaced(_placed.Count, gm);
            gm.SaveGame(true);
        }

        public void PlaceModuleInternal(int gx, int gz, RoofModuleType type, int rotSteps)
        {
            gx = Mathf.Clamp(gx, 0, GridW - 1);
            gz = Mathf.Clamp(gz, 0, GridL - 1);
            int typeIdx = Mathf.Clamp((int)type, 0, Catalog.Length - 1);
            RoofModuleType safeType = (RoofModuleType)typeIdx;

            var key = new Vector2Int(gx, gz);
            if (_placed.ContainsKey(key)) return;

            var root = new GameObject($"InteriorItem_{safeType}_{gx}_{gz}");
            root.transform.SetParent(_interiorOrigin, false);
            root.transform.localPosition = GridToLocal(gx, gz);
            root.transform.localRotation = Quaternion.Euler(0f, rotSteps * 90f, 0f);

            BuildFurnitureGeometry(safeType, root.transform, false, out Light lantern, out Transform crop);

            _placed[key] = new PlacedModule
            {
                Type = safeType,
                RotationSteps = rotSteps,
                Root = root,
                LanternLight = lantern,
                CropVisual = crop,
                CropTimer = 0f
            };
            RecalculateBonuses();
        }

        public void ClearAllPlaced()
        {
            foreach (var kv in _placed)
            {
                if (kv.Value.Root != null) Destroy(kv.Value.Root);
            }
            _placed.Clear();
            RecalculateBonuses();
        }

        public void PlaceStarterCabinLayout()
        {
            if (_placed.Count > 0) return;
            PlaceModuleInternal(0, 0, RoofModuleType.CozyBed, 0);
            PlaceModuleInternal(1, 1, RoofModuleType.CozyRug, 0);
        }

        public List<SavedRoofModule> ExportSavedModules()
        {
            var list = new List<SavedRoofModule>();
            foreach (var kv in _placed)
            {
                list.Add(new SavedRoofModule
                {
                    gx = kv.Key.x,
                    gz = kv.Key.y,
                    type = (int)kv.Value.Type,
                    rotSteps = kv.Value.RotationSteps
                });
            }
            return list;
        }

        private void TryRemoveAtCursor()
        {
            var key = new Vector2Int(CursorX, CursorZ);
            if (!_placed.TryGetValue(key, out var mod)) return;

            var spec = Catalog[(int)mod.Type];
            CozyGameManager.Instance.Inventory.Add(ItemId.Wood, spec.WoodCost);
            CozyGameManager.Instance.Inventory.Add(ItemId.Stone, spec.StoneCost);
            CozyGameManager.Instance.Inventory.Add(ItemId.Berry, spec.BerryCost);
            CozyGameManager.Instance.Inventory.Add(ItemId.Fiber, spec.FiberCost);

            Destroy(mod.Root);
            _placed.Remove(key);
            RecalculateBonuses();
            CozyAudio.Instance?.PlayGather();
            CozyGameManager.Instance.ShowToast($"已收回【{spec.Name}】並全額退還材料", new Color(0.85f, 0.72f, 0.35f));
            CozyGameManager.Instance.SaveGame(true);
        }

        private void RecalculateBonuses()
        {
            float solar = 0f;
            float wind = 0f;
            bool kitchen = false;
            bool rest = false;
            foreach (var kv in _placed)
            {
                if (kv.Value.Type == RoofModuleType.GreenPowerKit) { solar += 3.0f; wind += 2.0f; }
                else if (kv.Value.Type == RoofModuleType.CampKitchen) kitchen = true;
                else if (kv.Value.Type == RoofModuleType.CozyBed || kv.Value.Type == RoofModuleType.DiningTable) rest = true;
            }
            SolarPowerPerSecond = solar;
            WindPowerPerSecond = wind;
            HasKitchen = kitchen;
            HasRestArea = rest;
        }

        private static GameObject TryAttachCC0Furniture(string resourcePath, Transform parent, bool isGhost, float targetMaxXZ, float targetMaxY)
        {
            var inst = CozyVisuals.InstantiateCC0Model(resourcePath, "CC0Model", parent, Vector3.zero, Vector3.zero, Vector3.one, true, !isGhost);
            if (inst == null) return null;

            // Compute bounds from sharedMesh in inst-local space so it works reliably even when parent is inactive (e.g. on save load)
            var filters = inst.GetComponentsInChildren<MeshFilter>(true);
            bool hasBounds = false;
            Bounds localBounds = default;
            Matrix4x4 rootInv = inst.transform.worldToLocalMatrix;
            for (int i = 0; i < filters.Length; i++)
            {
                var mesh = filters[i].sharedMesh;
                if (mesh == null) continue;
                Matrix4x4 toRoot = rootInv * filters[i].transform.localToWorldMatrix;
                Bounds mb = mesh.bounds;
                Vector3 c = mb.center;
                Vector3 e = mb.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 pt = toRoot.MultiplyPoint3x4(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                    if (!hasBounds) { localBounds = new Bounds(pt, Vector3.zero); hasBounds = true; }
                    else localBounds.Encapsulate(pt);
                }
            }

            if (hasBounds)
            {
                Vector3 size = localBounds.size;
                float maxXZ = Mathf.Max(0.01f, Mathf.Max(size.x, size.z));
                float maxY = Mathf.Max(0.01f, size.y);
                float scale = Mathf.Min(targetMaxXZ / maxXZ, targetMaxY / maxY);
                inst.transform.localScale = Vector3.one * scale;
                Vector3 bottomCenter = new Vector3(localBounds.center.x, localBounds.min.y, localBounds.center.z);
                inst.transform.localPosition = -bottomCenter * scale;
            }

            if (isGhost)
            {
                var renderers = inst.GetComponentsInChildren<Renderer>(true);
                var ghostMat = CozyVisuals.GetGhostMat("g_ok", new Color(0.35f, 0.95f, 0.55f, 0.55f));
                for (int i = 0; i < renderers.Length; i++)
                {
                    var mats = new Material[renderers[i].sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = ghostMat;
                    renderers[i].sharedMaterials = mats;
                }
            }
            return inst;
        }

        private void BuildFurnitureGeometry(RoofModuleType type, Transform parent, bool isGhost, out Light lanternLight, out Transform cropVisual)
        {
            lanternLight = null;
            cropVisual = null;

            Material powerGlow = isGhost ? CozyVisuals.GetGhostMat("g_ok", new Color(0.35f, 0.95f, 0.55f, 0.55f)) : CozyVisuals.GetMat("int_power_core", new Color(0.24f, 0.84f, 0.68f), 0.8f, 0.3f, new Color(0.18f, 0.75f, 0.58f), 1.6f);

            switch (type)
            {
                case RoofModuleType.CozyBed:
                    if (TryAttachCC0Furniture("Models/Furniture/bedSingle", parent, isGhost, 1.28f, 0.68f) != null) return;
                    break;

                case RoofModuleType.CampKitchen:
                    if (TryAttachCC0Furniture("Models/Furniture/kitchenStove", parent, isGhost, 0.72f, 0.84f) != null) return;
                    break;

                case RoofModuleType.DiningTable:
                    if (TryAttachCC0Furniture(CozyAssetCatalog.ResolvePrefabPath("furniture.table") ?? "Models/Furniture/table", parent, isGhost, 0.74f, 0.66f) != null) return;
                    break;

                case RoofModuleType.StorageCabinet:
                    if (TryAttachCC0Furniture(CozyAssetCatalog.ResolvePrefabPath("furniture.cabinet") ?? "Models/Furniture/bookcaseOpen", parent, isGhost, 0.68f, 0.92f) != null) return;
                    break;

                case RoofModuleType.IndoorPlant:
                    var growPivot = new GameObject("PlantGrowPivot").transform;
                    growPivot.SetParent(parent, false);
                    var plantGo = TryAttachCC0Furniture("Models/Furniture/pottedPlant", growPivot, isGhost, 0.52f, 0.72f);
                    if (plantGo != null)
                    {
                        cropVisual = growPivot;
                        return;
                    }
                    Destroy(growPivot.gameObject);
                    break;

                case RoofModuleType.CabinLamp:
                    var lampGo = TryAttachCC0Furniture(CozyAssetCatalog.ResolvePrefabPath("furniture.lamp") ?? "Models/Furniture/lampRoundFloor", parent, isGhost, 0.44f, 0.68f);
                    if (lampGo != null)
                    {
                        if (!isGhost)
                        {
                            var lGo = new GameObject("CabinLampLight");
                            lGo.transform.SetParent(parent, false);
                            lGo.transform.localPosition = new Vector3(0f, 0.92f, 0f);
                            var l = lGo.AddComponent<Light>();
                            l.type = LightType.Point;
                            l.color = new Color(1f, 0.82f, 0.45f);
                            l.range = 8.5f;
                            l.intensity = 1.9f;
                            lanternLight = l;
                        }
                        return;
                    }
                    break;

                case RoofModuleType.CozyRug:
                    if (TryAttachCC0Furniture("Models/Furniture/rugRounded", parent, isGhost, 0.72f, 0.08f) != null) return;
                    break;

                case RoofModuleType.GreenPowerKit:
                    if (TryAttachCC0Furniture("Models/Furniture/kitchenCabinet", parent, isGhost, 0.64f, 0.58f) != null)
                    {
                        CozyVisuals.CreatePart(PrimitiveType.Cube, "PowerCoreGlow", parent, new Vector3(0f, 0.60f, 0f), new Vector3(0.46f, 0.06f, 0.36f), powerGlow);
                        return;
                    }
                    break;
            }

            // Procedural fallback if CC0 model is ever missing
            Material woodMat = isGhost ? CozyVisuals.GetGhostMat("g_ok", new Color(0.35f, 0.95f, 0.55f, 0.55f)) : CozyVisuals.GetMat("int_wood", new Color(0.82f, 0.62f, 0.38f), 0.24f);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "FallbackItem", parent, new Vector3(0f, 0.25f, 0f), new Vector3(0.55f, 0.50f, 0.55f), woodMat);
        }
    }
}
