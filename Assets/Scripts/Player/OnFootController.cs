using UnityEngine;

namespace CozyCamper
{
    /// <summary>
    /// Third-person cozy explorer controller with smooth acceleration, sprint (Shift), jump (Space),
    /// terrain height conformance, camper van collision avoidance, and unified interaction detection.
    /// </summary>
    public class OnFootController : MonoBehaviour
    {
        public float walkSpeed = 6.8f;
        public float sprintMultiplier = 1.48f;
        public float acceleration = 24f;
        public float jumpForce = 6.8f;
        public float gravity = 19f;

        public IInteractable CurrentInteractable { get; private set; }
        public bool IsNearVan { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsGrounded => _verticalOffset <= 0.001f;

        private Transform _visualRoot;
        private Transform _leftArm;
        private Transform _rightArm;
        private Vector3 _planarVelocity;
        private float _verticalVelocity;
        private float _verticalOffset;
        private float _bobPhase;

        public void Init()
        {
            _visualRoot = new GameObject("ExplorerVisual").transform;
            _visualRoot.SetParent(transform, false);

            var coat = CozyVisuals.GetMat("exp_coat", new Color(0.94f, 0.72f, 0.24f), 0.25f);
            var pants = CozyVisuals.GetMat("exp_pants", new Color(0.24f, 0.34f, 0.46f), 0.2f);
            var skin = CozyVisuals.GetMat("exp_skin", new Color(0.96f, 0.82f, 0.70f), 0.2f);
            var hat = CozyVisuals.GetMat("exp_hat", new Color(0.56f, 0.38f, 0.22f), 0.2f);
            var pack = CozyVisuals.GetMat("exp_pack", new Color(0.32f, 0.62f, 0.48f), 0.25f);

            CozyVisuals.CreatePart(PrimitiveType.Capsule, "Body", _visualRoot, new Vector3(0f, 0.85f, 0f), new Vector3(0.58f, 0.55f, 0.58f), coat);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "Legs", _visualRoot, new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.32f, 0.42f), pants);
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "Head", _visualRoot, new Vector3(0f, 1.52f, 0f), Vector3.one * 0.48f, skin);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "HatBrim", _visualRoot, new Vector3(0f, 1.72f, 0f), new Vector3(0.74f, 0.05f, 0.74f), hat);
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "HatTop", _visualRoot, new Vector3(0f, 1.82f, 0f), new Vector3(0.44f, 0.24f, 0.44f), hat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "Backpack", _visualRoot, new Vector3(0f, 1.02f, -0.34f), new Vector3(0.48f, 0.62f, 0.28f), pack);

            // Stylized swinging arms for natural walk/sprint feel
            _leftArm = CozyVisuals.CreatePart(PrimitiveType.Capsule, "ArmL", _visualRoot, new Vector3(-0.36f, 0.86f, 0f), new Vector3(0.16f, 0.32f, 0.16f), coat).transform;
            _rightArm = CozyVisuals.CreatePart(PrimitiveType.Capsule, "ArmR", _visualRoot, new Vector3(0.36f, 0.86f, 0f), new Vector3(0.16f, 0.32f, 0.16f), coat).transform;

            gameObject.SetActive(false);
        }

        public void PlaceAt(Vector3 pos, Quaternion rot)
        {
            float y = WorldBuilder.SampleHeight(pos.x, pos.z);
            transform.position = new Vector3(pos.x, y, pos.z);
            transform.rotation = rot;
            _planarVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _verticalOffset = 0f;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            CurrentInteractable = null;
            IsNearVan = false;
            IsSprinting = false;
            _planarVelocity = Vector3.zero;
        }

        public void TickWalking(float dt, Transform camTransform, CamperVanController van)
        {
            float ix = 0f;
            float iz = 0f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) ix += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) ix -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) iz += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) iz -= 1f;

            Vector3 fwd = camTransform != null ? Vector3.ProjectOnPlane(camTransform.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 right = camTransform != null ? Vector3.ProjectOnPlane(camTransform.right, Vector3.up).normalized : Vector3.right;
            Vector3 moveDir = fwd * iz + right * ix;
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            IsSprinting = moveDir.sqrMagnitude > 0.01f && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            float buffMult = (CozyGameManager.Instance != null && CozyGameManager.Instance.CozyBuffTimer > 0f) ? 1.45f : 1f;
            float targetSpeed = walkSpeed * (IsSprinting ? sprintMultiplier : 1f) * buffMult;
            Vector3 targetVel = moveDir * targetSpeed;

            _planarVelocity = Vector3.MoveTowards(_planarVelocity, targetVel, acceleration * dt);

            // Jump physics
            if (IsGrounded && Input.GetKeyDown(KeyCode.Space))
            {
                _verticalVelocity = jumpForce;
            }
            if (!IsGrounded || _verticalVelocity > 0f)
            {
                _verticalVelocity -= gravity * dt;
                _verticalOffset += _verticalVelocity * dt;
                if (_verticalOffset <= 0f)
                {
                    _verticalOffset = 0f;
                    _verticalVelocity = 0f;
                }
            }

            // Planar position update + world boundary, lake & camper van collision avoidance
            Vector3 next = transform.position + _planarVelocity * dt;
            Vector2 p2 = new Vector2(next.x, next.z);
            if (p2.magnitude > WorldBuilder.WorldRadius) p2 = p2.normalized * WorldBuilder.WorldRadius;

            Vector2 pond = new Vector2(42f, 32f);
            if (Vector2.Distance(p2, pond) < 13.5f) p2 = pond + (p2 - pond).normalized * 13.5f;

            if (van != null)
            {
                Vector3 localToVan = van.transform.InverseTransformPoint(new Vector3(p2.x, van.transform.position.y, p2.y));
                const float halfW = 1.65f;
                const float halfL = 2.95f;
                if (Mathf.Abs(localToVan.x) < halfW && Mathf.Abs(localToVan.z) < halfL)
                {
                    float pushX = halfW - Mathf.Abs(localToVan.x);
                    float pushZ = halfL - Mathf.Abs(localToVan.z);
                    if (pushX < pushZ) localToVan.x = Mathf.Sign(localToVan.x == 0f ? 1f : localToVan.x) * halfW;
                    else localToVan.z = Mathf.Sign(localToVan.z == 0f ? 1f : localToVan.z) * halfL;
                    Vector3 pushed = van.transform.TransformPoint(localToVan);
                    p2 = new Vector2(pushed.x, pushed.z);
                }
            }

            float groundY = WorldBuilder.SampleHeight(p2.x, p2.y);
            transform.position = new Vector3(p2.x, groundY + _verticalOffset, p2.y);

            // Facing & cozy walk/sprint animation
            float spd = _planarVelocity.magnitude;
            if (spd > 0.25f)
            {
                Quaternion targetRot = Quaternion.LookRotation(_planarVelocity.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-14f * dt));

                if (IsGrounded)
                {
                    _bobPhase += dt * (IsSprinting ? 15f : 11f);
                    _visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_bobPhase)) * 0.11f, 0f);
                    float swing = Mathf.Sin(_bobPhase) * (IsSprinting ? 32f : 20f);
                    if (_leftArm != null) _leftArm.localEulerAngles = new Vector3(swing, 0f, 0f);
                    if (_rightArm != null) _rightArm.localEulerAngles = new Vector3(-swing, 0f, 0f);
                }
            }
            else
            {
                _visualRoot.localPosition = Vector3.Lerp(_visualRoot.localPosition, Vector3.zero, 10f * dt);
                if (_leftArm != null) _leftArm.localRotation = Quaternion.Slerp(_leftArm.localRotation, Quaternion.identity, 10f * dt);
                if (_rightArm != null) _rightArm.localRotation = Quaternion.Slerp(_rightArm.localRotation, Quaternion.identity, 10f * dt);
            }

            // Unified IInteractable detection (van door, gatherable nodes, future workbenches/gates)
            IsNearVan = van != null && Vector3.Distance(transform.position, van.transform.position) < 6.0f;
            CurrentInteractable = InteractionRegistry.FindNearest(transform.position, 4.2f);

            if (CurrentInteractable != null && (Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(0)))
            {
                CurrentInteractable.Interact(gameObject);
            }
        }
    }
}
