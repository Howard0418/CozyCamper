using System.Collections.Generic;
using UnityEngine;

namespace CozyCamper
{
    public enum ResourceType
    {
        Wood = 0,
        Stone = 1,
        Berry = 2,
        Fiber = 3,
        Quartz = 4,
        Scrap = 5
    }

    public class GatherableNode : MonoBehaviour, IInteractable
    {
        public static readonly List<GatherableNode> ActiveNodes = new List<GatherableNode>();

        public ResourceType Type { get; private set; }
        public int YieldAmount { get; private set; } = 2;
        public bool IsAvailable { get; private set; } = true;
        public string InteractionPrompt => $"[F / 左鍵] 採集 {DisplayName}";
        public bool CanInteract => IsAvailable && CozyGameManager.Instance != null && CozyGameManager.Instance.Mode == PlayMode.OnFoot;
        public Vector3 InteractionPosition => transform.position;
        public string DisplayName => ItemCatalog.GetDisplayName(ToItemId(Type));

        public static ItemId ToItemId(ResourceType t) => t switch
        {
            ResourceType.Wood => ItemId.Wood,
            ResourceType.Stone => ItemId.Stone,
            ResourceType.Fiber => ItemId.Fiber,
            ResourceType.Quartz => ItemId.Quartz,
            ResourceType.Scrap => ItemId.Scrap,
            _ => ItemId.Berry
        };

        private Transform _visualRoot;
        private float _regrowTimer;
        private float _wobbleTimer;
        private Color _popColor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveNodes.Clear();
        }

        public static GatherableNode Spawn(ResourceType type, Vector3 pos)
        {
            var go = new GameObject($"Node_{type}");
            go.transform.position = pos;
            var node = go.AddComponent<GatherableNode>();
            node.Init(type);
            return node;
        }

        private void Init(ResourceType type)
        {
            Type = type;
            ActiveNodes.Add(this);
            InteractionRegistry.Register(this);
            _visualRoot = new GameObject("Visual").transform;
            _visualRoot.SetParent(transform, false);

            switch (type)
            {
                case ResourceType.Wood:
                    YieldAmount = 2;
                    _popColor = new Color(0.68f, 0.45f, 0.24f);
                    BuildFallenLog();
                    break;
                case ResourceType.Stone:
                    YieldAmount = 2;
                    _popColor = new Color(0.62f, 0.66f, 0.72f);
                    BuildMossyRock();
                    break;
                case ResourceType.Berry:
                    YieldAmount = 2;
                    _popColor = new Color(0.92f, 0.28f, 0.36f);
                    BuildBerryBush();
                    break;
                case ResourceType.Fiber:
                    YieldAmount = 2;
                    _popColor = new Color(0.76f, 0.82f, 0.36f);
                    BuildFiberReeds();
                    break;
                case ResourceType.Quartz:
                    YieldAmount = 2;
                    _popColor = new Color(0.45f, 0.88f, 0.96f);
                    BuildQuartzCluster();
                    break;
                case ResourceType.Scrap:
                    YieldAmount = 2;
                    _popColor = new Color(0.76f, 0.56f, 0.38f);
                    BuildScrapSalvage();
                    break;
            }
        }

        private void OnDestroy()
        {
            ActiveNodes.Remove(this);
            InteractionRegistry.Unregister(this);
        }

        public void Interact(GameObject interactor)
        {
            if (TryGather(out ResourceType resType, out int amount))
            {
                var gm = CozyGameManager.Instance;
                int bonus = (gm != null && gm.HarvestBuffTimer > 0f) ? 1 : 0;
                int total = amount + bonus;
                gm?.AddResource(resType, total);
                CozyAudio.Instance?.PlayGather();
                string bonusTag = bonus > 0 ? " (🍵+1)" : "";
                gm?.ShowToast($"+{total} {DisplayName}{bonusTag}！", new Color(0.28f, 0.72f, 0.34f));
                gm?.Quests.NotifyGathered(gm);
            }
        }

        private void BuildFallenLog()
        {
            _visualRoot.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            string logPath = CozyAssetCatalog.ResolvePrefabPath("nature.log") ?? "Models/Nature/log_stack";
            var logGo = CozyVisuals.InstantiateCC0Model(logPath, "LogStackCC0", _visualRoot, Vector3.zero, Vector3.zero, Vector3.one);
            if (logGo != null)
            {
                CozyVisuals.FitModelToBounds(logGo, Vector3.zero, 2.2f, 0.95f);
                return;
            }
            var bark = CozyVisuals.GetMat("wood_bark", new Color(0.46f, 0.30f, 0.17f), 0.15f);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "Log1", _visualRoot, new Vector3(0f, 0.28f, 0f), new Vector3(0.55f, 1.05f, 0.55f), bark, new Vector3(0f, 0f, 90f));
        }

        private void BuildMossyRock()
        {
            _visualRoot.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            string rockPath = CozyAssetCatalog.ResolvePrefabPath("nature.rock") ?? "Models/Nature/rock_largeA";
            var rockGo = CozyVisuals.InstantiateCC0Model(rockPath, "RockCC0", _visualRoot, Vector3.zero, Vector3.zero, Vector3.one);
            if (rockGo != null)
            {
                CozyVisuals.FitModelToBounds(rockGo, Vector3.zero, 1.85f, 1.25f);
                return;
            }
            Mesh rockMesh = CozyVisuals.GetFacetedRockMesh();
            var stone = CozyVisuals.GetMat("stone_main", new Color(0.56f, 0.59f, 0.64f), 0.22f, 0.08f);
            CozyVisuals.CreateCustomMesh("RockA", rockMesh, _visualRoot, new Vector3(0f, 0.35f, 0f), new Vector3(1.55f, 1.0f, 1.35f), stone, new Vector3(8f, 15f, -6f));
        }

        private void BuildBerryBush()
        {
            var berry = CozyVisuals.GetMat("bush_berry", new Color(0.95f, 0.24f, 0.34f), 0.55f, 0f, new Color(0.85f, 0.15f, 0.22f), 0.35f);
            if (CozyVisuals.InstantiateCC0Model("Models/Nature/plant_bushDetailed", "BushCC0", _visualRoot, Vector3.zero, new Vector3(0f, Random.Range(0f, 360f), 0f), Vector3.one * 1.75f) == null)
            {
                var leaf = CozyVisuals.GetMat("bush_leaf", new Color(0.28f, 0.64f, 0.28f), 0.18f);
                CozyVisuals.CreatePart(PrimitiveType.Sphere, "BushA", _visualRoot, new Vector3(0f, 0.52f, 0f), new Vector3(1.35f, 1.05f, 1.35f), leaf);
            }
            Vector3[] bPos =
            {
                new Vector3(0.42f, 0.72f, 0.3f),
                new Vector3(-0.38f, 0.78f, 0.25f),
                new Vector3(0.1f, 0.90f, -0.35f),
                new Vector3(-0.45f, 0.55f, -0.32f),
                new Vector3(0.55f, 0.58f, -0.1f)
            };
            for (int i = 0; i < bPos.Length; i++)
            {
                CozyVisuals.CreatePart(PrimitiveType.Sphere, $"Berry_{i}", _visualRoot, bPos[i], Vector3.one * 0.22f, berry);
            }
        }

        private void BuildFiberReeds()
        {
            var reed = CozyVisuals.GetMat("fiber_reed", new Color(0.68f, 0.78f, 0.34f), 0.15f);
            var tip = CozyVisuals.GetMat("fiber_tip", new Color(0.92f, 0.86f, 0.52f), 0.18f);
            Mesh cone = CozyVisuals.GetConeMesh();
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.32f, 0f, Mathf.Sin(a) * 0.32f);
                CozyVisuals.CreateCustomMesh($"Reed_{i}", cone, _visualRoot, p, new Vector3(0.28f, 1.15f, 0.28f), i % 2 == 0 ? reed : tip, new Vector3(Random.Range(-14f, 14f), a * Mathf.Rad2Deg, 0f));
            }
        }

        private void BuildQuartzCluster()
        {
            var baseRock = CozyVisuals.GetMat("stone_main", new Color(0.56f, 0.59f, 0.64f), 0.22f, 0.08f);
            var crystal = CozyVisuals.GetMat("quartz_glow", new Color(0.45f, 0.88f, 0.98f), 0.82f, 0.2f, new Color(0.28f, 0.78f, 0.95f), 0.8f);
            CozyVisuals.CreateCustomMesh("Base", CozyVisuals.GetFacetedRockMesh(), _visualRoot, new Vector3(0f, 0.28f, 0f), new Vector3(1.3f, 0.7f, 1.2f), baseRock);
            Mesh cone = CozyVisuals.GetConeMesh();
            CozyVisuals.CreateCustomMesh("C1", cone, _visualRoot, new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 1.25f, 0.45f), crystal, new Vector3(8f, 20f, -10f));
            CozyVisuals.CreateCustomMesh("C2", cone, _visualRoot, new Vector3(0.32f, 0.38f, 0.2f), new Vector3(0.32f, 0.95f, 0.32f), crystal, new Vector3(-16f, 45f, 18f));
            CozyVisuals.CreateCustomMesh("C3", cone, _visualRoot, new Vector3(-0.3f, 0.36f, -0.18f), new Vector3(0.34f, 0.88f, 0.34f), crystal, new Vector3(18f, -30f, -16f));
        }

        private void BuildScrapSalvage()
        {
            var rust = CozyVisuals.GetMat("scrap_rust", new Color(0.62f, 0.42f, 0.28f), 0.35f, 0.55f);
            var steel = CozyVisuals.GetMat("scrap_steel", new Color(0.58f, 0.64f, 0.70f), 0.6f, 0.7f);
            _visualRoot.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "PlateA", _visualRoot, new Vector3(0f, 0.32f, 0f), new Vector3(1.25f, 0.45f, 0.95f), rust, new Vector3(6f, 12f, -8f));
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "Gear", _visualRoot, new Vector3(0.35f, 0.58f, 0.2f), new Vector3(0.62f, 0.14f, 0.62f), steel, new Vector3(22f, 0f, 18f));
        }

        public bool TryGather(out ResourceType type, out int amount)
        {
            type = Type;
            amount = YieldAmount;
            if (!IsAvailable) return false;

            IsAvailable = false;
            _regrowTimer = 42f;
            _wobbleTimer = 0.2f;
            CozyVisuals.SpawnPopParticles(transform.position + Vector3.up * 0.5f, _popColor, 10, 0.16f);
            _visualRoot.gameObject.SetActive(false);
            return true;
        }

        private void Update()
        {
            if (!IsAvailable)
            {
                _regrowTimer -= Time.deltaTime;
                if (_regrowTimer <= 0f)
                {
                    IsAvailable = true;
                    _visualRoot.gameObject.SetActive(true);
                    _wobbleTimer = 0.35f;
                }
            }

            if (_wobbleTimer > 0f && _visualRoot.gameObject.activeSelf)
            {
                _wobbleTimer -= Time.deltaTime;
                float s = 1f + Mathf.Sin(_wobbleTimer * 28f) * 0.12f * (_wobbleTimer / 0.35f);
                _visualRoot.localScale = Vector3.one * s;
                if (_wobbleTimer <= 0f) _visualRoot.localScale = Vector3.one;
            }
        }
    }
}
