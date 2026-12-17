using System.Collections.Generic;
using UnityEngine;

namespace CozyCamper
{
    public enum RegionId
    {
        SunlitMeadow = 0,
        EmeraldLake = 1,
        AmberRidge = 2,
        CloudPeak = 3
    }

    public static class RegionSystem
    {
        public const int TotalRegions = 4;
        private static readonly HashSet<RegionId> Unlocked = new HashSet<RegionId> { RegionId.SunlitMeadow };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Unlocked.Clear();
            Unlocked.Add(RegionId.SunlitMeadow);
        }

        public static bool IsUnlocked(RegionId id) => Unlocked.Contains(id);
        public static int UnlockedCount => Unlocked.Count;

        public static void Unlock(RegionId id)
        {
            if (Unlocked.Add(id))
            {
                GameEvents.RaiseRegionUnlocked(id.ToString());
            }
        }

        public static string GetDisplayName(RegionId id) => id switch
        {
            RegionId.EmeraldLake => "翠湖松林",
            RegionId.AmberRidge => "琥珀高原 (風力 1.5x)",
            RegionId.CloudPeak => "雲端觀測嶺 (風力 1.75x)",
            _ => "晨光草谷"
        };

        public static RegionId GetRegionAt(Vector3 pos)
        {
            if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(42f, 32f)) < 32f)
                return RegionId.EmeraldLake;
            if (pos.x < -28f && pos.z > 20f)
                return RegionId.AmberRidge;
            if (pos.z < -62f)
                return RegionId.CloudPeak;
            return RegionId.SunlitMeadow;
        }

        public static float GetWindMultiplierAt(Vector3 pos)
        {
            var r = GetRegionAt(pos);
            if (r == RegionId.CloudPeak) return 1.75f;
            if (r == RegionId.AmberRidge) return 1.5f;
            return 1.0f;
        }

        public static List<int> ExportUnlockedIds()
        {
            var list = new List<int>();
            foreach (var r in Unlocked) list.Add((int)r);
            return list;
        }

        public static void ImportUnlockedIds(List<int> ids)
        {
            Reset();
            if (ids == null) return;
            foreach (int i in ids) Unlocked.Add((RegionId)i);
        }
    }

    /// <summary>
    /// Interactable wooden trail barrier that unlocks Emerald Lake or Amber Ridge when repaired with gathered resources.
    /// </summary>
    public class RegionGateInteractable : MonoBehaviour, IInteractable
    {
        public static readonly List<RegionGateInteractable> ActiveGates = new List<RegionGateInteractable>();

        public RegionId TargetRegion { get; private set; }
        public int WoodCost { get; private set; }
        public int StoneCost { get; private set; }

        public string InteractionPrompt => $"[F] 修復路橋解鎖【{RegionSystem.GetDisplayName(TargetRegion)}】(木×{WoodCost} 石×{StoneCost})";
        public bool CanInteract => !RegionSystem.IsUnlocked(TargetRegion) && CozyGameManager.Instance != null && CozyGameManager.Instance.Mode == PlayMode.OnFoot;
        public Vector3 InteractionPosition => transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStatics() => ActiveGates.Clear();

        public static RegionGateInteractable Spawn(RegionId target, Vector3 pos, float yaw, int woodCost, int stoneCost, Transform parent)
        {
            var go = new GameObject($"RegionGate_{target}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var gate = go.AddComponent<RegionGateInteractable>();
            gate.Init(target, woodCost, stoneCost);
            return gate;
        }

        private void Init(RegionId target, int woodCost, int stoneCost)
        {
            TargetRegion = target;
            WoodCost = woodCost;
            StoneCost = stoneCost;
            ActiveGates.Add(this);
            InteractionRegistry.Register(this);

            if (RegionSystem.IsUnlocked(target))
            {
                gameObject.SetActive(false);
                return;
            }

            var postMat = CozyVisuals.GetMat("gate_post", new Color(0.50f, 0.34f, 0.20f), 0.16f);
            var barMat = CozyVisuals.GetMat("gate_bar", new Color(0.88f, 0.68f, 0.32f), 0.22f);
            var glowMat = CozyVisuals.GetMat("gate_lantern", new Color(1f, 0.82f, 0.35f), 0.3f, 0f, new Color(1f, 0.72f, 0.25f), 1.9f);

            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "PostL", transform, new Vector3(-2.6f, 1.1f, 0f), new Vector3(0.32f, 1.1f, 0.32f), postMat);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "PostR", transform, new Vector3(2.6f, 1.1f, 0f), new Vector3(0.32f, 1.1f, 0.32f), postMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "CrossBar1", transform, new Vector3(0f, 1.45f, 0f), new Vector3(5.6f, 0.28f, 0.22f), barMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "CrossBar2", transform, new Vector3(0f, 0.85f, 0f), new Vector3(5.2f, 0.22f, 0.18f), postMat);
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "LanternL", transform, new Vector3(-2.6f, 2.35f, 0f), Vector3.one * 0.42f, glowMat);
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "LanternR", transform, new Vector3(2.6f, 2.35f, 0f), Vector3.one * 0.42f, glowMat);
        }

        private void OnDestroy()
        {
            ActiveGates.Remove(this);
            InteractionRegistry.Unregister(this);
        }

        public void SyncWithUnlockState()
        {
            gameObject.SetActive(!RegionSystem.IsUnlocked(TargetRegion));
        }

        public void Interact(GameObject interactor)
        {
            if (RegionSystem.IsUnlocked(TargetRegion)) return;
            var gm = CozyGameManager.Instance;
            if (gm == null) return;

            if (!gm.TrySpendResources(WoodCost, StoneCost, 0))
            {
                gm.ShowToast($"材料不足！解鎖需要 木×{WoodCost} 石×{StoneCost}", new Color(0.92f, 0.35f, 0.3f));
                return;
            }

            RegionSystem.Unlock(TargetRegion);
            CozyAudio.Instance?.PlayHarvest();
            CozyVisuals.SpawnPopParticles(transform.position + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.35f), 14, 0.2f);
            gm.ShowToast($"🎉 已開通新區域：【{RegionSystem.GetDisplayName(TargetRegion)}】！", new Color(0.24f, 0.78f, 0.45f));
            gm.Quests.NotifyRegionUnlocked(TargetRegion, gm);
            gameObject.SetActive(false);
            gm.SaveGame(true);
        }
    }
}
