# System Architecture — Cozy Camper Adventure

> 版本：v1.0（TASK-002 定案｜採方案 A：基於既有 `CozyCamper` 原型漸進模組化演進）

---

## 1. 目錄與命名空間規劃
統一根命名空間為 `CozyCamper`，依系統職責分置於 `Assets/Scripts/`：

| 資料夾 | 職責 | 既有腳本（保留演進） | 後續擴充（TASK-003～014） |
|---|---|---|---|
| `Scripts/Core/` | 遊戲生命週期、模式切換、事件匯流排、共用視覺與音效 | `CozyGameManager.cs`、`CozyVisuals.cs`、`CozyAudio.cs` | `GameEvents.cs`（本次建立） |
| `Scripts/Player/` | 第三人稱角色控制、動畫與鏡頭 | `OnFootController.cs` | 第三人稱平滑鏡頭控制器（TASK-003） |
| `Scripts/Vehicle/` | 露營車駕駛、能源、外觀與底盤改裝 | `Player/CamperVanController.cs`（保留路徑避免 meta 斷裂） | 外觀與能源改裝模組（TASK-008） |
| `Scripts/Interaction/` | 統一互動介面與目標偵測 | — | `IInteractable.cs`（本次建立）、上下車與物件互動（TASK-005） |
| `Scripts/World/` | 開放世界地形、生態區、地標、區域解鎖與採集節點 | `WorldBuilder.cs`、`GatherableNode.cs` | 多區域解鎖與地標系統（TASK-006） |
| `Scripts/Inventory/` | 物品定義、20 格堆疊背包 | — | `ItemData.cs`（本次建立）、`InventorySystem.cs`（TASK-007） |
| `Scripts/Building/` | 車頂 `3×5` 與車內家具擺設 | `RoofBuildSystem.cs` | 車內擺設與互動擴充（TASK-009） |
| `Scripts/Crafting/` | 製作配方與露營烹飪 | — | 製作與烹飪系統（TASK-010） |
| `Scripts/Environment/` | 自動日夜循環與晴／陰／細雨天氣 | — | `DayNightWeatherController.cs`（TASK-011） |
| `Scripts/Save/` | JSON 存檔與讀檔序列化 | 內嵌於 `CozyGameManager.cs` | 獨立 `SaveManager.cs`（TASK-012） |
| `Scripts/UI/` | HUD、背包、製作、暫停介面 | `CozyHUD.cs` | 完整 UI 視窗系統（TASK-013） |

---

## 2. 系統通訊與解耦設計
- **事件匯流排（`GameEvents`）**：
  - 狀態變更（模式切換、資源增減、區域解鎖、時段／天氣變化、Toast 提示）透過 `GameEvents` 廣播。
  - UI 與音效訂閱事件更新，避免每個系統都直接硬寫 `CozyHUD` 或 `CozyAudio` 參照。
- **統一互動介面（`IInteractable`）**：
  - 凡可由角色互動的對象（露營車門、採集節點、路障、烹飪爐、帳篷床鋪）皆實作 `IInteractable`。
  - 角色只需偵測範圍內最近的 `IInteractable`，即可統一顯示提示文字並觸發互動。
- **資料驅動結構**：
  - 物品定義（`ItemId` / `ItemStack`）、配方與改裝件採純 C# 資料表管理，不強迫依賴大量 Asset 檔，便於版本控制與快速迭代。

---

## 3. 效能與相容性規範（Windows PC）
- 渲染管線：URP `17.0.3` + Soft Shadows + ACES Tonemapping + 適度 Bloom。
- 靜態快取管理：所有 `static` 事件與快取皆加 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`，確保重啟 Play Mode 無殘留。
- 低 GC 原則：`Update()` 內避免 `new` 集合或 `GetComponent` 重複查詢。
