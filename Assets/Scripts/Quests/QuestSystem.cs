using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyCamper
{
    [Serializable]
    public class SavedQuestProgress
    {
        public string id;
        public int progress;
        public bool completed;
    }

    public class QuestDefinition
    {
        public string Id;
        public string Title;
        public string ObjectiveHint;
        public int TargetCount;
        public string RewardDesc;
        public Action<CozyGameManager> GrantReward;
    }

    /// <summary>
    /// Cozy Camper journey quest & milestone tracker with automatic progression,
    /// positive rewards, and save/load persistence.
    /// </summary>
    public class QuestSystem
    {
        public readonly List<QuestDefinition> Quests = new List<QuestDefinition>();
        private readonly Dictionary<string, int> _progress = new Dictionary<string, int>();
        private readonly HashSet<string> _completed = new HashSet<string>();

        public int CompletedCount => _completed.Count;
        public int TotalCount => Quests.Count;

        public QuestSystem()
        {
            Quests.Add(new QuestDefinition
            {
                Id = "gather_starter",
                Title = "🌿 初次採集旅居物資",
                ObjectiveHint = "按 [E] 下車，靠近木堆／岩石／漿果叢按 [F] 採集 3 次",
                TargetCount = 3,
                RewardDesc = "木×4・石×3・纖維×3",
                GrantReward = gm =>
                {
                    gm.Inventory.Add(ItemId.Wood, 4);
                    gm.Inventory.Add(ItemId.Stone, 3);
                    gm.Inventory.Add(ItemId.Fiber, 3);
                }
            });

            Quests.Add(new QuestDefinition
            {
                Id = "interior_home",
                Title = "🛋️ 佈置溫馨車內小窩",
                ObjectiveHint = "按 [B] 開啟車內裝潢，擺放 2 件家具（建議床鋪＋流理台）",
                TargetCount = 2,
                RewardDesc = "木×4・野漿果×4・晶礦×2",
                GrantReward = gm =>
                {
                    gm.Inventory.Add(ItemId.Wood, 4);
                    gm.Inventory.Add(ItemId.Berry, 4);
                    gm.Inventory.Add(ItemId.Quartz, 2);
                }
            });

            Quests.Add(new QuestDefinition
            {
                Id = "cook_cozy_meal",
                Title = "🍲 暖胃露營料理",
                ObjectiveHint = "車內擺放【2 迷你流理台爐】後，按 [K] 或 [G] 料理 1 次",
                TargetCount = 1,
                RewardDesc = "補電 +40%・金屬×3・晶礦×2",
                GrantReward = gm =>
                {
                    gm.Van.AddBattery(40f);
                    gm.Inventory.Add(ItemId.Scrap, 3);
                    gm.Inventory.Add(ItemId.Quartz, 2);
                }
            });

            Quests.Add(new QuestDefinition
            {
                Id = "van_gear_up",
                Title = "🔧 改裝露營車外觀配件",
                ObjectiveHint = "按 [U] 開啟改裝工坊，展開遮陽棚或加裝車頂太陽能板",
                TargetCount = 1,
                RewardDesc = "木×5・石×5・纖維×4",
                GrantReward = gm =>
                {
                    gm.Inventory.Add(ItemId.Wood, 5);
                    gm.Inventory.Add(ItemId.Stone, 5);
                    gm.Inventory.Add(ItemId.Fiber, 4);
                }
            });

            Quests.Add(new QuestDefinition
            {
                Id = "unlock_lake",
                Title = "💧 探索翠湖松林",
                ObjectiveHint = "沿羅盤前往東北路障，按 [F] 修復解鎖「翠湖松林」",
                TargetCount = 1,
                RewardDesc = "晶礦×4・金屬×3・野漿果×4",
                GrantReward = gm =>
                {
                    gm.Inventory.Add(ItemId.Quartz, 4);
                    gm.Inventory.Add(ItemId.Scrap, 3);
                    gm.Inventory.Add(ItemId.Berry, 4);
                }
            });

            Quests.Add(new QuestDefinition
            {
                Id = "camp_rest",
                Title = "✨ 星空下的好眠",
                ObjectiveHint = "車內擺放【1 溫暖木床鋪】後，按 [H] 休息到清晨 1 次",
                TargetCount = 1,
                RewardDesc = "木×5・纖維×5・電量補滿",
                GrantReward = gm =>
                {
                    gm.Inventory.Add(ItemId.Wood, 5);
                    gm.Inventory.Add(ItemId.Fiber, 5);
                    gm.Van.AddBattery(gm.Van.MaxBattery);
                }
            });

            Quests.Add(new QuestDefinition
            {
                Id = "unlock_ridge",
                Title = "🌀 征服琥珀高原風車",
                ObjectiveHint = "沿羅盤前往西北路障，修復解鎖「琥珀高原」",
                TargetCount = 1,
                RewardDesc = "全資源×6・旅居達人成就",
                GrantReward = gm =>
                {
                    gm.Inventory.Add(ItemId.Wood, 6);
                    gm.Inventory.Add(ItemId.Stone, 6);
                    gm.Inventory.Add(ItemId.Berry, 6);
                    gm.Inventory.Add(ItemId.Fiber, 6);
                    gm.Inventory.Add(ItemId.Quartz, 6);
                    gm.Inventory.Add(ItemId.Scrap, 6);
                }
            });

            Quests.Add(new QuestDefinition
            {
                Id = "scenic_overlooks",
                Title = "📸 收集絕景觀景明信片",
                ObjectiveHint = "探索四大生態區，找到發光望遠鏡按 [F] 打卡 3 處絕景觀景點",
                TargetCount = 3,
                RewardDesc = "全資源×8・雲端旅居攝影師",
                GrantReward = gm =>
                {
                    gm.Inventory.Add(ItemId.Wood, 8);
                    gm.Inventory.Add(ItemId.Stone, 8);
                    gm.Inventory.Add(ItemId.Berry, 8);
                    gm.Inventory.Add(ItemId.Fiber, 8);
                    gm.Inventory.Add(ItemId.Quartz, 8);
                    gm.Inventory.Add(ItemId.Scrap, 8);
                }
            });
        }

        public void Reset()
        {
            _progress.Clear();
            _completed.Clear();
        }

        public int GetProgress(string id) => _progress.TryGetValue(id, out int v) ? v : 0;
        public bool IsCompleted(string id) => _completed.Contains(id);

        public QuestDefinition GetActiveQuest()
        {
            for (int i = 0; i < Quests.Count; i++)
            {
                if (!_completed.Contains(Quests[i].Id)) return Quests[i];
            }
            return null;
        }

        public void NotifyGathered(CozyGameManager gm) => AddProgress("gather_starter", 1, gm);
        public void NotifyInteriorPlaced(int totalPlaced, CozyGameManager gm) => SetProgress("interior_home", totalPlaced, gm);
        public void NotifyCooked(CozyGameManager gm) => AddProgress("cook_cozy_meal", 1, gm);
        public void NotifyExteriorGearInstalled(bool hasAwning, bool hasRoofSolar, CozyGameManager gm)
        {
            if (hasAwning || hasRoofSolar) SetProgress("van_gear_up", 1, gm);
        }
        public void NotifyCampRested(CozyGameManager gm) => AddProgress("camp_rest", 1, gm);
        public void NotifyRegionUnlocked(RegionId region, CozyGameManager gm)
        {
            if (region == RegionId.EmeraldLake) SetProgress("unlock_lake", 1, gm);
            else if (region == RegionId.AmberRidge) SetProgress("unlock_ridge", 1, gm);
        }
        public void NotifyOverlookDiscovered(int totalDiscovered, CozyGameManager gm) => SetProgress("scenic_overlooks", totalDiscovered, gm);

        private void AddProgress(string id, int delta, CozyGameManager gm)
        {
            if (_completed.Contains(id)) return;
            SetProgress(id, GetProgress(id) + delta, gm);
        }

        private void SetProgress(string id, int value, CozyGameManager gm)
        {
            if (_completed.Contains(id)) return;
            var q = FindQuest(id);
            if (q == null) return;

            int clamped = Mathf.Clamp(value, 0, q.TargetCount);
            _progress[id] = clamped;

            if (clamped >= q.TargetCount)
            {
                _completed.Add(id);
                if (gm != null)
                {
                    q.GrantReward?.Invoke(gm);
                    CozyAudio.Instance?.PlayHarvest();
                    gm.ShowToast($"🎉 任務完成：【{q.Title}】獎勵：{q.RewardDesc}", new Color(0.95f, 0.72f, 0.18f));
                    gm.SaveGame(true);
                }
            }
        }

        private QuestDefinition FindQuest(string id)
        {
            for (int i = 0; i < Quests.Count; i++)
            {
                if (Quests[i].Id == id) return Quests[i];
            }
            return null;
        }

        public List<SavedQuestProgress> ExportProgress()
        {
            var list = new List<SavedQuestProgress>();
            for (int i = 0; i < Quests.Count; i++)
            {
                string id = Quests[i].Id;
                int p = GetProgress(id);
                bool done = IsCompleted(id);
                if (p > 0 || done)
                {
                    list.Add(new SavedQuestProgress { id = id, progress = p, completed = done });
                }
            }
            return list;
        }

        public void ImportProgress(List<SavedQuestProgress> saved)
        {
            Reset();
            if (saved == null) return;
            for (int i = 0; i < saved.Count; i++)
            {
                var s = saved[i];
                if (s == null || string.IsNullOrEmpty(s.id)) continue;
                _progress[s.id] = s.progress;
                if (s.completed) _completed.Add(s.id);
            }
        }
    }
}
