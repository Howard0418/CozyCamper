using UnityEngine;

namespace CozyCamper
{
    /// <summary>
    /// Interactable camper van door attached to the vehicle so the explorer can board via unified IInteractable.
    /// </summary>
    public class VanDoorInteractable : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "[E / F] 上車駕駛露營車   |   [B] 露營車內裝潢";
        public bool CanInteract => CozyGameManager.Instance != null && CozyGameManager.Instance.Mode == PlayMode.OnFoot;
        public Vector3 InteractionPosition => transform.position;

        private void OnEnable()
        {
            InteractionRegistry.Register(this);
        }

        private void OnDisable()
        {
            InteractionRegistry.Unregister(this);
        }

        public void Interact(GameObject interactor)
        {
            CozyGameManager.Instance?.EnterVanFromOnFoot();
        }
    }
}
