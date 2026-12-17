using System;
using UnityEngine;

namespace CozyCamper
{
    /// <summary>
    /// Lightweight static event bus for decoupled communication between gameplay, UI, and audio systems.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<PlayMode> OnPlayModeChanged;
        public static event Action<ItemId, int> OnItemChanged;
        public static event Action<string, Color> OnToastRequested;
        public static event Action<string> OnRegionUnlocked;
        public static event Action<TimeOfDayPreset> OnTimePresetChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearAll()
        {
            OnPlayModeChanged = null;
            OnItemChanged = null;
            OnToastRequested = null;
            OnRegionUnlocked = null;
            OnTimePresetChanged = null;
        }

        public static void RaisePlayModeChanged(PlayMode mode) => OnPlayModeChanged?.Invoke(mode);
        public static void RaiseItemChanged(ItemId item, int delta) => OnItemChanged?.Invoke(item, delta);
        public static void RaiseToast(string message, Color color) => OnToastRequested?.Invoke(message, color);
        public static void RaiseRegionUnlocked(string regionId) => OnRegionUnlocked?.Invoke(regionId);
        public static void RaiseTimePresetChanged(TimeOfDayPreset preset) => OnTimePresetChanged?.Invoke(preset);
    }
}
