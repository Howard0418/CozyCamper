using UnityEngine;

namespace CozyCamper
{
    /// <summary>
    /// Unified interaction contract for doors, gatherable nodes, campfires, workbenches, and region gates.
    /// </summary>
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        bool CanInteract { get; }
        Vector3 InteractionPosition { get; }
        void Interact(GameObject interactor);
    }
}
