using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyCamper
{
    public class CamperVanController : MonoBehaviour
    {
        public float maxSpeed = 15.0f;
        public float acceleration = 14.5f;
        public float brakeDeceleration = 28f;
        public float coastDeceleration = 8.5f;
        public float turnSpeed = 98f;

        public float Battery { get; private set; } = 100f;
        public float MaxBattery { get; private set; } = 100f;
        public float CurrentSpeed { get; private set; }
        public float SpeedKmh => Mathf.Abs(CurrentSpeed) * 3.6f;
        public float NormalizedSpeed => Mathf.Clamp01(Mathf.Abs(CurrentSpeed) / Mathf.Max(1f, maxSpeed));
        public TerrainSurfaceType CurrentSurface { get; private set; } = TerrainSurfaceType.Dirt;
        public bool IsBraking { get; private set; }
        public bool HeadlightsOn { get; private set; }
        public Transform RoofDeckOrigin { get; private set; }
        public Transform InteriorFloorOrigin { get; private set; }
        public Transform DoorExitPoint { get; private set; }
        public Light HeadlightSpot { get; private set; }

        private Transform _suspensionPivot;
        private GameObject _exteriorVisualRoot;
        private GameObject _interiorCutawayShell;
        private GameObject _exteriorAwning;
        private GameObject _exteriorRoofSolar;
        private GameObject _cockpitDrivingRig;
        private Light _cabinWorkLight;
        private Transform _cockpitWheel;
        private float _steerVisualAngle;
        private readonly List<Transform> _wheels = new List<Transform>();
        private readonly List<Transform> _frontWheelSteerPivots = new List<Transform>();
        private readonly List<Material> _bodyPaintMats = new List<Material>();
        private float _powerDrainMultiplier = 1f;
        private GameObject _brakeLightL;
        private GameObject _brakeLightR;
        private float _yaw;
        private float _rollAngle;
        private float _pitchAngle;
        private float _suspensionBobY;
        private float _roadPhase;
        private float _dustTimer;
        private bool _autoHeadlightState;
        private bool _manualHeadlightOverride;

        public void Init()
        {
            float y = WorldBuilder.SampleHeight(0f, 0f);
            transform.position = new Vector3(0f, y, 0f);
            _yaw = 15f;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

            BuildVisuals();
        }

        private void BuildVisuals()
        {
            _suspensionPivot = new GameObject("VanSuspensionPivot").transform;
            _suspensionPivot.SetParent(transform, false);

            var root = new GameObject("VanMeshRoot").transform;
            root.SetParent(_suspensionPivot, false);
            _exteriorVisualRoot = root.gameObject;

            var prefab = Resources.Load<GameObject>("Models/CamperVan");
            float roofY = 2.05f;

            if (prefab != null)
            {
                var inst = Instantiate(prefab, root);
                inst.name = "CamperFBX";
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);

                var renderers = inst.GetComponentsInChildren<MeshRenderer>(true);
                Transform frontWheel = null;
                var frontWheelList = new List<Transform>();
                foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("wheel"))
                    {
                        _wheels.Add(t);
                        if (n.Contains("front"))
                        {
                            if (frontWheel == null) frontWheel = t;
                            frontWheelList.Add(t);
                        }
                    }
                }

                Bounds raw = ComputeBounds(renderers);
                if (raw.size.x > raw.size.z * 1.15f)
                {
                    inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    raw = ComputeBounds(renderers);
                }
                if (frontWheel != null && root.InverseTransformPoint(frontWheel.position).z < 0f)
                {
                    inst.transform.localRotation *= Quaternion.Euler(0f, 180f, 0f);
                    raw = ComputeBounds(renderers);
                }

                float scale = 5.2f / Mathf.Max(0.1f, raw.size.z);
                inst.transform.localScale = Vector3.one * scale;
                Bounds scaled = ComputeBounds(renderers);
                inst.transform.position += new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);
                Bounds finalB = ComputeBounds(renderers);
                roofY = Mathf.Clamp(finalB.max.y, 1.85f, 2.55f);

                // Wrap front wheels in steering pivots so front tires visibly turn when steering!
                for (int fw = 0; fw < frontWheelList.Count; fw++)
                {
                    var wt = frontWheelList[fw];
                    if (wt == null || wt.parent == null) continue;
                    var pivot = new GameObject($"SteerPivot_{wt.name}").transform;
                    pivot.SetParent(wt.parent, false);
                    pivot.localPosition = wt.localPosition;
                    pivot.localRotation = Quaternion.identity;
                    pivot.localScale = Vector3.one;
                    wt.SetParent(pivot, true);
                    _frontWheelSteerPivots.Add(pivot);
                }

                // Upgrade materials to warm sunlit URP Lit
                var colorMap = Resources.Load<Texture2D>("Models/Textures/colormap");
                bool isURP = GraphicsSettings.currentRenderPipeline != null;
                Shader sh = isURP ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
                var matCache = new Dictionary<string, Material>();
                foreach (var r in renderers)
                {
                    r.shadowCastingMode = ShadowCastingMode.On;
                    r.receiveShadows = true;
                    bool isWheel = r.name.ToLowerInvariant().Contains("wheel")
                        || (r.transform.parent != null && r.transform.parent.name.ToLowerInvariant().Contains("wheel"));
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        string k = mats[i].name + (isWheel ? "_w" : "_b");
                        if (!matCache.TryGetValue(k, out var m))
                        {
                            m = new Material(sh) { name = k };
                            Texture tex = mats[i].HasProperty("_BaseMap") ? mats[i].GetTexture("_BaseMap") : null;
                            if (tex == null && mats[i].HasProperty("_MainTex")) tex = mats[i].GetTexture("_MainTex");
                            if (tex == null) tex = colorMap;
                            if (m.HasProperty("_BaseMap") && tex != null) m.SetTexture("_BaseMap", tex);
                            if (m.HasProperty("_MainTex") && tex != null) m.SetTexture("_MainTex", tex);
                            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", isWheel ? Color.white : new Color(0.98f, 0.96f, 0.92f));
                            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", isWheel ? 0.05f : 0.2f);
                            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", isWheel ? 0.2f : 0.62f);
                            if (!isWheel) _bodyPaintMats.Add(m);
                            matCache[k] = m;
                        }
                        mats[i] = m;
                    }
                    r.sharedMaterials = mats;
                }
            }
            else
            {
                // Cozy fallback camper van
                var cream = CozyVisuals.GetMat("van_cream", new Color(0.96f, 0.93f, 0.85f), 0.45f);
                var mint = CozyVisuals.GetMat("van_mint", new Color(0.48f, 0.78f, 0.68f), 0.45f);
                var glass = CozyVisuals.GetMat("van_glass", new Color(0.65f, 0.86f, 0.94f), 0.85f);
                CozyVisuals.CreatePart(PrimitiveType.Cube, "Lower", root, new Vector3(0f, 0.72f, 0f), new Vector3(2.3f, 0.85f, 5.1f), mint);
                CozyVisuals.CreatePart(PrimitiveType.Cube, "Upper", root, new Vector3(0f, 1.55f, -0.25f), new Vector3(2.22f, 0.9f, 4.4f), cream);
                CozyVisuals.CreatePart(PrimitiveType.Cube, "Windshield", root, new Vector3(0f, 1.52f, 2.02f), new Vector3(1.9f, 0.62f, 0.2f), glass, new Vector3(-16f, 0f, 0f));
                roofY = 2.02f;
            }

            // Cozy cutaway interior cabin (revealed when pressing B to decorate inside the van!)
            BuildInteriorCabin(roofY);
            // Exterior camping gear (retractable side awning + low-profile roof solar array)
            BuildExteriorCampingGear(roofY);
            // First-person driving cockpit rig (wooden dashboard + animated steering wheel + windshield pillars)
            BuildCockpitDrivingRig();

            var deckGo = new GameObject("RoofDeckOrigin");
            deckGo.transform.SetParent(_suspensionPivot, false);
            deckGo.transform.localPosition = new Vector3(0f, roofY + 0.04f, -0.2f);
            RoofDeckOrigin = deckGo.transform;

            var doorGo = new GameObject("DoorExitPoint");
            doorGo.transform.SetParent(transform, false);
            doorGo.transform.localPosition = new Vector3(2.35f, 0f, 0.4f);
            doorGo.AddComponent<VanDoorInteractable>();
            DoorExitPoint = doorGo.transform;

            // Warm headlights + glowing brake taillights
            var hlGo = new GameObject("VanHeadlight");
            hlGo.transform.SetParent(_suspensionPivot, false);
            hlGo.transform.localPosition = new Vector3(0f, 0.95f, 2.55f);
            hlGo.transform.localEulerAngles = new Vector3(14f, 0f, 0f);
            HeadlightSpot = hlGo.AddComponent<Light>();
            HeadlightSpot.type = LightType.Spot;
            HeadlightSpot.color = new Color(1f, 0.94f, 0.78f);
            HeadlightSpot.range = 30f;
            HeadlightSpot.spotAngle = 64f;
            HeadlightSpot.intensity = 0f;

            var brakeMat = CozyVisuals.GetMat("van_brake_glow", new Color(1f, 0.22f, 0.18f), 0.4f, 0f, new Color(1f, 0.2f, 0.14f), 2.2f);
            _brakeLightL = CozyVisuals.CreatePart(PrimitiveType.Cube, "BrakeL", _suspensionPivot, new Vector3(-0.78f, 0.78f, -2.56f), new Vector3(0.32f, 0.16f, 0.08f), brakeMat);
            _brakeLightR = CozyVisuals.CreatePart(PrimitiveType.Cube, "BrakeR", _suspensionPivot, new Vector3(0.78f, 0.78f, -2.56f), new Vector3(0.32f, 0.16f, 0.08f), brakeMat);
            _brakeLightL.SetActive(false);
            _brakeLightR.SetActive(false);
        }

        private void BuildInteriorCabin(float roofY)
        {
            // Floor anchor where all interior furniture lives (drives along with the van!)
            var floorGo = new GameObject("InteriorFloorOrigin");
            floorGo.transform.SetParent(_suspensionPivot, false);
            floorGo.transform.localPosition = new Vector3(0f, 0.58f, -0.35f);
            InteriorFloorOrigin = floorGo.transform;

            // Cutaway cabin shell (shown when decorating interior so player sees clearly inside!)
            _interiorCutawayShell = new GameObject("InteriorCutawayShell");
            _interiorCutawayShell.transform.SetParent(_suspensionPivot, false);

            var oakFloor = CozyVisuals.GetPbrMat("cabin.oak", new Color(0.98f, 0.92f, 0.84f), 0.34f, 0f, 0.75f);
            var plankDark = CozyVisuals.GetPbrMat("cabin.oak", new Color(0.76f, 0.64f, 0.50f), 0.28f, 0f, 0.75f);
            var creamWall = CozyVisuals.GetMat("int_cream_wall", new Color(0.95f, 0.92f, 0.84f), 0.18f);
            var woodTrim = CozyVisuals.GetPbrMat("cabin.oak", new Color(0.70f, 0.56f, 0.42f), 0.26f, 0f, 0.75f);
            var chassisMat = CozyVisuals.GetMat("int_chassis", new Color(0.24f, 0.28f, 0.32f), 0.35f, 0.4f);
            var cabFrontMat = CozyVisuals.GetMat("int_cab_front", new Color(0.86f, 0.88f, 0.84f), 0.45f);
            var seatMat = CozyVisuals.GetMat("int_seat", new Color(0.46f, 0.34f, 0.24f), 0.2f);
            var glassMat = CozyVisuals.GetGlassMat("int_panoramic_glass", new Color(0.76f, 0.92f, 0.98f, 0.28f), 0.95f);
            var curtainMat = CozyVisuals.GetMat("int_curtain_linen", new Color(0.94f, 0.85f, 0.70f), 0.12f);
            var fairyMat = CozyVisuals.GetMat("int_fairy_bulb", new Color(1f, 0.92f, 0.65f), 0.2f, 0f, new Color(1f, 0.86f, 0.48f), 2.8f);

            // Lower chassis & warm planked oak hardwood cabin floor (2.35m wide x 3.25m long living area)
            CozyVisuals.CreatePart(PrimitiveType.Cube, "ChassisBase", _interiorCutawayShell.transform, new Vector3(0f, 0.38f, 0f), new Vector3(2.38f, 0.28f, 4.9f), chassisMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "HardwoodFloor", _interiorCutawayShell.transform, new Vector3(0f, 0.54f, -0.35f), new Vector3(2.34f, 0.08f, 3.20f), oakFloor);
            for (int p = -3; p <= 3; p++)
            {
                CozyVisuals.CreatePart(PrimitiveType.Cube, $"FloorPlank_{p}", _interiorCutawayShell.transform, new Vector3(p * 0.32f, 0.583f, -0.35f), new Vector3(0.03f, 0.006f, 3.16f), plankDark);
            }

            // Left cabin wall with slatted cedar wainscoting, panoramic sunlit window, sill ledge, linen curtains & wall shelf!
            CozyVisuals.CreatePart(PrimitiveType.Cube, "LeftWallLower", _interiorCutawayShell.transform, new Vector3(-1.19f, 0.88f, -0.35f), new Vector3(0.08f, 0.62f, 3.24f), creamWall);
            for (int w = 0; w < 9; w++)
            {
                float wz = -1.75f + w * 0.35f;
                CozyVisuals.CreatePart(PrimitiveType.Cube, $"WainscotSlat_{w}", _interiorCutawayShell.transform, new Vector3(-1.14f, 0.86f, wz), new Vector3(0.02f, 0.56f, 0.04f), plankDark);
            }
            CozyVisuals.CreatePart(PrimitiveType.Cube, "WindowSillLedge", _interiorCutawayShell.transform, new Vector3(-1.12f, 1.19f, -0.35f), new Vector3(0.14f, 0.045f, 2.20f), woodTrim);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "LeftWallPillarF", _interiorCutawayShell.transform, new Vector3(-1.19f, 1.48f, 0.96f), new Vector3(0.09f, 0.62f, 0.58f), creamWall);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "LeftWallPillarB", _interiorCutawayShell.transform, new Vector3(-1.19f, 1.48f, -1.66f), new Vector3(0.09f, 0.62f, 0.58f), creamWall);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "LeftWindowGlass", _interiorCutawayShell.transform, new Vector3(-1.19f, 1.48f, -0.35f), new Vector3(0.03f, 0.56f, 2.02f), glassMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "LeftCurtainF", _interiorCutawayShell.transform, new Vector3(-1.13f, 1.48f, 0.58f), new Vector3(0.05f, 0.60f, 0.22f), curtainMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "LeftCurtainB", _interiorCutawayShell.transform, new Vector3(-1.13f, 1.48f, -1.28f), new Vector3(0.05f, 0.60f, 0.22f), curtainMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "LeftTrim", _interiorCutawayShell.transform, new Vector3(-1.19f, 1.82f, -0.35f), new Vector3(0.12f, 0.08f, 3.28f), woodTrim);

            // Overhead hanging wooden shelf & realistically scaled CC0 lived-in cabin props!
            CozyVisuals.CreatePart(PrimitiveType.Cube, "FrontShelf", _interiorCutawayShell.transform, new Vector3(0f, 1.24f, 1.13f), new Vector3(1.80f, 0.05f, 0.22f), woodTrim);
            var radioGo = CozyVisuals.InstantiateCC0Model("Models/Furniture/radio", "CabinRadioCC0", _interiorCutawayShell.transform, Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one);
            CozyVisuals.FitModelToBounds(radioGo, new Vector3(-0.55f, 1.265f, 1.13f), 0.26f, 0.16f);

            var sillPlantGo = CozyVisuals.InstantiateCC0Model("Models/Furniture/plantSmall1", "SillPlantCC0", _interiorCutawayShell.transform, Vector3.zero, new Vector3(0f, 45f, 0f), Vector3.one);
            CozyVisuals.FitModelToBounds(sillPlantGo, new Vector3(-1.10f, 1.215f, 0.22f), 0.16f, 0.22f);

            var toasterGo = CozyVisuals.InstantiateCC0Model("Models/Furniture/toaster", "CabinToasterCC0", _interiorCutawayShell.transform, Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one);
            CozyVisuals.FitModelToBounds(toasterGo, new Vector3(0.52f, 1.265f, 1.13f), 0.22f, 0.15f);

            // Cozy woven welcome mat at rear doorway
            var matSage = CozyVisuals.GetMat("int_welcome_mat", new Color(0.52f, 0.68f, 0.54f), 0.14f);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "WelcomeMat", _interiorCutawayShell.transform, new Vector3(0f, 0.588f, -1.72f), new Vector3(0.95f, 0.015f, 0.40f), matSage);

            // Warm string fairy lights glowing along the upper left cabin beam
            for (int f = 0; f < 6; f++)
            {
                float fz = -1.55f + f * 0.48f;
                CozyVisuals.CreatePart(PrimitiveType.Sphere, $"FairyBulb_{f}", _interiorCutawayShell.transform, new Vector3(-1.12f, 1.76f, fz), Vector3.one * 0.065f, fairyMat);
            }

            // Right low cutaway wall (keeps dollhouse view open) + front divider with cab pass-through window
            CozyVisuals.CreatePart(PrimitiveType.Cube, "RightWallLow", _interiorCutawayShell.transform, new Vector3(1.19f, 0.84f, -0.35f), new Vector3(0.08f, 0.52f, 3.24f), creamWall);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "RightTrim", _interiorCutawayShell.transform, new Vector3(1.19f, 1.12f, -0.35f), new Vector3(0.10f, 0.06f, 3.26f), woodTrim);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "FrontDividerLow", _interiorCutawayShell.transform, new Vector3(0f, 0.90f, 1.26f), new Vector3(2.36f, 0.66f, 0.1f), woodTrim);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "FrontPassGlass", _interiorCutawayShell.transform, new Vector3(0f, 1.50f, 1.26f), new Vector3(1.75f, 0.52f, 0.04f), glassMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "FrontDividerTop", _interiorCutawayShell.transform, new Vector3(0f, 1.80f, 1.26f), new Vector3(2.36f, 0.09f, 0.12f), woodTrim);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "RearSill", _interiorCutawayShell.transform, new Vector3(0f, 0.72f, -1.96f), new Vector3(2.36f, 0.28f, 0.08f), woodTrim);

            // Sculpted camper van front cab (paint-synced hood, bumper, grille, sloped windshield, wipers & side mirrors)
            var cabPaintMat = new Material(cabFrontMat) { name = "CutawayCabPaint" };
            _bodyPaintMats.Add(cabPaintMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "DriverHood", _interiorCutawayShell.transform, new Vector3(0f, 0.78f, 1.92f), new Vector3(2.22f, 0.56f, 1.22f), cabPaintMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "FrontBumper", _interiorCutawayShell.transform, new Vector3(0f, 0.50f, 2.55f), new Vector3(2.28f, 0.22f, 0.16f), chassisMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "FrontGrille", _interiorCutawayShell.transform, new Vector3(0f, 0.80f, 2.53f), new Vector3(1.18f, 0.28f, 0.06f), chassisMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "CutWindshield", _interiorCutawayShell.transform, new Vector3(0f, 1.44f, 2.02f), new Vector3(2.04f, 0.72f, 0.04f), glassMat, new Vector3(-22f, 0f, 0f));
            CozyVisuals.CreatePart(PrimitiveType.Cube, "CutPillarL", _interiorCutawayShell.transform, new Vector3(-1.05f, 1.44f, 2.00f), new Vector3(0.08f, 0.76f, 0.08f), cabPaintMat, new Vector3(-22f, 0f, 0f));
            CozyVisuals.CreatePart(PrimitiveType.Cube, "CutPillarR", _interiorCutawayShell.transform, new Vector3(1.05f, 1.44f, 2.00f), new Vector3(0.08f, 0.76f, 0.08f), cabPaintMat, new Vector3(-22f, 0f, 0f));
            CozyVisuals.CreatePart(PrimitiveType.Cube, "CutVisorTop", _interiorCutawayShell.transform, new Vector3(0f, 1.78f, 1.88f), new Vector3(2.18f, 0.08f, 0.14f), cabPaintMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "MirrorL", _interiorCutawayShell.transform, new Vector3(-1.24f, 1.24f, 1.92f), new Vector3(0.18f, 0.24f, 0.08f), chassisMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "MirrorR", _interiorCutawayShell.transform, new Vector3(1.24f, 1.24f, 1.92f), new Vector3(0.18f, 0.24f, 0.08f), chassisMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "Dashboard", _interiorCutawayShell.transform, new Vector3(0f, 1.12f, 1.95f), new Vector3(2.08f, 0.24f, 0.36f), woodTrim);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "SteeringWheel", _interiorCutawayShell.transform, new Vector3(-0.55f, 1.24f, 1.74f), new Vector3(0.32f, 0.03f, 0.32f), chassisMat, new Vector3(68f, 0f, 0f));
            CozyVisuals.CreatePart(PrimitiveType.Cube, "SeatL", _interiorCutawayShell.transform, new Vector3(-0.55f, 0.92f, 1.52f), new Vector3(0.55f, 0.65f, 0.52f), seatMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "SeatR", _interiorCutawayShell.transform, new Vector3(0.55f, 0.92f, 1.52f), new Vector3(0.55f, 0.65f, 0.52f), seatMat);

            // 4 Cutaway rubber wheels + alloy rims so the van stays grounded as a real vehicle while decorating!
            var tireMat = CozyVisuals.GetMat("cutaway_tire", new Color(0.14f, 0.15f, 0.17f), 0.25f);
            var rimMat = CozyVisuals.GetMat("cutaway_rim", new Color(0.82f, 0.84f, 0.86f), 0.72f, 0.65f);
            Vector3[] wheelOffsets =
            {
                new Vector3(-1.12f, 0.34f, 1.52f),
                new Vector3(1.12f, 0.34f, 1.52f),
                new Vector3(-1.12f, 0.34f, -1.35f),
                new Vector3(1.12f, 0.34f, -1.35f)
            };
            for (int w = 0; w < wheelOffsets.Length; w++)
            {
                CozyVisuals.CreatePart(PrimitiveType.Cylinder, $"CutWheel_{w}", _interiorCutawayShell.transform, wheelOffsets[w], new Vector3(0.66f, 0.16f, 0.66f), tireMat, new Vector3(0f, 0f, 90f));
                CozyVisuals.CreatePart(PrimitiveType.Cylinder, $"CutRim_{w}", _interiorCutawayShell.transform, wheelOffsets[w], new Vector3(0.38f, 0.18f, 0.38f), rimMat, new Vector3(0f, 0f, 90f));
            }

            // Warm interior work light while decorating
            var workLightGo = new GameObject("InteriorWorkLight");
            workLightGo.transform.SetParent(_interiorCutawayShell.transform, false);
            workLightGo.transform.localPosition = new Vector3(0f, 2.2f, -0.35f);
            var wl = workLightGo.AddComponent<Light>();
            wl.type = LightType.Point;
            wl.color = new Color(1f, 0.92f, 0.76f);
            wl.range = 8f;
            wl.intensity = 2.4f;
            _cabinWorkLight = wl;

            _interiorCutawayShell.SetActive(false);
            if (InteriorFloorOrigin != null) InteriorFloorOrigin.gameObject.SetActive(false);
        }

        private void BuildExteriorCampingGear(float roofY)
        {
            if (_exteriorVisualRoot == null) return;
            var railMat = CozyVisuals.GetMat("ext_rail_alu", new Color(0.76f, 0.78f, 0.80f), 0.7f, 0.65f);
            var solarMat = CozyVisuals.GetMat("ext_solar_panel", new Color(0.12f, 0.22f, 0.38f), 0.88f, 0.35f);
            var awningCream = CozyVisuals.GetMat("ext_awning_cream", new Color(0.96f, 0.93f, 0.84f), 0.16f);
            var awningSage = CozyVisuals.GetMat("ext_awning_sage", new Color(0.32f, 0.58f, 0.42f), 0.16f);

            // 1. Retractable striped side camping awning on the right (campsite) side
            _exteriorAwning = new GameObject("ExteriorSideAwning");
            _exteriorAwning.transform.SetParent(_exteriorVisualRoot.transform, false);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "AwningBar", _exteriorAwning.transform, new Vector3(1.12f, roofY - 0.10f, -0.25f), new Vector3(0.10f, 0.10f, 2.85f), railMat);
            for (int s = 0; s < 5; s++)
            {
                float sz = -1.40f + s * 0.56f;
                CozyVisuals.CreatePart(PrimitiveType.Cube, $"Stripe_{s}", _exteriorAwning.transform, new Vector3(2.05f, roofY - 0.22f, sz), new Vector3(1.85f, 0.04f, 0.55f), (s % 2 == 0) ? awningSage : awningCream, new Vector3(0f, 0f, -8f));
            }
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "PoleFront", _exteriorAwning.transform, new Vector3(2.90f, (roofY - 0.35f) * 0.5f, 1.05f), new Vector3(0.05f, (roofY - 0.35f) * 0.5f, 0.05f), railMat);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "PoleRear", _exteriorAwning.transform, new Vector3(2.90f, (roofY - 0.35f) * 0.5f, -1.55f), new Vector3(0.05f, (roofY - 0.35f) * 0.5f, 0.05f), railMat);
            _exteriorAwning.SetActive(false);

            // 2. Low-profile sleek rooftop solar panel array + slim aluminum rails
            _exteriorRoofSolar = new GameObject("ExteriorRoofSolar");
            _exteriorRoofSolar.transform.SetParent(_exteriorVisualRoot.transform, false);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "RailL", _exteriorRoofSolar.transform, new Vector3(-0.78f, roofY + 0.05f, -0.25f), new Vector3(0.06f, 0.07f, 2.75f), railMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "RailR", _exteriorRoofSolar.transform, new Vector3(0.78f, roofY + 0.05f, -0.25f), new Vector3(0.06f, 0.07f, 2.75f), railMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "SolarPanelA", _exteriorRoofSolar.transform, new Vector3(0f, roofY + 0.08f, 0.38f), new Vector3(1.42f, 0.04f, 1.05f), solarMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "SolarPanelB", _exteriorRoofSolar.transform, new Vector3(0f, roofY + 0.08f, -0.88f), new Vector3(1.42f, 0.04f, 1.05f), solarMat);
            _exteriorRoofSolar.SetActive(false);
        }

        private void BuildCockpitDrivingRig()
        {
            _cockpitDrivingRig = new GameObject("CockpitDrivingRig");
            _cockpitDrivingRig.transform.SetParent(_suspensionPivot, false);

            var woodDash = CozyVisuals.GetPbrMat("cabin.oak", new Color(0.72f, 0.58f, 0.44f), 0.28f, 0f, 0.75f);
            var darkTrim = CozyVisuals.GetMat("int_chassis", new Color(0.24f, 0.28f, 0.32f), 0.35f, 0.4f);
            var gaugeGlow = CozyVisuals.GetMat("cockpit_gauge", new Color(0.35f, 0.90f, 0.65f), 0.3f, 0f, new Color(0.25f, 0.85f, 0.55f), 1.6f);
            var hoodMat = CozyVisuals.GetMat("int_cab_front", new Color(0.86f, 0.88f, 0.84f), 0.45f);

            // Warm wooden dashboard, instrument glow, hood nose & slim A-pillars for immersive Outbound driving feel
            CozyVisuals.CreatePart(PrimitiveType.Cube, "CockpitHood", _cockpitDrivingRig.transform, new Vector3(0f, 0.86f, 2.25f), new Vector3(1.95f, 0.24f, 1.05f), hoodMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "CockpitDash", _cockpitDrivingRig.transform, new Vector3(0f, 1.10f, 1.72f), new Vector3(2.12f, 0.26f, 0.42f), woodDash);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "SpeedGauge", _cockpitDrivingRig.transform, new Vector3(-0.42f, 1.25f, 1.68f), new Vector3(0.38f, 0.09f, 0.06f), gaugeGlow);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "PillarL", _cockpitDrivingRig.transform, new Vector3(-1.04f, 1.62f, 1.72f), new Vector3(0.08f, 0.95f, 0.08f), darkTrim, new Vector3(-16f, 0f, 0f));
            CozyVisuals.CreatePart(PrimitiveType.Cube, "PillarR", _cockpitDrivingRig.transform, new Vector3(1.04f, 1.62f, 1.72f), new Vector3(0.08f, 0.95f, 0.08f), darkTrim, new Vector3(-16f, 0f, 0f));
            CozyVisuals.CreatePart(PrimitiveType.Cube, "RoofVisor", _cockpitDrivingRig.transform, new Vector3(0f, 2.04f, 1.56f), new Vector3(2.14f, 0.09f, 0.26f), woodDash);

            // Animated steering wheel pivot
            var wheelPivot = new GameObject("SteeringWheelPivot").transform;
            wheelPivot.SetParent(_cockpitDrivingRig.transform, false);
            wheelPivot.localPosition = new Vector3(-0.42f, 1.24f, 1.44f);
            wheelPivot.localEulerAngles = new Vector3(-22f, 0f, 0f);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "Rim", wheelPivot, Vector3.zero, new Vector3(0.36f, 0.028f, 0.36f), darkTrim, new Vector3(90f, 0f, 0f));
            CozyVisuals.CreatePart(PrimitiveType.Cube, "Spoke", wheelPivot, Vector3.zero, new Vector3(0.32f, 0.045f, 0.04f), woodDash);
            _cockpitWheel = wheelPivot;

            _cockpitDrivingRig.SetActive(false);
        }

        public void SetInteriorCutaway(bool open)
        {
            if (open && _cockpitDrivingRig != null) _cockpitDrivingRig.SetActive(false);
            if (_exteriorVisualRoot != null) _exteriorVisualRoot.SetActive(!open);
            if (_interiorCutawayShell != null) _interiorCutawayShell.SetActive(open);
            if (InteriorFloorOrigin != null) InteriorFloorOrigin.gameObject.SetActive(open);
        }

        public void SetCockpitDrivingMode(bool cockpit)
        {
            if (_interiorCutawayShell != null && _interiorCutawayShell.activeSelf) return;
            if (_exteriorVisualRoot != null) _exteriorVisualRoot.SetActive(!cockpit);
            if (_cockpitDrivingRig != null) _cockpitDrivingRig.SetActive(cockpit);
        }

        public void ApplyExteriorGear(bool showAwning, bool showRoofSolar)
        {
            if (_exteriorAwning != null) _exteriorAwning.SetActive(showAwning);
            if (_exteriorRoofSolar != null) _exteriorRoofSolar.SetActive(showRoofSolar);
        }

        public Vector3 GetSafeExitPosition()
        {
            Vector3 rightPos = DoorExitPoint != null ? DoorExitPoint.position : transform.position + transform.right * 2.4f;
            Vector2 pond = new Vector2(42f, 32f);
            if (Vector2.Distance(new Vector2(rightPos.x, rightPos.z), pond) < 13.8f)
            {
                // Fallback to left side of van if right side is in the pond
                rightPos = transform.position - transform.right * 2.4f;
            }
            rightPos.y = WorldBuilder.SampleHeight(rightPos.x, rightPos.z);
            return rightPos;
        }

        public void SetAutoHeadlights(bool on)
        {
            _autoHeadlightState = on;
            if (!_manualHeadlightOverride) ApplyHeadlightState(on);
            if (_cabinWorkLight != null)
            {
                _cabinWorkLight.color = on ? new Color(1f, 0.82f, 0.52f) : new Color(1f, 0.94f, 0.80f);
                _cabinWorkLight.intensity = on ? 3.2f : 2.2f;
            }
        }

        public void ToggleHeadlights()
        {
            _manualHeadlightOverride = true;
            ApplyHeadlightState(!HeadlightsOn);
            CozyGameManager.Instance?.ShowToast(HeadlightsOn ? "💡 已開啟車頭燈 (L)" : "💡 已關閉車頭燈 (L)", new Color(0.95f, 0.82f, 0.35f));
        }

        private void ApplyHeadlightState(bool on)
        {
            HeadlightsOn = on;
            if (HeadlightSpot != null) HeadlightSpot.intensity = on ? 6.2f : 0f;
        }

        private static Bounds ComputeBounds(MeshRenderer[] renderers)
        {
            if (renderers == null || renderers.Length == 0)
                return new Bounds(new Vector3(0f, 1f, 0f), new Vector3(2.2f, 2f, 5f));
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        public float Yaw => _yaw;

        public void SetSavedState(Vector3 pos, float yaw, float battery)
        {
            _yaw = yaw;
            Battery = Mathf.Clamp(battery, 0f, MaxBattery);
            float y = WorldBuilder.SampleHeight(pos.x, pos.z);
            transform.position = new Vector3(pos.x, y, pos.z);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        public void ApplyCustomization(Color paintTint, float newMaxBattery, float newMaxSpeed, float drainMult)
        {
            MaxBattery = Mathf.Max(100f, newMaxBattery);
            Battery = Mathf.Min(Battery, MaxBattery);
            maxSpeed = newMaxSpeed;
            _powerDrainMultiplier = drainMult;

            for (int i = 0; i < _bodyPaintMats.Count; i++)
            {
                var m = _bodyPaintMats[i];
                if (m == null) continue;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", paintTint);
                if (m.HasProperty("_Color")) m.SetColor("_Color", paintTint);
            }
        }

        public void AddBattery(float amount)
        {
            Battery = Mathf.Clamp(Battery + amount, 0f, MaxBattery);
        }

        public void TickSolarAndPower(float dt, float solarPerSec, float windPerSec, bool isNight)
        {
            float sunFactor = isNight ? 0.25f : 1.0f;
            float baseTrickle = isNight ? 0.2f : 0.7f;
            float charge = (baseTrickle + solarPerSec * sunFactor + windPerSec) * dt;
            Battery = Mathf.Clamp(Battery + charge, 0f, MaxBattery);
        }

        public void TickDriving(float dt, bool allowInput)
        {
            float throttle = 0f;
            float steer = 0f;
            bool handbrake = false;

            if (allowInput)
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) throttle += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) throttle -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) steer += 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) steer -= 1f;
                handbrake = Input.GetKey(KeyCode.Space);
                if (Input.GetKeyDown(KeyCode.L)) ToggleHeadlights();
            }

            // Smoothly rotate cockpit steering wheel & exterior front wheels when steering
            _steerVisualAngle = Mathf.Lerp(_steerVisualAngle, -steer * 55f, 1f - Mathf.Exp(-10f * dt));
            if (_cockpitWheel != null)
            {
                _cockpitWheel.localEulerAngles = new Vector3(-22f, 0f, _steerVisualAngle);
            }
            float frontWheelYaw = -_steerVisualAngle * 0.48f; // +-26 deg realistic front tire turn
            for (int i = 0; i < _frontWheelSteerPivots.Count; i++)
            {
                if (_frontWheelSteerPivots[i] != null)
                    _frontWheelSteerPivots[i].localRotation = Quaternion.Euler(0f, frontWheelYaw, 0f);
            }

            // Sample current surface under van for realistic SnowRunner-style traction, drain & suspension feel
            CurrentSurface = WorldBuilder.SampleSurfaceType(transform.position.x, transform.position.z);
            float surfaceSpeedMult = CurrentSurface switch
            {
                TerrainSurfaceType.Asphalt => 1.12f,
                TerrainSurfaceType.Dirt => 0.95f,
                TerrainSurfaceType.Grass => 0.88f,
                TerrainSurfaceType.Rock => 0.78f,
                TerrainSurfaceType.Water => 0.62f,
                _ => 1.0f
            };
            float surfaceDrainMult = CurrentSurface switch
            {
                TerrainSurfaceType.Asphalt => 0.85f,
                TerrainSurfaceType.Dirt => 1.00f,
                TerrainSurfaceType.Grass => 1.08f,
                TerrainSurfaceType.Rock => 1.22f,
                TerrainSurfaceType.Water => 1.30f,
                _ => 1.0f
            };

            // Upgraded off-road chassis reduces off-road slowdown
            if (CurrentSurface != TerrainSurfaceType.Asphalt && maxSpeed > 16f)
            {
                surfaceSpeedMult = Mathf.Lerp(surfaceSpeedMult, 1.0f, 0.35f);
            }

            float effectiveMaxSpeed = maxSpeed * surfaceSpeedMult;
            bool hasPower = Battery > 0.5f;
            IsBraking = handbrake || (throttle < -0.01f && CurrentSpeed > 1.0f);

            if (handbrake)
            {
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, brakeDeceleration * dt);
            }
            else if (Mathf.Abs(throttle) > 0.01f && hasPower)
            {
                float target = throttle > 0f ? effectiveMaxSpeed : -effectiveMaxSpeed * 0.48f;
                float rate = IsBraking ? brakeDeceleration : acceleration * Mathf.Lerp(0.75f, 1.05f, surfaceSpeedMult);
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, target, rate * dt);
                Battery = Mathf.Max(0f, Battery - Mathf.Abs(CurrentSpeed) * 0.13f * _powerDrainMultiplier * surfaceDrainMult * dt);
            }
            else
            {
                float drag = CurrentSurface == TerrainSurfaceType.Water ? coastDeceleration * 1.9f : coastDeceleration;
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, drag * dt);
            }

            if (Mathf.Abs(CurrentSpeed) > 0.2f)
            {
                float dir = CurrentSpeed >= 0f ? 1f : -1f;
                float speedFactor = Mathf.Clamp01(Mathf.Abs(CurrentSpeed) / 4.2f + 0.4f);
                _yaw += steer * turnSpeed * speedFactor * dir * dt;
            }

            Vector3 planarFwd = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            Vector3 planarRight = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
            Vector3 nextPos = transform.position + planarFwd * (CurrentSpeed * dt);

            // Keep out of deep lake center (allow shallow rim wading 12.6m..14.8m!) & within world boundary
            Vector2 p2 = new Vector2(nextPos.x, nextPos.z);
            if (p2.magnitude > WorldBuilder.WorldRadius)
            {
                p2 = p2.normalized * WorldBuilder.WorldRadius;
                CurrentSpeed *= 0.5f;
            }
            Vector2 pondCenter = new Vector2(42f, 32f);
            float pondDist = Vector2.Distance(p2, pondCenter);
            if (pondDist < 12.6f)
            {
                p2 = pondCenter + (p2 - pondCenter).normalized * 12.6f;
                CurrentSpeed *= 0.4f;
            }

            // 4-wheel ground raycast / height sampling for authentic pitch & roll on terrain
            Vector3 pFL = new Vector3(p2.x, 0f, p2.y) + planarFwd * 1.55f - planarRight * 0.95f;
            Vector3 pFR = new Vector3(p2.x, 0f, p2.y) + planarFwd * 1.55f + planarRight * 0.95f;
            Vector3 pRL = new Vector3(p2.x, 0f, p2.y) - planarFwd * 1.55f - planarRight * 0.95f;
            Vector3 pRR = new Vector3(p2.x, 0f, p2.y) - planarFwd * 1.55f + planarRight * 0.95f;

            float yFL = SampleWheelGroundY(pFL.x, pFL.z);
            float yFR = SampleWheelGroundY(pFR.x, pFR.z);
            float yRL = SampleWheelGroundY(pRL.x, pRL.z);
            float yRR = SampleWheelGroundY(pRR.x, pRR.z);

            float groundY = (yFL + yFR + yRL + yRR) * 0.25f;
            transform.position = new Vector3(p2.x, groundY, p2.y);

            Vector3 vFL = new Vector3(pFL.x, yFL, pFL.z);
            Vector3 vFR = new Vector3(pFR.x, yFR, pFR.z);
            Vector3 vRL = new Vector3(pRL.x, yRL, pRL.z);
            Vector3 vRR = new Vector3(pRR.x, yRR, pRR.z);
            Vector3 wheelFwd = ((vFL + vFR) * 0.5f - (vRL + vRR) * 0.5f).normalized;
            Vector3 wheelRight = ((vFR + vRR) * 0.5f - (vFL + vRL) * 0.5f).normalized;
            Vector3 groundNormal = Vector3.Cross(wheelFwd, wheelRight).normalized;
            if (groundNormal.y < 0.2f) groundNormal = WorldBuilder.SampleNormal(p2.x, p2.y);

            Quaternion targetRot = Quaternion.LookRotation(wheelFwd, groundNormal);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-9.5f * dt));

            // Realistic suspension body sway + surface-dependent micro-vibration
            if (_suspensionPivot != null)
            {
                _roadPhase += Mathf.Abs(CurrentSpeed) * dt * 2.6f;
                float bumpAmp = CurrentSurface switch
                {
                    TerrainSurfaceType.Asphalt => 0.008f,
                    TerrainSurfaceType.Dirt => 0.032f,
                    TerrainSurfaceType.Grass => 0.036f,
                    TerrainSurfaceType.Rock => 0.056f,
                    TerrainSurfaceType.Water => 0.024f,
                    _ => 0.02f
                };
                float targetBob = Mathf.Sin(_roadPhase) * bumpAmp * NormalizedSpeed;
                _suspensionBobY = Mathf.Lerp(_suspensionBobY, targetBob, 1f - Mathf.Exp(-14f * dt));
                _suspensionPivot.localPosition = new Vector3(0f, _suspensionBobY, 0f);

                float targetRoll = -steer * NormalizedSpeed * 4.5f + Mathf.Cos(_roadPhase * 0.7f) * bumpAmp * 26f * NormalizedSpeed;
                float targetPitch = IsBraking ? 2.8f : (-throttle * 1.5f);
                _rollAngle = Mathf.Lerp(_rollAngle, targetRoll, 1f - Mathf.Exp(-8.5f * dt));
                _pitchAngle = Mathf.Lerp(_pitchAngle, targetPitch, 1f - Mathf.Exp(-7.5f * dt));
                _suspensionPivot.localEulerAngles = new Vector3(_pitchAngle, 0f, _rollAngle);
            }

            if (_brakeLightL != null) _brakeLightL.SetActive(IsBraking);
            if (_brakeLightR != null) _brakeLightR.SetActive(IsBraking);

            // Surface-aware wheel particles: water splashes in lake rim, sandy dust on dirt/grass, clean on asphalt
            if (Mathf.Abs(CurrentSpeed) > 3.2f && CurrentSurface != TerrainSurfaceType.Asphalt)
            {
                _dustTimer -= dt;
                if (_dustTimer <= 0f)
                {
                    bool isWater = CurrentSurface == TerrainSurfaceType.Water;
                    _dustTimer = isWater ? 0.11f : 0.20f;
                    Color pCol = isWater
                        ? new Color(0.84f, 0.95f, 1.0f)
                        : (CurrentSurface == TerrainSurfaceType.Grass ? new Color(0.56f, 0.64f, 0.42f) : new Color(0.76f, 0.68f, 0.54f));
                    int pCount = isWater ? 4 : 2;
                    CozyVisuals.SpawnPopParticles(transform.position - transform.forward * 2.0f + Vector3.up * 0.18f, pCol, pCount, isWater ? 0.16f : 0.12f);
                }
            }

            // Roll wheels
            float wheelDeg = CurrentSpeed * 85f * dt;
            for (int i = 0; i < _wheels.Count; i++)
            {
                if (_wheels[i] != null) _wheels[i].Rotate(wheelDeg, 0f, 0f, Space.Self);
            }
        }

        private static float SampleWheelGroundY(float x, float z)
        {
            if (Physics.Raycast(new Vector3(x, 80f, z), Vector3.down, out RaycastHit hit, 160f))
            {
                return hit.point.y;
            }
            return WorldBuilder.SampleHeight(x, z);
        }
    }
}
