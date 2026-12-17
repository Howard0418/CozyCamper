using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CozyCamper
{
    public class CozyHUD : MonoBehaviour
    {
        private Canvas _canvas;
        private Font _font;

        private Text _modeText;
        private Image _batteryFill;
        private Text _batteryText;
        private Text _resourceText;
        private Text _promptText;
        private GameObject _promptBox;
        private Text _toastText;
        private float _toastTimer;

        private GameObject _buildBarRoot;
        private Text _buildHelpText;
        private readonly List<Image> _slotBorders = new List<Image>();

        private GameObject _inventoryPanel;
        private Text _inventoryHeaderText;
        private readonly List<Text> _invSlotTexts = new List<Text>();

        private GameObject _customPanel;
        private Text _batUpgradeBtnText;
        private Text _chasUpgradeBtnText;
        private Text _awningBtnText;
        private Text _roofSolarBtnText;
        private Text _compassText;

        private GameObject _craftPanel;
        private GameObject _questPanel;
        private GameObject _questTrackerRoot;
        private Text _questTrackerText;
        private Text _questJournalHeader;
        private readonly List<Text> _questRowTexts = new List<Text>();
        private GameObject _pausePanel;
        private Text _pauseMuteText;
        private float _hudRefreshTimer;

        public void BuildUI()
        {
            if (_canvas != null) return;
            _font = CozyVisuals.GetUIFont();

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var canvasGo = new GameObject("CozyHUD_Canvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Color creamBg = new Color(0.97f, 0.95f, 0.89f, 0.90f);
            Color darkInk = new Color(0.20f, 0.24f, 0.22f);

            // Top-Left: Mode & Solar Battery
            var tl = CreatePanel("TopLeft", canvasGo.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -24f), new Vector2(410f, 114f), creamBg);
            _modeText = CreateText("ModeTxt", tl.transform, "🚗 駕駛電動露營車", 20, TextAnchor.MiddleLeft, darkInk, new Vector2(18f, -12f), new Vector2(376f, 34f), new Vector2(0f, 1f));
            var batBg = CreatePanel("BatBg", tl.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -54f), new Vector2(374f, 26f), new Color(0.84f, 0.82f, 0.76f, 1f));
            _batteryFill = CreateFill("BatFill", batBg.transform, new Color(0.32f, 0.76f, 0.45f));
            _batteryText = CreateText("BatTxt", batBg.transform, "⚡ 100/100 (+0.7/s) | ☀ 晴朗", 15, TextAnchor.MiddleCenter, darkInk, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), true);
            CreateText("KeySub", tl.transform, "[E]上下車 [B]內裝 [V]第一人稱 [I]背包 [U]改裝 [K]製作", 13, TextAnchor.MiddleLeft, new Color(0.40f, 0.44f, 0.40f), new Vector2(18f, -86f), new Vector2(386f, 22f), new Vector2(0f, 1f));

            // Top-Center: Minimal Exploration Compass (4 Biomes & Landmarks)
            var compBg = CreatePanel("CompassBar", canvasGo.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(670f, 44f), creamBg);
            _compassText = CreateText("CompTxt", compBg.transform, "🧭 北  |  🔥營地  |  💧湖畔  |  🌀風車  |  🔭觀測塔", 14, TextAnchor.MiddleCenter, darkInk, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), true);

            // Top-Right: All 6 Resources (2 compact lines) + Compact Active Quest Tracker Card
            var tr = CreatePanel("TopRight", canvasGo.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-26f, -24f), new Vector2(380f, 76f), creamBg);
            _resourceText = CreateText("ResTxt", tr.transform, "🌲 木 6  |  🪨 石 4  |  🍓 果 3\n🌾 纖 0  |  💎 晶 0  |  🔩 金 0", 16, TextAnchor.MiddleCenter, darkInk, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), true);

            _questTrackerRoot = CreatePanel("QuestTracker", canvasGo.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-26f, -108f), new Vector2(380f, 88f), creamBg);
            _questTrackerText = CreateText("QuestTrackTxt", _questTrackerRoot.transform, "📋 旅居任務 (0/8)   [按 J 查看手帳]\n🌿 初次採集旅居物資 (0/3)", 14, TextAnchor.MiddleLeft, darkInk, new Vector2(14f, 0f), new Vector2(352f, 76f), new Vector2(0f, 0.5f));

            // Center Interaction Prompt Pill
            _promptBox = CreatePanel("PromptBox", canvasGo.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 138f), new Vector2(460f, 46f), creamBg);
            _promptText = CreateText("PromptTxt", _promptBox.transform, "", 20, TextAnchor.MiddleCenter, new Color(0.18f, 0.45f, 0.25f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), true);
            _promptBox.SetActive(false);

            // Toast banner
            _toastText = CreateText("Toast", canvasGo.transform, "", 26, TextAnchor.MiddleCenter, new Color(0.2f, 0.55f, 0.3f), new Vector2(0f, 340f), new Vector2(1200f, 48f), new Vector2(0.5f, 0.5f));
            var outl = _toastText.gameObject.AddComponent<Outline>();
            outl.effectColor = new Color(1f, 0.98f, 0.92f, 0.95f);
            outl.effectDistance = new Vector2(2f, -2f);
            _toastText.gameObject.SetActive(false);

            // Bottom Roof Build Hotbar, Inventory (I), Van Customization (U), & Crafting/Cooking (K)
            BuildRoofHotbar(canvasGo.transform, creamBg, darkInk);
            BuildInventoryPanel(canvasGo.transform, creamBg, darkInk);
            BuildCustomizationPanel(canvasGo.transform, creamBg, darkInk);
            BuildCraftingPanel(canvasGo.transform, creamBg, darkInk);
            BuildQuestPanel(canvasGo.transform, creamBg, darkInk);
            BuildPausePanel(canvasGo.transform, creamBg, darkInk);
        }

        private void BuildPausePanel(Transform parent, Color creamBg, Color darkInk)
        {
            _pausePanel = CreatePanel("PausePanel", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 410f), creamBg);
            CreateText("PauseHdr", _pausePanel.transform, "🌿 陽光旅居 — 選單與操作指南", 24, TextAnchor.MiddleCenter, darkInk, new Vector2(0f, -18f), new Vector2(520f, 36f), new Vector2(0.5f, 1f));
            CreateText("HelpBody", _pausePanel.transform,
                "WASD：開車／走路   |   Space：手煞車／跳躍   |   Shift：輕跑\n" +
                "E：上下車   |   F / 左鍵：採集與互動   |   B：露營車內裝潢\n" +
                "V：第一人稱駕駛／走入車內   |   J：旅居任務手帳   |   I：背包   |   U：改裝\n" +
                "K：製作烹飪   |   H：休息   |   T：時段   |   Y：天氣   |   L：車燈   |   F5：存檔",
                15, TextAnchor.MiddleCenter, new Color(0.32f, 0.36f, 0.32f), new Vector2(0f, -66f), new Vector2(520f, 118f), new Vector2(0.5f, 1f));

            CreateMenuButton("ResumeBtn", _pausePanel.transform, "繼續旅居 (ESC)", new Vector2(-125f, 136f), new Vector2(220f, 46f), new Color(0.76f, 0.92f, 0.80f), darkInk, () => _pausePanel.SetActive(false));
            CreateMenuButton("SaveBtn", _pausePanel.transform, "💾 立即存檔 (F5)", new Vector2(125f, 136f), new Vector2(220f, 46f), new Color(0.84f, 0.90f, 0.96f), darkInk, () => CozyGameManager.Instance.SaveGame(false));

            var muteBtn = CreateMenuButton("MuteBtn", _pausePanel.transform, "🔊 音效：開啟", new Vector2(-125f, 74f), new Vector2(220f, 46f), new Color(0.95f, 0.90f, 0.76f), darkInk, () =>
            {
                CozyAudio.Instance?.ToggleMute();
                if (_pauseMuteText != null && CozyAudio.Instance != null)
                    _pauseMuteText.text = CozyAudio.Instance.IsMuted ? "🔇 音效：靜音" : "🔊 音效：開啟";
            });
            _pauseMuteText = muteBtn.GetComponentInChildren<Text>();

            CreateMenuButton("ResetBtn", _pausePanel.transform, "🔄 重置新存檔 (F9)", new Vector2(125f, 74f), new Vector2(220f, 46f), new Color(0.96f, 0.80f, 0.78f), darkInk, () =>
            {
                CozyGameManager.Instance.ResetSaveData();
                _pausePanel.SetActive(false);
            });

            _pausePanel.SetActive(false);
        }

        private Button CreateMenuButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color bg, Color ink, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreatePanel(name, parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos, size, bg);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            CreateText("Lbl", go.transform, label, 16, TextAnchor.MiddleCenter, ink, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), true);
            return btn;
        }

        private void BuildCraftingPanel(Transform parent, Color creamBg, Color darkInk)
        {
            _craftPanel = CreatePanel("CraftingPanel", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 385f), creamBg);
            CreateText("CraftHdr", _craftPanel.transform, "🍳 工作台製作與露營烹飪   [按 K 關閉]", 22, TextAnchor.MiddleCenter, darkInk, new Vector2(0f, -16f), new Vector2(620f, 34f), new Vector2(0.5f, 1f));

            var recipes = CraftingSystem.Recipes;
            for (int i = 0; i < recipes.Length; i++)
            {
                int idx = i;
                var r = recipes[i];
                var row = CreatePanel($"Recipe_{i}", _craftPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f - i * 74f), new Vector2(590f, 62f), new Color(0.92f, 0.89f, 0.82f));
                var btn = row.AddComponent<Button>();
                btn.targetGraphic = row.GetComponent<Image>();
                btn.onClick.AddListener(() => CozyGameManager.Instance.Crafting.TryCraft(idx, CozyGameManager.Instance));

                CreateText("Name", row.transform, $"{r.Name} — {r.EffectDesc}", 16, TextAnchor.MiddleLeft, darkInk, new Vector2(16f, -8f), new Vector2(560f, 26f), new Vector2(0f, 1f));
                CreateText("Cost", row.transform, $"材料：{CozyGameManager.Instance.Crafting.GetCostText(r)}   [點擊製作]", 14, TextAnchor.MiddleLeft, new Color(0.42f, 0.40f, 0.34f), new Vector2(16f, -34f), new Vector2(560f, 22f), new Vector2(0f, 1f));
            }
            _craftPanel.SetActive(false);
        }

        private void BuildQuestPanel(Transform parent, Color creamBg, Color darkInk)
        {
            _questPanel = CreatePanel("QuestJournalPanel", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 575f), creamBg);
            _questJournalHeader = CreateText("QuestHdr", _questPanel.transform, "📋 陽光旅居手帳 (0 / 8)   [按 J 關閉]", 22, TextAnchor.MiddleCenter, darkInk, new Vector2(0f, -14f), new Vector2(680f, 34f), new Vector2(0.5f, 1f));

            _questRowTexts.Clear();
            var quests = CozyGameManager.Instance.Quests.Quests;
            for (int i = 0; i < quests.Count; i++)
            {
                var row = CreatePanel($"QuestRow_{i}", _questPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f - i * 62f), new Vector2(664f, 54f), new Color(0.92f, 0.89f, 0.82f));
                var txt = CreateText("Txt", row.transform, "", 14, TextAnchor.MiddleLeft, darkInk, new Vector2(14f, 0f), new Vector2(636f, 48f), new Vector2(0f, 0.5f));
                _questRowTexts.Add(txt);
            }
            _questPanel.SetActive(false);
        }

        private void RefreshQuestUI(QuestSystem qs)
        {
            if (qs == null) return;

            if (_questTrackerText != null)
            {
                var active = qs.GetActiveQuest();
                if (active != null)
                {
                    int p = qs.GetProgress(active.Id);
                    _questTrackerText.text = $"📋 旅居任務 ({qs.CompletedCount}/{qs.TotalCount})  [按 J 手帳]\n" +
                                             $"{active.Title} ({p}/{active.TargetCount})\n" +
                                             $"{active.ObjectiveHint}";
                }
                else
                {
                    _questTrackerText.text = $"🏆 旅居任務全部完成 ({qs.CompletedCount}/{qs.TotalCount})！\n自由探索陽光大地與打造理想露營車吧！";
                }
            }

            if (_questPanel != null && _questPanel.activeSelf)
            {
                if (_questJournalHeader != null)
                    _questJournalHeader.text = $"📋 陽光旅居手帳 ({qs.CompletedCount} / {qs.TotalCount})   [按 J 關閉]";

                for (int i = 0; i < _questRowTexts.Count && i < qs.Quests.Count; i++)
                {
                    var q = qs.Quests[i];
                    bool done = qs.IsCompleted(q.Id);
                    int p = qs.GetProgress(q.Id);
                    string badge = done ? "✅ 已完成" : $"📌 {p}/{q.TargetCount}";
                    _questRowTexts[i].text = $"{badge}  {q.Title}   ｜獎勵：{q.RewardDesc}\n    {q.ObjectiveHint}";
                    _questRowTexts[i].color = done ? new Color(0.24f, 0.58f, 0.32f) : new Color(0.20f, 0.24f, 0.22f);
                }
            }
        }

        private void BuildCustomizationPanel(Transform parent, Color creamBg, Color darkInk)
        {
            _customPanel = CreatePanel("CustomizationPanel", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 440f), creamBg);
            CreateText("CustHdr", _customPanel.transform, "🔧 露營車外觀與性能改裝工坊   [按 U 關閉]", 22, TextAnchor.MiddleCenter, darkInk, new Vector2(0f, -16f), new Vector2(580f, 34f), new Vector2(0.5f, 1f));
            CreateText("PaintLbl", _customPanel.transform, "外觀塗裝（免費切換）", 17, TextAnchor.MiddleCenter, new Color(0.35f, 0.38f, 0.34f), new Vector2(0f, -58f), new Vector2(400f, 26f), new Vector2(0.5f, 1f));

            float startX = -202f;
            for (int i = 0; i < VanCustomizationSystem.PaintNames.Length; i++)
            {
                int idx = i;
                var btnGo = CreatePanel($"PaintBtn_{i}", _customPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(startX + i * 135f, -92f), new Vector2(122f, 44f), VanCustomizationSystem.PaintColors[i]);
                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = btnGo.GetComponent<Image>();
                btn.onClick.AddListener(() => CozyGameManager.Instance.Customization.SetPaint(idx, CozyGameManager.Instance.Van));
                CreateText("Lbl", btnGo.transform, VanCustomizationSystem.PaintNames[i], 15, TextAnchor.MiddleCenter, darkInk, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), true);
            }

            // Exterior camping gear toggles (Side Awning + Low-Profile Roof Solar)
            var awnGo = CreatePanel("AwningBtn", _customPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-135f, 190f), new Vector2(256f, 52f), new Color(0.94f, 0.90f, 0.78f));
            var awnBtn = awnGo.AddComponent<Button>();
            awnBtn.targetGraphic = awnGo.GetComponent<Image>();
            _awningBtnText = CreateText("Txt", awnGo.transform, "🏕 車側遮陽棚：收起", 15, TextAnchor.MiddleCenter, darkInk, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), true);
            awnBtn.onClick.AddListener(() => CozyGameManager.Instance.Customization.ToggleAwning(CozyGameManager.Instance.Van));

            var solGo = CreatePanel("RoofSolarBtn", _customPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(135f, 190f), new Vector2(256f, 52f), new Color(0.84f, 0.93f, 0.98f));
            var solBtn = solGo.AddComponent<Button>();
            solBtn.targetGraphic = solGo.GetComponent<Image>();
            _roofSolarBtnText = CreateText("Txt", solGo.transform, "☀ 車頂太陽能板：未裝", 15, TextAnchor.MiddleCenter, darkInk, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), true);
            solBtn.onClick.AddListener(() => CozyGameManager.Instance.Customization.ToggleRoofSolar(CozyGameManager.Instance.Van));

            var batGo = CreatePanel("BatUpgradeBtn", _customPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 114f), new Vector2(526f, 56f), new Color(0.82f, 0.94f, 0.84f));
            var batBtn = batGo.AddComponent<Button>();
            batBtn.targetGraphic = batGo.GetComponent<Image>();
            _batUpgradeBtnText = CreateText("Txt", batGo.transform, "⚡ 升級蓄電池", 16, TextAnchor.MiddleCenter, darkInk, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), true);
            batBtn.onClick.AddListener(() => CozyGameManager.Instance.Customization.TryUpgradeBattery(CozyGameManager.Instance.Inventory, CozyGameManager.Instance.Van));

            var chasGo = CreatePanel("ChasUpgradeBtn", _customPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(526f, 56f), new Color(0.84f, 0.90f, 0.96f));
            var chasBtn = chasGo.AddComponent<Button>();
            chasBtn.targetGraphic = chasGo.GetComponent<Image>();
            _chasUpgradeBtnText = CreateText("Txt", chasGo.transform, "🚙 升級越野底盤", 16, TextAnchor.MiddleCenter, darkInk, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), true);
            chasBtn.onClick.AddListener(() => CozyGameManager.Instance.Customization.TryUpgradeChassis(CozyGameManager.Instance.Inventory, CozyGameManager.Instance.Van));

            _customPanel.SetActive(false);
        }

        private void RefreshCustomizationUI(VanCustomizationSystem cust)
        {
            if (_awningBtnText != null)
                _awningBtnText.text = cust.HasAwning ? "🏕 車側遮陽棚：已展開 ✓" : "🏕 車側遮陽棚：已收起";
            if (_roofSolarBtnText != null)
                _roofSolarBtnText.text = cust.HasRoofSolar ? "☀ 車頂太陽能板：+1.5%/s ✓" : "☀ 車頂太陽能板：未安裝";
            if (_batUpgradeBtnText != null)
            {
                _batUpgradeBtnText.text = cust.BatteryLevel >= 3
                    ? "⚡ 蓄電池 Lv.3 (已滿級・電量 220)"
                    : (cust.BatteryLevel == 1
                        ? "⚡ 升級蓄電池 Lv.1 → Lv.2 (電量 160)｜需 晶礦×2 石×2"
                        : "⚡ 升級蓄電池 Lv.2 → Lv.3 (電量 220)｜需 晶礦×4 金屬×2");
            }
            if (_chasUpgradeBtnText != null)
            {
                _chasUpgradeBtnText.text = cust.ChassisLevel >= 3
                    ? "🚙 越野底盤 Lv.3 (已滿級・極速 20 + 節電 20%)"
                    : (cust.ChassisLevel == 1
                        ? "🚙 升級越野底盤 Lv.1 → Lv.2 (極速 17.5)｜需 木×3 金屬×2"
                        : "🚙 升級越野底盤 Lv.2 → Lv.3 (極速 20 + 節電)｜需 金屬×4 晶礦×2");
            }
        }

        private void BuildInventoryPanel(Transform parent, Color creamBg, Color darkInk)
        {
            _inventoryPanel = CreatePanel("InventoryPanel", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 430f), creamBg);
            _inventoryHeaderText = CreateText("InvHdr", _inventoryPanel.transform, "🎒 旅居背包 (0 / 20)   [按 I 關閉]", 22, TextAnchor.MiddleCenter, darkInk, new Vector2(0f, -14f), new Vector2(640f, 34f), new Vector2(0.5f, 1f));

            _invSlotTexts.Clear();
            const int cols = 5;
            const int rows = 4;
            const float cellW = 118f;
            const float cellH = 78f;
            const float gap = 10f;
            float startX = -((cols - 1) * (cellW + gap)) * 0.5f;
            float startY = 120f;

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    var slot = CreatePanel($"InvSlot_{r}_{c}", _inventoryPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(startX + c * (cellW + gap), startY - r * (cellH + gap)), new Vector2(cellW, cellH), new Color(0.92f, 0.89f, 0.82f, 0.96f));
                    var txt = CreateText("Txt", slot.transform, "—", 15, TextAnchor.MiddleCenter, darkInk, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), true);
                    _invSlotTexts.Add(txt);
                }
            }
            _inventoryPanel.SetActive(false);
        }

        private void RefreshInventoryUI(InventorySystem inv)
        {
            if (_inventoryHeaderText != null)
                _inventoryHeaderText.text = $"🎒 旅居背包 ({inv.UsedSlots} / {InventorySystem.MaxSlots})   [按 I 關閉]";

            var slots = inv.Slots;
            for (int i = 0; i < _invSlotTexts.Count && i < slots.Count; i++)
            {
                if (slots[i].IsEmpty)
                {
                    _invSlotTexts[i].text = "";
                }
                else
                {
                    _invSlotTexts[i].text = $"{ItemCatalog.GetDisplayName(slots[i].Id)}\n×{slots[i].Count}";
                }
            }
        }

        private void BuildRoofHotbar(Transform parent, Color creamBg, Color darkInk)
        {
            _buildBarRoot = CreatePanel("BuildBar", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(1580f, 108f), creamBg);
            _buildHelpText = CreateText("BuildHelp", _buildBarRoot.transform, "🛋️ 車內裝潢（透視窗景）：WASD 移格 | 1~8 選家具 | R 旋轉 | 空白鍵/左鍵 擺放 | X/右鍵 收回 | V 進車內第一人稱 | B 完成", 15, TextAnchor.MiddleCenter, new Color(0.35f, 0.38f, 0.34f), new Vector2(0f, -8f), new Vector2(1540f, 22f), new Vector2(0.5f, 1f));

            _slotBorders.Clear();
            var catalog = RoofBuildSystem.Catalog;
            float slotW = 184f;
            float gap = 8f;
            float startX = -((catalog.Length - 1) * (slotW + gap)) * 0.5f;

            for (int i = 0; i < catalog.Length; i++)
            {
                var spec = catalog[i];
                var border = CreatePanel($"Slot_{i}", _buildBarRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(startX + i * (slotW + gap), 10f), new Vector2(slotW, 66f), new Color(0.75f, 0.72f, 0.65f));
                var inner = CreatePanel("Inner", border.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(slotW - 8f, 58f), new Color(0.99f, 0.97f, 0.93f));
                CreateText("Title", inner.transform, $"[{i + 1}] {spec.Name}", 15, TextAnchor.MiddleCenter, darkInk, new Vector2(0f, 12f), new Vector2(slotW - 10f, 26f), new Vector2(0.5f, 0.5f));
                string costStr = spec.FiberCost > 0 ? $"木{spec.WoodCost} 纖{spec.FiberCost}" : $"木{spec.WoodCost} 石{spec.StoneCost} 果{spec.BerryCost}";
                CreateText("Cost", inner.transform, costStr, 13, TextAnchor.MiddleCenter, new Color(0.45f, 0.42f, 0.36f), new Vector2(0f, -14f), new Vector2(slotW - 10f, 22f), new Vector2(0.5f, 0.5f));
                _slotBorders.Add(border.GetComponent<Image>());
            }

            _buildBarRoot.SetActive(false);
        }

        public void ShowToast(string msg, Color color)
        {
            if (_toastText == null) return;
            _toastText.text = msg;
            _toastText.color = color;
            _toastText.gameObject.SetActive(true);
            _toastTimer = 3.2f;
        }

        private void Update()
        {
            var gm = CozyGameManager.Instance;
            if (gm == null || gm.Van == null) return;

            // Throttle HUD text formatting to ~8 Hz to eliminate per-frame string GC allocations
            _hudRefreshTimer -= Time.unscaledDeltaTime;
            if (_hudRefreshTimer <= 0f)
            {
                _hudRefreshTimer = 0.12f;

                var curPos = gm.Mode == PlayMode.OnFoot ? gm.Explorer.transform.position : gm.Van.transform.position;
                string regionName = RegionSystem.GetDisplayName(RegionSystem.GetRegionAt(curPos));
                string surfLabel = gm.Van.CurrentSurface switch
                {
                    TerrainSurfaceType.Asphalt => "🛣️ 柏油",
                    TerrainSurfaceType.Dirt => "🪨 林道",
                    TerrainSurfaceType.Rock => "⛰️ 岩坡",
                    TerrainSurfaceType.Water => "💦 涉水",
                    _ => "🌿 草地"
                };
                string modeLabel = gm.Mode switch
                {
                    PlayMode.Driving => $"🚗 {Mathf.RoundToInt(gm.Van.SpeedKmh)} km/h ({surfLabel})",
                    PlayMode.OnFoot => "🚶 步行探索",
                    _ => "🛋️ 車內裝潢"
                };
                _modeText.text = $"{modeLabel} | 📍 {regionName} ({RegionSystem.UnlockedCount}/{RegionSystem.TotalRegions})";

                float batPct = Mathf.Clamp01(gm.Van.Battery / gm.Van.MaxBattery);
                _batteryFill.rectTransform.anchorMax = new Vector2(batPct, 1f);
                float sunMult = (gm.TimePreset == TimeOfDayPreset.StarryCamp ? 0.25f : 1f) * (gm.Environment != null ? gm.Environment.SolarWeatherMult : 1f);
                float windMult = RegionSystem.GetWindMultiplierAt(gm.Van.transform.position) * (gm.Environment != null ? gm.Environment.WindWeatherMult : 1f);
                float baseTrickle = gm.TimePreset == TimeOfDayPreset.StarryCamp ? 0.2f : 0.7f;
                float totalGen = baseTrickle + (gm.RoofBuilder.SolarPowerPerSecond + gm.Customization.ExteriorSolarBonus) * sunMult + gm.RoofBuilder.WindPowerPerSecond * windMult;
                string weatherTag = gm.Environment != null ? gm.Environment.WeatherLabel : "☀ 晴朗";
                _batteryText.text = $"⚡ {Mathf.RoundToInt(gm.Van.Battery)}/{Mathf.RoundToInt(gm.Van.MaxBattery)} (+{totalGen:0.0}/s) | {weatherTag}";

                if (_compassText != null)
                {
                    var cam = Camera.main;
                    float heading = cam != null ? cam.transform.eulerAngles.y : gm.Van.Yaw;
                    string card = GetCardinalLabel(heading);
                    string lakeStr = FormatLandmark(curPos, heading, new Vector3(42f, 0f, 32f), "💧湖畔");
                    string windStr = FormatLandmark(curPos, heading, new Vector3(-58f, 0f, 48f), "🌀風車");
                    string peakStr = FormatLandmark(curPos, heading, new Vector3(12f, 0f, -118f), "🔭觀測塔");
                    string thirdStr = gm.Mode == PlayMode.OnFoot
                        ? FormatLandmark(curPos, heading, gm.Van.transform.position, "🚐房車")
                        : FormatLandmark(curPos, heading, new Vector3(7.5f, 0f, 6f), "🔥營地");
                    _compassText.text = $"🧭 {card} | {thirdStr} | {lakeStr} | {windStr} | {peakStr}";
                }

                string buffTag = "";
                if (gm.CozyBuffTimer > 0f) buffTag += $" 🍲{Mathf.CeilToInt(gm.CozyBuffTimer)}s";
                if (gm.HarvestBuffTimer > 0f) buffTag += $" 🍵{Mathf.CeilToInt(gm.HarvestBuffTimer)}s";
                int fiber = gm.Inventory.GetCount(ItemId.Fiber);
                int quartz = gm.Inventory.GetCount(ItemId.Quartz);
                int scrap = gm.Inventory.GetCount(ItemId.Scrap);
                _resourceText.text = $"🌲 木 {gm.Wood}  |  🪨 石 {gm.Stone}  |  🍓 果 {gm.Berries}{buffTag}\n" +
                                     $"🌾 纖 {fiber}  |  💎 晶 {quartz}  |  🔩 金 {scrap}";

                if (_inventoryPanel != null && _inventoryPanel.activeSelf) RefreshInventoryUI(gm.Inventory);
                if (_customPanel != null && _customPanel.activeSelf) RefreshCustomizationUI(gm.Customization);
                RefreshQuestUI(gm.Quests);
            }

            // Context-sensitive unified IInteractable prompt
            string prompt = "";
            if (gm.Mode == PlayMode.OnFoot)
            {
                if (gm.Explorer.CurrentInteractable != null)
                    prompt = gm.Explorer.CurrentInteractable.InteractionPrompt;
                else if (gm.Explorer.IsNearVan)
                    prompt = "[E] 上車開車   |   [B] 露營車內裝潢";
            }
            else if (gm.Mode == PlayMode.Driving && gm.Van.Battery < 12f)
            {
                prompt = "⚡ 電量偏低！按 [B] 在車內加裝【8 車載綠能電池】充電！";
            }

            _promptBox.SetActive(!string.IsNullOrEmpty(prompt));
            if (!string.IsNullOrEmpty(prompt)) _promptText.text = prompt;

            // Roof build hotbar visibility & highlight (auto-hide quest tracker during interior decorating for clean view)
            bool inBuild = gm.Mode == PlayMode.RoofBuilding;
            if (_buildBarRoot.activeSelf != inBuild) _buildBarRoot.SetActive(inBuild);
            if (_questTrackerRoot != null && _questTrackerRoot.activeSelf == inBuild) _questTrackerRoot.SetActive(!inBuild);
            if (inBuild)
            {
                if (_buildHelpText != null)
                {
                    string restTag = gm.RoofBuilder.HasRestArea ? "🛏休息✓[H]" : "🛏缺床鋪";
                    string cookTag = gm.RoofBuilder.HasKitchen ? "🍳料理✓[K]" : "🍳缺流理台";
                    _buildHelpText.text = $"🛋️ 車內裝潢 ({restTag}・{cookTag})：WASD 移格 | 1~8 選家具 | R 旋轉 | 左鍵/空白鍵 擺放 | 右鍵 收回 | V 走入車內 | B 完成";
                }
                for (int i = 0; i < _slotBorders.Count; i++)
                {
                    _slotBorders[i].color = i == gm.RoofBuilder.SelectedIndex
                        ? new Color(0.28f, 0.78f, 0.42f)
                        : new Color(0.76f, 0.73f, 0.66f);
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                bool anySubOpen = (_inventoryPanel != null && _inventoryPanel.activeSelf)
                    || (_customPanel != null && _customPanel.activeSelf)
                    || (_craftPanel != null && _craftPanel.activeSelf)
                    || (_questPanel != null && _questPanel.activeSelf);
                if (anySubOpen)
                {
                    CloseAllPopups();
                }
                else if (_pausePanel != null)
                {
                    _pausePanel.SetActive(!_pausePanel.activeSelf);
                }
            }
            if (Input.GetKeyDown(KeyCode.I) && _inventoryPanel != null)
            {
                bool next = !_inventoryPanel.activeSelf;
                CloseAllPopups();
                _inventoryPanel.SetActive(next);
                if (next) RefreshInventoryUI(gm.Inventory);
            }
            if (Input.GetKeyDown(KeyCode.U) && _customPanel != null)
            {
                bool next = !_customPanel.activeSelf;
                CloseAllPopups();
                _customPanel.SetActive(next);
                if (next) RefreshCustomizationUI(gm.Customization);
            }
            if (Input.GetKeyDown(KeyCode.K) && _craftPanel != null)
            {
                bool next = !_craftPanel.activeSelf;
                CloseAllPopups();
                _craftPanel.SetActive(next);
            }
            if (Input.GetKeyDown(KeyCode.J) && _questPanel != null)
            {
                bool next = !_questPanel.activeSelf;
                CloseAllPopups();
                _questPanel.SetActive(next);
                if (next) RefreshQuestUI(gm.Quests);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f) _toastText.gameObject.SetActive(false);
            }
        }

        private static string GetCardinalLabel(float yawDeg)
        {
            float y = Mathf.Repeat(yawDeg, 360f);
            if (y < 22.5f || y >= 337.5f) return "北";
            if (y < 67.5f) return "東北";
            if (y < 112.5f) return "東";
            if (y < 157.5f) return "東南";
            if (y < 202.5f) return "南";
            if (y < 247.5f) return "西南";
            if (y < 292.5f) return "西";
            return "西北";
        }

        private static string FormatLandmark(Vector3 from, float camYaw, Vector3 target, string label)
        {
            Vector2 d = new Vector2(target.x - from.x, target.z - from.z);
            float dist = d.magnitude;
            float targetYaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(camYaw, targetYaw);
            string arrow = Mathf.Abs(delta) < 35f ? "↑" : (Mathf.Abs(delta) > 145f ? "↓" : (delta > 0f ? "→" : "←"));
            return $"{label}{arrow}{Mathf.RoundToInt(dist)}m";
        }

        private void CloseAllPopups()
        {
            if (_inventoryPanel != null) _inventoryPanel.SetActive(false);
            if (_customPanel != null) _customPanel.SetActive(false);
            if (_craftPanel != null) _craftPanel.SetActive(false);
            if (_questPanel != null) _questPanel.SetActive(false);
            if (_pausePanel != null) _pausePanel.SetActive(false);
        }

        private GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = color;
            return go;
        }

        private Image CreateFill(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private Text CreateText(string name, Transform parent, string content, int size, TextAnchor align, Color color, Vector2 pos, Vector2 boxSize, Vector2 anchor, bool stretch = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            if (stretch)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            else
            {
                rt.anchorMin = anchor;
                rt.anchorMax = anchor;
                rt.pivot = anchor;
                rt.anchoredPosition = pos;
                rt.sizeDelta = boxSize;
            }
            var txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = _font;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }
    }
}
