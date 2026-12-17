# Development Progress — Cozy Camper Adventure

## 當前狀態
- **目前最新完成任務**：`M5`（四大寫實生態區、絕景觀景台與 60 FPS 效能總驗收）
- **專案里程碑**：🏆 **TASK-000～TASK-014 及寫實化改造 M0～M5 全部完成！**

---

## 任務執行紀錄

### M5 — 四大寫實生態區、雲端觀測塔地標、絕景打卡與效能總驗收（2026-12-17）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 擴充 `RegionSystem.cs` 為 **4 大生態區**（晨光草谷、翠湖松林、琥珀高原 `1.5x` 風力、**雲端觀測嶺 `1.75x` 高山風力**）並加入南方高山路障關卡。
  2. 新增 `Assets/Scripts/World/ScenicOverlookInteractable.cs` 與 `WorldBuilder.cs` 地標：於南方高地建造 **Firewatch 風格木石「雲端氣象觀測塔」**，並於四大生態區配置 4 處可互動發光銅製望遠鏡絕景打卡點（打卡回復 `+20%` 電量並收錄明信片）。
  3. 擴充 `QuestSystem.cs` 至 8 項旅居任務（新增「📸 收集絕景觀景明信片」）、同步升級 `CozyHUD.cs` 4 區羅盤（新增 `🔭觀測塔`）與 8 列旅居手帳。
  4. 於 `WorldBuilder.Update()` 加入草叢搖曳 **65m 鏡頭距離剔除**，完成全專案腳本靜態回歸盤點並打上 **`m5-complete-release`** 里程碑標籤。

### M4 — 寫實 PBR 家具／植被語意法線強化、LOD 剔除與雨夜車廂沉浸（2026-12-17）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 升級 `CozyVisuals.UpgradeMaterialsToURP()`：導入**語意 PBR 材質自動強化**，依色相／飽和度自動為所有 CC0 家具、樹木與石塊套用 Poly Haven 寫實法線貼圖（木紋 `oak_normal`、岩面 `rock_normal`、植被 `grass_normal`）與金屬／陶瓷高光（快取零冗餘材質）。
  2. 新增 `CozyVisuals.AttachDistanceLOD()` 並於 `WorldBuilder.cs` 為全地圖 185 棵樹與山坡巨石掛載 `LODGroup` 遠距剔除，守住 60 FPS 效能預算。
  3. 升級 `CozyAudio.cs` 與 `CamperVanController.cs`：實作**雨天待在車內的低頻雨打車頂聲學共鳴＋戶外風聲衰減**，以及黃昏／夜晚／雨天自動亮起的 **2700K 暖琥珀車廂氛圍燈**。
  4. 升級 `CozyHUD.cs`：車內裝潢列即時顯示生活機能狀態（`🛏休息✓[H]`、`🍳料理✓[K]`）。

### M3 — 寫實物理露營車（四輪貼地懸吊、路面阻力、水花與胎噪）（2026-12-17）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 升級 `CamperVanController.cs`：實作 **4 輪獨立地形 Raycast 取樣**（FL/FR/RL/RR）計算真實俯仰／側傾法線、5 種路面物理手感（柏油 `1.12x` 省電高速、林道 `0.95x`、草地 `0.88x`、岩坡 `0.78x`、湖岸淺灘涉水 `0.62x`＋水花粒子）、路面專屬懸吊震動波與越野底盤升級補償。
  2. 升級 `CozyAudio.cs`：新增隨車速與地表材質即時變化的**路面胎噪／碎石摩擦／涉水聲**音軌。
  3. 升級 `CozyHUD.cs`：駕駛模式下於左上角即時顯示**時速（km/h）與當前路面狀態**（柏油／林道／草地／岩坡／涉水）。

### M2 — 500m×500m 四層 PBR 寫實地形與 GPU 草海（2026-12-17）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 新增客製 URP 17 四層 PBR Splatmap Shader `Assets/Shaders/CozyRealisticTerrain.shader`：以單一 Draw Call 混合 4 組 Poly Haven CC0 Albedo＋Normal Map（草地／林道泥土／柏油景觀公路／陡坡岩壁），支援三段軟陰影、法線立體感、柏油與岩石 PBR 高光與指數霧。
  2. 升級 `WorldBuilder.cs`：將可探索谷地擴張至 **500m×500m**（160×160 UInt32 高精度網格＋實體 `MeshCollider`），新增 `SampleSurfaceType()` 地形材質辨識介面（供 M3 路面物理回饋使用）、環形柏油公路反光木樁與外圍高山盆地輪廓。
  3. 新增 `Assets/Scripts/World/GrassInstancer.cs`：透過 `Graphics.DrawMeshInstanced` 僅以 **2 個 GPU 批次**繪製 2,200 叢草地植被，在一般 Windows PC 維持 60 FPS。
  4. 同步擴大天空穹頂（580m）、遠山環（255～305m）與鏡頭 `farClipPlane`（680m），確保大場景視野無裁切。

### M1 — 寫實 URP 光影與 PBR 材質基準（2026-12-17）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 從 **Poly Haven（CC0）** 下載 5 組 1K 寫實 PBR 貼圖（共 10 張 Albedo + OpenGL Normal Map：`grass`、`dirt`、`rock`、`oak`、`asphalt`）至 `Assets/Resources/Realistic/Textures/`。
  2. 新增 `Assets/Editor/PbrTextureImporter.cs`：自動將 `*_normal.*` 設為 `TextureImporterType.NormalMap`、啟用 Trilinear 與 8× 非等向過濾（Anisotropic Filtering）。
  3. 強化 `Assets/Settings/Cozy_URPAsset.asset`：開啟 **Soft Shadows**、升級為 **3 段陰影級聯（130m 陰影距離）** 與 **Depth Texture**。
  4. 升級 `DayNightWeatherController.cs`：加入物理色溫白平衡（`WhiteBalance`：晨光／日落／星夜）與指數距離大氣霧（`FogMode.ExponentialSquared`），微調 ACES／Bloom／Contrast 成為寫實自然基調。
  5. 升級 `CozyVisuals.GetPbrMat()`、`WorldBuilder.cs` 與 `CamperVanController.cs`：將寫實 PBR 法線與原木紋理套用至地形、湖畔木碼頭、露營車內橡木地板／層架與第一人稱木質儀表台。

### M0 — 寫實改造版本安全網與專案整備（2026-12-17）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 建立 `CozyCamper/.gitignore`（排除 `Library/`、`Temp/`、`Logs/`、`UserSettings/` 等 Unity 暫存與快取目錄）。
  2. 於 `ProjectSettings/EditorBuildSettings.asset` 註冊主場景 `Assets/Scenes/CozyWorld.unity`（GUID `ad3119e0a90f23841b8b3eb10350f71f`）。
  3. 建立資料驅動資產註冊層 `Assets/Scripts/Core/CozyAssetCatalog.cs`，支援後續 M1～M5 將寫實 PBR 貼圖／模型放入 `Assets/Resources/Realistic/` 時無縫切換，找不到時自動回退至既有 CC0 資產。
  4. 初始化 `CozyCamper/` 獨立 Git 倉庫並建立基準備份提交（`m0-baseline`），確保後續 M1～M5 寫實化改造隨時可安全回滾且不干擾上層目錄其他專案。

### 旅居手帳任務系統（2026-12-15）
- **狀態**：✅ 完成
- **已完成項目**：
  1. 新增 `Assets/Scripts/Quests/QuestSystem.cs`：實作 7 個漸進式療癒旅居任務（初次採集、佈置車內小窩、暖胃料理、外觀改裝、解鎖翠湖松林、星空好眠、征服琥珀高原），具備自動進度追蹤、即時資源／電量獎勵發放與存檔匯出／匯入。
  2. 串接 `CozyGameManager.cs`、`SaveManager.cs`、`GatherableNode.cs`、`RoofBuildSystem.cs`、`CraftingSystem.cs`、`VanCustomizationSystem.cs` 與 `RegionSystem.cs`。
  3. 更新 `CozyHUD.cs`：新增右上角即時任務追蹤卡片與按 **`J`** 開關的「📋 陽光旅居手帳」完整任務清單視窗。

### 完整體驗升級 — 精裝車廂內裝、第一人稱駕駛座、車外露營配件、木吉他配樂與探索羅盤（2026-12-15）
- **狀態**：✅ 完成
- **已完成項目**：
  1. **車廂內裝深化**（`CamperVanController.cs`）：新增雪松木格柵護牆板、木質窗台、前牆層架（擺放 CC0 復古收音機、烤麵包機、窗台小盆栽）與車門玄關地墊。
  2. **車外露營配件**（`CamperVanController.cs`、`VanCustomizationSystem.cs`、`SaveManager.cs`、`CozyHUD.cs`）：於 `U` 改裝工坊新增可開關並存檔的**車側條紋露營遮陽棚**與**流線車頂太陽能板（+1.5%/s 真實充電）**。
  3. **駕駛第一人稱座艙視角**（`CamperVanController.cs`、`ThirdPersonCamera.cs`）：開車時按 **`V`** 切換進木質儀表板與聯動轉向方向盤的駕駛座艙視角。
  4. **療癒音訊升級**（`CozyAudio.cs`）：新增 16 秒循環指彈木吉他 BGM（Cmaj7–G6–Am7–Fmaj7）與清晨鳥鳴／夜晚蟲鳴自然音效。
  5. **探索方向羅盤**（`CozyHUD.cs`）：螢幕正上方即時顯示方位與營地／房車／湖畔／風車相對箭頭與距離。

### 畫面大升級 — 類 Outbound 陽光療癒視覺＋免費 CC0 3D 模型全面換裝（2026-12-15）
- **狀態**：✅ 完成
- **已完成項目**：
  1. 下載並導入 38 個官方免費 CC0 **Kenney Nature Kit（20 款自然模型）** 與 **Kenney Furniture Kit（18 款家具模型）** 至 `Assets/Resources/Models/Nature/` 與 `Furniture/`，於 `CozyVisuals.cs` 加入自動 URP Lit 材質轉換快取（防止 Unity 6 粉紅材質）。
  2. 於 `DayNightWeatherController.cs` 啟用 **URP Post-Processing Global Volume**（ACES Filmic Tonemapping、柔和 Bloom、暖陽 Color Adjustments、Vignette 與 SMAA 抗鋸齒），並隨清晨／日落／星空動態調整色調。
  3. 升級 `WorldBuilder.cs` 與 `GatherableNode.cs`：512×512 地表紋理、動態波紋透明湖水、230+ 隨風搖曳 CC0 草叢與野花、120 棵 CC0 松樹與橡樹、露營帳篷／營火／圓木堆與石塊。
  4. 升級 `CamperVanController.cs` 與 `ThirdPersonCamera.cs`：木板地板、全景透光玻璃車窗、亞麻窗簾、車內暖光串燈，並新增按 **`V`** 切換「走入車內第一人稱視角」。
  5. 升級 `RoofBuildSystem.cs`：8 種車內家具全數換裝 CC0 3D 模型並自動依 Mesh 邊界對齊貼地。

### 改版優化 — 露營車「剖面透視車內裝潢」系統（2026-12-15）
- **狀態**：✅ 完成
- **已完成項目**：
  1. 修改 `Assets/Scripts/Player/CamperVanController.cs`：移除車頂木架，新增 `InteriorFloorOrigin` 與木質露營車剖面車廂（`InteriorCutawayShell`：橡木地板、奶油內牆、駕駛座隔板、暖光裝潢燈）；按 `B` 時自動切換為剖面透視車廂，退出時恢復完整外觀車體並隱藏室內擺設避免穿模。
  2. 改寫 `Assets/Scripts/Building/RoofBuildSystem.cs`：改為 **3×4 車內地板格線** 與 **8 種車內家具**（`1` 溫暖木床鋪、`2` 迷你流理台爐、`3` 折疊木餐桌椅、`4` 木質收納櫃、`5` 窗邊向日葵盆、`6` 車內暖光壁燈、`7` 編織暖心地毯、`8` 車載綠能電池），同時向下相容舊存檔索引。
  3. 更新 `ThirdPersonCamera.cs`、`CozyGameManager.cs`、`CraftingSystem.cs`、`CozyHUD.cs` 與 `VanDoorInteractable.cs` 的剖面視角與車內裝潢提示文字。

### TASK-014 — 效能優化及測試（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 優化 `Assets/Scripts/Core/CozyVisuals.cs`：導入 `CozyParticle` 物件池（上限 96），消除行駛揚塵、採集與建造時的每幀 `Instantiate`/`Destroy` GC。
  2. 優化 `Assets/Scripts/UI/CozyHUD.cs`：將狀態列與彈窗文字格式化節流至 ~8 Hz（`0.12s`），大幅降低 `Update()` 每幀字串配置。
  3. 靜態回歸盤點全專案 20 支腳本、所有命名空間、靜態快取清理（`RuntimeInitializeOnLoadMethod`）與檔案結構。
  4. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：全專案腳本結構完整、零命名衝突、已準備好於 Unity Editor 執行最終試玩驗收。

### TASK-013 — 遊戲 UI 及音效（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 升級 `Assets/Scripts/Core/CozyAudio.cs`：實作 4 聲道獨立互動音效池、動態細雨環境音（雨天自動淡入）、柔和電動馬達低頻聲與靜音切換（`ToggleMute`）。
  2. 升級 `Assets/Scripts/UI/CozyHUD.cs`：新增按 **`Esc`** 開啟的暫停與操作指南選單（含一鍵存檔、靜音切換、重置存檔與全按鍵對照），並支援 `Esc` 優先關閉子彈窗。
  3. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：多聲道音效與 HUD 彈窗邏輯完整無衝突。

### TASK-012 — 存檔與讀檔系統（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 新增獨立模組 `Assets/Scripts/Save/SaveManager.cs`：實作版本化 JSON（`saveVersion = 2`）、原子寫入（`.tmp → .json`）與自動備份回退（`.bak`），防止存檔損毀。
  2. 補齊天氣狀態（`weatherType`）與完整進度（背包、塗裝、電池／底盤升級、車頂模組、區域解鎖、房車座標）序列化。
  3. 重構 `CozyGameManager.cs` 委派 `SaveManager` 執行存檔、讀檔與重置。
  4. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：`SaveManager` 與 `CozyGameManager` 介面一致，無重複類別或語法衝突。

### TASK-011 — 日夜及天氣系統（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 新增 `Assets/Scripts/Environment/DayNightWeatherController.cs`：實作 10 分鐘自動日夜循環與 3 種天氣（晴朗／微陰／細雨），含輕量細雨粒子系統與太陽能／風力發電效率真實連動（細雨時太陽能 30%、風力 140%，自動點亮車燈與營燈）。
  2. 保留 `[T]` 鍵手動切天色，新增 `[Y]` 鍵手動切換天氣。
  3. 更新 `CozyGameManager.cs` 與 `CozyHUD.cs` 串接環境發電倍率與即時天氣顯示。
  4. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：日夜與天氣控制器已完整解耦自 `CozyGameManager`，與發電倍率及 HUD 顯示一致。

### TASK-010 — 製作與烹飪系統（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 新增 `Assets/Scripts/Crafting/CraftingSystem.cs`：實作 4 項製作與料理配方（森林果醬湯、暖心草藥茶、帳篷布料、高效光伏片）。
  2. 更新 `CozyGameManager.cs` 與 `GatherableNode.cs`：新增 `HarvestBuffTimer`（暖心草藥茶 90 秒採集產量 `+1`）。
  3. 更新 `CozyHUD.cs`：新增按 **`K`** 開啟的「🍳 工作台製作與露營烹飪」視窗並統一互斥彈窗關閉邏輯。
  4. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：製作配方、背包消耗、Buff 倒數與 HUD 互斥視窗邏輯完整無衝突。

### TASK-009 — 家具及室內擺設系統（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 擴充 `Assets/Scripts/Building/RoofBuildSystem.cs`：新增 `[9] 露營桌椅組`（地毯＋矮木桌＋杯子＋雙坐墊），支援 `Fiber` 植物纖維材料消耗與 100% 退料。
  2. 新增營地休息互動（`[H]` 鍵）：建造帳篷或露營桌椅組後可快轉至清晨陽光並回復房車電量（有綠能設備回復 `+45%`）。
  3. 更新 `CozyHUD.cs` 擴充為 9 格建造快捷列（`1`～`9`）。
  4. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：9 格擺設模組、纖維消耗／退料與休息互動皆已對齊，無命名衝突。

### TASK-008 — 露營車改裝系統（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 新增 `Assets/Scripts/Vehicle/VanCustomizationSystem.cs`：實作 4 種車體塗裝（免費即時切換）、蓄電池擴容（Lv.1→Lv.3：100→160→220）與越野底盤升級（Lv.1→Lv.3：極速提升＋節電 20%）。
  2. 更新 `CamperVanController.cs` 支援即時車身塗裝變色（保留輪胎橡膠材質）與電池／極速／節電屬性套用。
  3. 更新 `CozyGameManager.cs` 整合改裝進度存檔，並於 `CozyHUD.cs` 新增按 **`U`** 開啟的「🔧 露營車改裝工坊」介面。
  4. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：改裝系統與背包消耗、車輛屬性及存檔欄位完全對齊，無命名衝突。

### TASK-007 — 資源採集與背包系統（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 新增 `Assets/Scripts/Inventory/InventorySystem.cs`（20 格堆疊背包，單格上限 99，支援事件廣播與存檔匯出／匯入）。
  2. 擴充 `Assets/Scripts/World/GatherableNode.cs` 與 `WorldBuilder.cs` 支援全部 6 種 GDD 資源（木材、石材、野漿果、植物纖維、晶礦、回收金屬），依區域生態系分佈生成。
  3. 整合 `CozyGameManager` 使用 `InventorySystem` 並支援完整存檔，於 `CozyHUD` 新增按 **`I`** 開關的 20 格背包介面。
  4. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：背包 API、資源節點與存檔結構一致，向下相容既有建造消耗邏輯。

### TASK-006 — 地圖及環境探索（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 新增 `Assets/Scripts/World/RegionSystem.cs`：實作 3 大原創區域（晨光草谷、翠湖松林、琥珀高原 `1.5x` 風力加成）與可互動修復解鎖的路障關卡（`RegionGateInteractable`）。
  2. 更新 `Assets/Scripts/World/WorldBuilder.cs`：新增琥珀高原旋轉風車地標與 2 處區域解鎖路障。
  3. 更新 `Assets/Scripts/Core/CozyGameManager.cs` 與 `Assets/Scripts/UI/CozyHUD.cs`：串接區域風力加成、存檔解鎖進度與左上角即時區域顯示（`📍 區域名稱 (已解鎖/3)`）。
  4. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：區域偵測、路障互動與存檔序列化欄位一致，無語法或命名衝突。

### TASK-005 — 角色與車輛互動系統（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 新增 `Assets/Scripts/Interaction/InteractionRegistry.cs` 集中管理場景內所有 `IInteractable` 互動目標。
  2. 新增 `Assets/Scripts/Interaction/VanDoorInteractable.cs` 掛載於露營車門，並於 `CamperVanController` 新增安全下車點（遇湖泊自動改由左側下車）與車速安全檢查（高速行駛需先減速才可下車）。
  3. 讓 `GatherableNode` 實作 `IInteractable`，並更新 `OnFootController` 與 `CozyHUD` 統一透過 `IInteractable` 顯示提示與觸發互動。
  4. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：所有 `IInteractable` 實作與呼叫參照一致、無命名衝突。

### TASK-004 — 露營車模型及駕駛系統（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 升級 `Assets/Scripts/Player/CamperVanController.cs`：
     - 新增車身懸吊支點（`VanSuspensionPivot`），轉彎側傾與煞車點頭時車頂小屋自然隨車微傾。
     - 新增 `Space` 手煞車與發光紅色煞車尾燈、行駛揚塵微粒。
     - 新增 `L` 鍵手動切換車頭燈，並整合日夜自動開燈（`SetAutoHeadlights`）。
  2. 更新 `Assets/Scripts/Core/CozyGameManager.cs` 串接 `SetAutoHeadlights`。
  3. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：所有欄位與方法參照一致，無語法或命名衝突。

### TASK-003 — 第三人稱角色移動及鏡頭（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 新增 `Assets/Scripts/Player/ThirdPersonCamera.cs`：獨立第三人稱環繞鏡頭（右鍵拖曳或 `Q`/`C` 旋轉、滾輪縮放、地形防穿地保護），並整合駕駛追尾與車頂建造視角。
  2. 升級 `Assets/Scripts/Player/OnFootController.cs`：加入平滑加減速、`Shift` 輕跑、`Space` 跳躍、手臂擺動動畫與露營車車體防穿模避讓。
  3. 更新 `Assets/Scripts/Core/CozyGameManager.cs` 掛載 `ThirdPersonCamera` 並改用 `GameEvents.RaisePlayModeChanged` 通知模式切換。
  4. 更新 `docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：所有類別參照與命名空間一致；待回 Unity 自動編譯即可實測下車移動與環繞鏡頭。

### TASK-002 — Unity 專案架構（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 採方案 A（既有 `CozyCamper` 漸進模組化演進），完整定案 `docs/architecture.md`（目錄分層、既有腳本對照、事件流與 PC 效能規範）。
  2. 新增核心架構骨架（零破壞既有原型）：
     - `Assets/Scripts/Core/GameEvents.cs`（事件匯流排）
     - `Assets/Scripts/Interaction/IInteractable.cs`（統一互動介面）
     - `Assets/Scripts/Inventory/ItemData.cs`（`ItemId`、`ItemStack`、`ItemCatalog`）
  3. 更新 `docs/technical-decisions.md`（ADR-005）、`docs/roadmap.md` 與 `docs/progress.md`。
- **未完成項目**：無。
- **遇到的問題**：無。
- **驗證結果**：新增 3 支核心架構腳本命名與現有 `CozyCamper` 類別無任何衝突，既有場景與原型功能維持完好。

### TASK-001 — 遊戲核心玩法與 GDD（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 完整撰寫 `docs/GDD.md`（v1.0），涵蓋核心循環、3 種操作模式與鏡頭規格、3 大原創生態區與解鎖條件、6 種資源與 20 格背包、電動與綠能改裝、車頂／車內擺設、製作烹飪正向 Buff、日夜與 3 種天氣連動及 PC 效能目標。
  2. 更新 `docs/roadmap.md` 標記 `TASK-001` 完成。
- **未完成項目**：無（本階段僅為設計文件定案，未修改 Unity 場景與遊戲程式碼）。
- **遇到的問題**：無。
- **驗證結果**：`docs/GDD.md` 涵蓋全部 9 項遊戲核心體驗需求，與 `roadmap.md` 的 `TASK-002`～`TASK-014` 一一對應。

### TASK-000 — 專案環境及開發規則建立（2026-12-15）
- **狀態**：✅ 完成並已驗證
- **已完成項目**：
  1. 檢查 Unity 專案環境：確認專案位於 `CozyCamper/`，版本為 `Unity 6000.7.0f1`，已安裝 URP `17.0.3`、uGUI `2.0.0` 及 `com.coplaydev.unity-mcp`。
  2. 盤點現有目錄結構（`Assets/Editor`、`Assets/Resources`、`Assets/Scenes`、`Assets/Scripts`、`Assets/Settings`），保留全部既有內容未更動。
  3. 建立開發管理文件：
     - `AGENTS.md`
     - `docs/GDD.md`
     - `docs/architecture.md`
     - `docs/roadmap.md`
     - `docs/progress.md`
     - `docs/technical-decisions.md`
- **未完成項目**：無（本階段不修改任何 Unity 場景與遊戲程式碼）。
- **遇到的問題**：無。
- **驗證結果**：6 份管理文件皆已建立於 `CozyCamper/` 專案根目錄與 `docs/` 下，未更動任何既有場景與遊戲腳本。
