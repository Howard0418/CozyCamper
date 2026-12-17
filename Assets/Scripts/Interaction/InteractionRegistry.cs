using System.Collections.Generic;
using UnityEngine;

namespace CozyCamper
{
    /// <summary>
    /// Central lightweight registry of all active IInteractable objects in the world.
    /// </summary>
    public static class InteractionRegistry
    {
        private static readonly List<IInteractable> Active = new List<IInteractable>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Active.Clear();
        }

        public static void Register(IInteractable target)
        {
            if (target != null && !Active.Contains(target)) Active.Add(target);
        }

        public static void Unregister(IInteractable target)
        {
            if (target != null) Active.Remove(target);
        }

        public static IInteractable FindNearest(Vector3 from, float maxRange)
        {
            IInteractable best = null;
            float bestSq = maxRange * maxRange;

            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var item = Active[i];
                if (item == null || (item is Object unityObj && unityObj == null))
                {
                    Active.RemoveAt(i);
                    continue;
                }
                if (!item.CanInteract) continue;

                float sq = (item.InteractionPosition - from).sqrMagnitude;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = item;
                }
            }
            return best;
        }
    }
}
