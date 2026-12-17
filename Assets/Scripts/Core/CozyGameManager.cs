using UnityEngine;

namespace CozyCamper
{
    public enum PlayMode
    {
        Driving,
        OnFoot,
        RoofBuilding
    }

    public enum TimeOfDayPreset
    {
        MorningSun = 0,
        GoldenSunset = 1,
        StarryCamp = 2
    }

    public class CozyGameManager : MonoBehaviour
    {
        public static CozyGameManager Instance { get; private set; }

        public PlayMode Mode { get; private set; } = PlayMode.Driving;
        public TimeOfDayPreset TimePreset { get; private set; } = TimeOfDayPreset.MorningSun;

        public InventorySystem Inventory { get; private set; } = new InventorySystem();
        public VanCustomizationSystem Customization { get; private set; } = new VanCustomizationSystem();
        public CraftingSystem Crafting { get; private set; } = new CraftingSystem();
        public QuestSystem Quests { get; private set; } = new QuestSystem();
        public int Wood => Inventory.GetCount(ItemId.Wood);
        public int Stone => Inventory.GetCount(ItemId.Stone);
        public int Berries => Inventory.GetCount(ItemId.Berry);
        public float CozyBuffTimer { get; private set; }
        public float HarvestBuffTimer { get; private set; }

        public WorldBuilder World { get; private set; }
        public CamperVanController Van { get; private set; }
        public OnFootController Explorer { get; private set; }
        public RoofBuildSystem RoofBuilder { get; private set; }
        public CozyHUD HUD { get; private set; }
        public ThirdPersonCamera CameraController { get; private set; }
        public DayNightWeatherController Environment { get; private set; }

        private Camera _cam;
        private Light _sunLight;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            Bootstrap();
        }

        private void Bootstrap()
        {
            if (CozyAudio.Instance == null) new GameObject("CozyAudio").AddComponent<CozyAudio>();

            _cam = Camera.main;
            if (_cam == null)
            {
                var cGo = new GameObject("Main Camera");
                cGo.tag = "MainCamera";
                _cam = cGo.AddComponent<Camera>();
                cGo.AddComponent<AudioListener>();
            }
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.fieldOfView = 50f;
            _cam.farClipPlane = 680f;
            CameraController = _cam.GetComponent<ThirdPersonCamera>();
            if (CameraController == null) CameraController = _cam.gameObject.AddComponent<ThirdPersonCamera>();

            _sunLight = FindAnyObjectByType<Light>();
            if (_sunLight == null)
            {
                var lGo = new GameObject("SunLight");
                _sunLight = lGo.AddComponent<Light>();
                _sunLight.type = LightType.Directional;
            }
            _sunLight.shadows = LightShadows.Soft;
            _sunLight.shadowStrength = 0.55f;

            World = new GameObject("WorldBuilder").AddComponent<WorldBuilder>();
            World.BuildWorld();

            Van = new GameObject("ElectricCamperVan").AddComponent<CamperVanController>();
            Van.Init();

            Explorer = new GameObject("Explorer").AddComponent<OnFootController>();
            Explorer.Init();

            RoofBuilder = new GameObject("RoofBuildSystem").AddComponent<RoofBuildSystem>();
            RoofBuilder.Init(Van.InteriorFloorOrigin);

            Environment = new GameObject("DayNightWeatherController").AddComponent<DayNightWeatherController>();
            Environment.Init(_cam, _sunLight, World, Van);

            HUD = new GameObject("CozyHUD").AddComponent<CozyHUD>();
            HUD.BuildUI();

            if (!TryLoadGame())
            {
                Inventory.ResetToStarter();
                RoofBuilder.PlaceStarterCabinLayout();
                ApplyTimeOfDay(TimeOfDayPreset.MorningSun);
                ShowToast("歡迎來到《陽光旅居》！WASD 開車，E 下車採集，I 背包，B 露營車內裝潢！", new Color(0.24f, 0.65f, 0.35f));
            }
        }

        private void OnApplicationQuit()
        {
            SaveGame(true);
        }

        public void SaveGame(bool silent = false)
        {
            if (SaveManager.Save(this) && !silent)
            {
                ShowToast("💾 已安全儲存你的露營車、背包與車內裝潢進度！", new Color(0.22f, 0.68f, 0.45f));
            }
        }

        public bool TryLoadGame()
        {
            if (!SaveManager.TryLoad(out CozySaveData data)) return false;

            if (data.inventoryStacks != null && data.inventoryStacks.Count > 0)
            {
                Inventory.ImportStacks(data.inventoryStacks);
            }
            else
            {
                Inventory.Clear();
                Inventory.Add(ItemId.Wood, data.wood);
                Inventory.Add(ItemId.Stone, data.stone);
                Inventory.Add(ItemId.Berry, data.berries);
            }

            Van.SetSavedState(new Vector3(data.vanX, 0f, data.vanZ), data.vanYaw, data.battery);
            Customization.LoadState(data.paintIndex, data.batteryLevel, data.chassisLevel, Van, data.hasAwning, data.hasRoofSolar);
            RoofBuilder.ClearAllPlaced();
            if (data.modules != null)
            {
                foreach (var m in data.modules)
                {
                    RoofBuilder.PlaceModuleInternal(m.gx, m.gz, (RoofModuleType)m.type, m.rotSteps);
                }
            }

            TimePreset = (TimeOfDayPreset)Mathf.Clamp(data.timePreset, 0, 2);
            RegionSystem.ImportUnlockedIds(data.unlockedRegions);
            Quests.ImportProgress(data.quests);
            for (int i = 0; i < RegionGateInteractable.ActiveGates.Count; i++)
            {
                if (RegionGateInteractable.ActiveGates[i] != null)
                    RegionGateInteractable.ActiveGates[i].SyncWithUnlockState();
            }

            ApplyTimeOfDay(TimePreset);
            Environment?.SetWeather((WeatherType)Mathf.Clamp(data.weatherType, 0, 2), false);
            ShowToast($"💾 已自動載入上次的旅居存檔（車內已擺放 {RoofBuilder.PlacedCount} 件家具）！", new Color(0.22f, 0.68f, 0.45f));
            return true;
        }

        public void ResetSaveData()
        {
            SaveManager.DeleteSave();
            Inventory.ResetToStarter();
            Quests.Reset();
            Customization.Reset();
            Customization.ApplyToVan(Van);
            RegionSystem.Reset();
            ScenicOverlookInteractable.ResetStatics();
            for (int i = 0; i < RegionGateInteractable.ActiveGates.Count; i++)
            {
                if (RegionGateInteractable.ActiveGates[i] != null)
                    RegionGateInteractable.ActiveGates[i].SyncWithUnlockState();
            }
            CozyBuffTimer = 0f;
            HarvestBuffTimer = 0f;
            RoofBuilder.ClearAllPlaced();
            RoofBuilder.PlaceStarterCabinLayout();
            Van.SetSavedState(Vector3.zero, 15f, 100f);
            TimePreset = TimeOfDayPreset.MorningSun;
            ApplyTimeOfDay(TimePreset);
            Environment?.SetWeather(WeatherType.Sunny, false);
            ShowToast("🔄 已重置為全新旅居存檔！", new Color(0.85f, 0.55f, 0.22f));
        }

        public void TryRestAtCamp()
        {
            if (!RoofBuilder.HasRestArea)
            {
                ShowToast("請先按 [B] 在車內擺放【1 溫暖木床鋪】或【3 折疊木餐桌椅】才能休息喔！", new Color(0.92f, 0.55f, 0.22f));
                return;
            }
            TimePreset = TimeOfDayPreset.MorningSun;
            ApplyTimeOfDay(TimePreset);
            float charge = (RoofBuilder.SolarPowerPerSecond + RoofBuilder.WindPowerPerSecond > 0f) ? 45f : 20f;
            Van.AddBattery(charge);
            CozyAudio.Instance?.PlayHarvest();
            ShowToast($"☀ 好好休息到清晨了！房車電量回復 +{charge:0}%", new Color(0.35f, 0.78f, 0.45f));
            Quests.NotifyCampRested(this);
            SaveGame(true);
        }

        public void ApplySpeedBuff(float duration) => CozyBuffTimer = Mathf.Max(CozyBuffTimer, duration);
        public void ApplyHarvestBuff(float duration) => HarvestBuffTimer = Mathf.Max(HarvestBuffTimer, duration);

        public void TryCookCozySoup()
        {
            Crafting.TryCraft(0, this);
        }

        public void AddResource(ResourceType type, int amount)
        {
            Inventory.Add(GatherableNode.ToItemId(type), amount);
        }

        public bool TrySpendResources(int wood, int stone, int berry)
        {
            if (!Inventory.Has(ItemId.Wood, wood) || !Inventory.Has(ItemId.Stone, stone) || !Inventory.Has(ItemId.Berry, berry))
                return false;
            Inventory.TryConsume(ItemId.Wood, wood);
            Inventory.TryConsume(ItemId.Stone, stone);
            Inventory.TryConsume(ItemId.Berry, berry);
            return true;
        }

        public void ShowToast(string msg, Color color)
        {
            HUD?.ShowToast(msg, color);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (CozyBuffTimer > 0f) CozyBuffTimer = Mathf.Max(0f, CozyBuffTimer - dt);
            if (HarvestBuffTimer > 0f) HarvestBuffTimer = Mathf.Max(0f, HarvestBuffTimer - dt);

            if (Input.GetKeyDown(KeyCode.F5)) SaveGame(false);
            if (Input.GetKeyDown(KeyCode.F9)) ResetSaveData();
            if (Input.GetKeyDown(KeyCode.G)) TryCookCozySoup();
            if (Input.GetKeyDown(KeyCode.H)) TryRestAtCamp();

            // Toggle Day / Sunset / Starry Camp lighting with T
            if (Input.GetKeyDown(KeyCode.T))
            {
                TimePreset = (TimeOfDayPreset)(((int)Environment.CurrentPreset + 1) % 3);
                ApplyTimeOfDay(TimePreset);
                string label = TimePreset == TimeOfDayPreset.MorningSun ? "☀ 清晨陽光" : (TimePreset == TimeOfDayPreset.GoldenSunset ? "🌅 黃金日落" : "✨ 星空露營");
                ShowToast($"天色切換：{label}", new Color(0.95f, 0.68f, 0.24f));
            }
            if (Input.GetKeyDown(KeyCode.Y))
            {
                Environment?.CycleWeather();
            }

            // Mode switching: E (Exit/Enter Van), B (Roof Build Mode)
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (Mode == PlayMode.Driving)
                {
                    ExitVanToOnFoot();
                }
                else if (Mode == PlayMode.OnFoot && Explorer.IsNearVan)
                {
                    EnterVanFromOnFoot();
                }
                else if (Mode == PlayMode.RoofBuilding)
                {
                    ExitBuildMode();
                }
            }
            else if (Input.GetKeyDown(KeyCode.B))
            {
                if (Mode == PlayMode.RoofBuilding)
                {
                    ExitBuildMode();
                }
                else
                {
                    Mode = PlayMode.RoofBuilding;
                    Van.SetInteriorCutaway(true);
                    RoofBuilder.SetBuildOverlayVisible(true);
                    GameEvents.RaisePlayModeChanged(Mode);
                    CozyAudio.Instance?.PlayModeSwitch();
                    ShowToast("🛋️ 進入露營車內裝模式！WASD 移格・1~8 選家具・R 旋轉・空白鍵/左鍵擺放・右鍵收回", new Color(0.88f, 0.58f, 0.18f));
                }
            }

            Vector3 focusPos = Mode == PlayMode.OnFoot ? Explorer.transform.position : Van.transform.position;
            Environment?.TickEnvironment(dt, focusPos);
            if (Environment != null) TimePreset = Environment.CurrentPreset;

            bool isDarkOrRain = Environment != null ? Environment.IsDarkOrRainy : (TimePreset != TimeOfDayPreset.MorningSun);
            float solarMult = Environment != null ? Environment.SolarWeatherMult : 1f;
            float windMult = RegionSystem.GetWindMultiplierAt(Van.transform.position) * (Environment != null ? Environment.WindWeatherMult : 1f);
            Van.TickSolarAndPower(dt, (RoofBuilder.SolarPowerPerSecond + Customization.ExteriorSolarBonus) * solarMult, RoofBuilder.WindPowerPerSecond * windMult, TimePreset == TimeOfDayPreset.StarryCamp);
            RoofBuilder.TickRoofProduction(dt, isDarkOrRain);

            if (Mode == PlayMode.Driving)
            {
                Van.TickDriving(dt, true);
            }
            else if (Mode == PlayMode.OnFoot)
            {
                Van.TickDriving(dt, false);
                Explorer.TickWalking(dt, _cam != null ? _cam.transform : null, Van);
            }
            else
            {
                Van.TickDriving(dt, false);
                RoofBuilder.TickBuildMode(dt);
            }
        }

        public void ExitVanToOnFoot()
        {
            if (Mode != PlayMode.Driving) return;
            if (Mathf.Abs(Van.CurrentSpeed) > 4.5f)
            {
                ShowToast("請先減速停車再下車！（按 Space 手煞車）", new Color(0.92f, 0.55f, 0.22f));
                return;
            }
            Mode = PlayMode.OnFoot;
            Explorer.PlaceAt(Van.GetSafeExitPosition(), Van.transform.rotation);
            CameraController?.SyncYawFromTransform(Van.transform);
            GameEvents.RaisePlayModeChanged(Mode);
            CozyAudio.Instance?.PlayModeSwitch();
            ShowToast("已下車！WASD 移動・Shift 輕跑・Space 跳躍・F 互動採集", new Color(0.28f, 0.7f, 0.38f));
        }

        public void EnterVanFromOnFoot()
        {
            if (Mode != PlayMode.OnFoot) return;
            Mode = PlayMode.Driving;
            Explorer.Hide();
            GameEvents.RaisePlayModeChanged(Mode);
            CozyAudio.Instance?.PlayModeSwitch();
            ShowToast("上車出發！WASD 駕駛・Space 手煞車・L 車燈", new Color(0.22f, 0.65f, 0.85f));
        }

        private void ExitBuildMode()
        {
            Van.SetInteriorCutaway(false);
            RoofBuilder.SetBuildOverlayVisible(false);
            Mode = Explorer.gameObject.activeSelf ? PlayMode.OnFoot : PlayMode.Driving;
            GameEvents.RaisePlayModeChanged(Mode);
            CozyAudio.Instance?.PlayModeSwitch();
        }

        private void LateUpdate()
        {
            CameraController?.TickCamera(Time.deltaTime, Mode, Van, Explorer);
        }

        private void ApplyTimeOfDay(TimeOfDayPreset preset)
        {
            TimePreset = preset;
            Environment?.SetTimePreset(preset);
        }
    }
}
