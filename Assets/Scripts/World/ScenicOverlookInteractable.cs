using System.Collections.Generic;
using UnityEngine;

namespace CozyCamper
{
    /// <summary>
    /// Discoverable scenic overlook signpost & brass viewing scope inspired by national park viewpoints.
    /// Grants a cozy morale battery boost and progresses the Scenic Explorer quest.
    /// </summary>
    public class ScenicOverlookInteractable : MonoBehaviour, IInteractable
    {
        public static readonly HashSet<string> DiscoveredIds = new HashSet<string>();

        public string OverlookId { get; private set; }
        public string DisplayTitle { get; private set; }
        public string PostcardNote { get; private set; }

        public string InteractionPrompt => $"[F] 打卡絕景觀景點：【{DisplayTitle}】";
        public bool CanInteract => !DiscoveredIds.Contains(OverlookId) && CozyGameManager.Instance != null && CozyGameManager.Instance.Mode == PlayMode.OnFoot;
        public Vector3 InteractionPosition => transform.position;

        private GameObject _beaconOrb;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetStatics() => DiscoveredIds.Clear();

        public static ScenicOverlookInteractable Spawn(string id, string title, string note, Vector3 pos, float yaw, Transform parent)
        {
            var go = new GameObject($"ScenicOverlook_{id}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var comp = go.AddComponent<ScenicOverlookInteractable>();
            comp.Init(id, title, note);
            return comp;
        }

        private void Init(string id, string title, string note)
        {
            OverlookId = id;
            DisplayTitle = title;
            PostcardNote = note;
            InteractionRegistry.Register(this);

            var woodMat = CozyVisuals.GetPbrMat("cabin.oak", new Color(0.76f, 0.62f, 0.46f), 0.28f, 0f, 0.7f);
            var brassMat = CozyVisuals.GetMat("overlook_brass", new Color(0.84f, 0.68f, 0.34f), 0.78f, 0.75f);
            var beaconMat = CozyVisuals.GetMat("overlook_beacon", new Color(1f, 0.88f, 0.42f), 0.3f, 0f, new Color(1f, 0.80f, 0.25f), 2.4f);

            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "Post", transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.16f, 0.65f, 0.16f), woodMat);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "Scope", transform, new Vector3(0f, 1.38f, 0.08f), new Vector3(0.14f, 0.34f, 0.14f), brassMat, new Vector3(82f, 0f, 0f));
            _beaconOrb = CozyVisuals.CreatePart(PrimitiveType.Sphere, "Beacon", transform, new Vector3(0f, 1.78f, 0f), Vector3.one * 0.22f, beaconMat);
            if (DiscoveredIds.Contains(OverlookId)) _beaconOrb.SetActive(false);
        }

        private void OnDestroy()
        {
            InteractionRegistry.Unregister(this);
        }

        public void Interact(GameObject interactor)
        {
            if (!DiscoveredIds.Add(OverlookId)) return;
            if (_beaconOrb != null) _beaconOrb.SetActive(false);

            var gm = CozyGameManager.Instance;
            if (gm == null) return;

            gm.Van?.AddBattery(20f);
            CozyAudio.Instance?.PlayHarvest();
            CozyVisuals.SpawnPopParticles(transform.position + Vector3.up * 1.4f, new Color(1f, 0.88f, 0.38f), 14, 0.18f);
            gm.ShowToast($"📸 已收錄絕景明信片【{DisplayTitle}】！{PostcardNote}（電量 +20%）", new Color(0.95f, 0.76f, 0.24f));
            gm.Quests.NotifyOverlookDiscovered(DiscoveredIds.Count, gm);
            gm.SaveGame(true);
        }
    }
}
