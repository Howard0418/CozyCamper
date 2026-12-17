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
        private Transform _torsoPivot;
        private Transform _leftArm;
        private Transform _rightArm;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private Vector3 _planarVelocity;
        private float _verticalVelocity;
        private float _verticalOffset;
        private float _bobPhase;

        public void Init()
        {
            _visualRoot = new GameObject("ExplorerVisual").transform;
            _visualRoot.SetParent(transform, false);

            var coat = CozyVisuals.GetMat("exp_coat", new Color(0.84f, 0.56f, 0.22f), 0.22f);
            var vest = CozyVisuals.GetMat("exp_vest", new Color(0.26f, 0.42f, 0.32f), 0.20f);
            var scarf = CozyVisuals.GetMat("exp_scarf", new Color(0.76f, 0.28f, 0.22f), 0.16f);
            var pants = CozyVisuals.GetMat("exp_pants", new Color(0.24f, 0.30f, 0.38f), 0.18f);
            var boots = CozyVisuals.GetMat("exp_boots", new Color(0.32f, 0.20f, 0.12f), 0.28f);
            var skin = CozyVisuals.GetMat("exp_skin", new Color(0.95f, 0.80f, 0.68f), 0.22f);
            var hair = CozyVisuals.GetMat("exp_hair", new Color(0.24f, 0.17f, 0.12f), 0.18f);
            var eyeMat = CozyVisuals.GetMat("exp_eye", new Color(0.10f, 0.10f, 0.12f), 0.6f);
            var hat = CozyVisuals.GetMat("exp_hat", new Color(0.48f, 0.34f, 0.20f), 0.20f);
            var belt = CozyVisuals.GetMat("exp_belt", new Color(0.22f, 0.14f, 0.08f), 0.30f);
            var brass = CozyVisuals.GetMat("exp_brass", new Color(0.86f, 0.72f, 0.34f), 0.75f, 0.7f);
            var pack = CozyVisuals.GetMat("exp_pack", new Color(0.30f, 0.46f, 0.34f), 0.20f);
            var matRoll = CozyVisuals.GetMat("exp_matroll", new Color(0.86f, 0.82f, 0.70f), 0.16f);
            var lanternGlow = CozyVisuals.GetMat("exp_lantern", new Color(1f, 0.86f, 0.45f), 0.3f, 0f, new Color(1f, 0.78f, 0.32f), 2.2f);

            // Articulated Legs + Hiking Boots (pivoted at hip y = 0.64)
            _leftLeg = BuildLegPivot("LegL", new Vector3(-0.14f, 0.64f, 0f), pants, boots);
            _rightLeg = BuildLegPivot("LegR", new Vector3(0.14f, 0.64f, 0f), pants, boots);

            // Upper torso pivot (leans forward subtly when sprinting)
            _torsoPivot = new GameObject("TorsoPivot").transform;
            _torsoPivot.SetParent(_visualRoot, false);
            _torsoPivot.localPosition = new Vector3(0f, 0.64f, 0f);

            // Layered hiking jacket + forest-green vest + leather belt & brass buckle
            CozyVisuals.CreatePart(PrimitiveType.Capsule, "TorsoCoat", _torsoPivot, new Vector3(0f, 0.34f, 0f), new Vector3(0.46f, 0.36f, 0.34f), coat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "HikingVest", _torsoPivot, new Vector3(0f, 0.34f, 0.02f), new Vector3(0.44f, 0.46f, 0.34f), vest);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "Belt", _torsoPivot, new Vector3(0f, 0.08f, 0f), new Vector3(0.46f, 0.08f, 0.36f), belt);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "Buckle", _torsoPivot, new Vector3(0f, 0.08f, 0.19f), new Vector3(0.10f, 0.08f, 0.03f), brass);

            // Cozy red-terracotta neck scarf + trailing tail
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "ScarfNeck", _torsoPivot, new Vector3(0f, 0.62f, 0f), new Vector3(0.32f, 0.07f, 0.32f), scarf);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "ScarfTail", _torsoPivot, new Vector3(0.10f, 0.48f, 0.18f), new Vector3(0.10f, 0.24f, 0.04f), scarf, new Vector3(0f, 0f, -10f));

            // Head, Hair, Eyes & Wide-Brim Explorer Hat with leather band
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "Head", _torsoPivot, new Vector3(0f, 0.84f, 0f), new Vector3(0.38f, 0.40f, 0.38f), skin);
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "HairBack", _torsoPivot, new Vector3(0f, 0.86f, -0.05f), new Vector3(0.40f, 0.38f, 0.38f), hair);
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "EyeL", _torsoPivot, new Vector3(-0.08f, 0.86f, 0.17f), Vector3.one * 0.045f, eyeMat);
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "EyeR", _torsoPivot, new Vector3(0.08f, 0.86f, 0.17f), Vector3.one * 0.045f, eyeMat);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "HatBrim", _torsoPivot, new Vector3(0f, 1.02f, 0f), new Vector3(0.68f, 0.035f, 0.68f), hat);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "HatBand", _torsoPivot, new Vector3(0f, 1.06f, 0f), new Vector3(0.41f, 0.045f, 0.41f), belt);
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "HatCrown", _torsoPivot, new Vector3(0f, 1.12f, 0f), new Vector3(0.40f, 0.22f, 0.40f), hat);

            // Detailed Camper Backpack + Rolled Sleeping Mat + Side Water Bottle + Mini Glowing Lantern
            CozyVisuals.CreatePart(PrimitiveType.Cube, "BackpackMain", _torsoPivot, new Vector3(0f, 0.36f, -0.27f), new Vector3(0.40f, 0.52f, 0.22f), pack);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "BackpackPocket", _torsoPivot, new Vector3(0f, 0.24f, -0.39f), new Vector3(0.30f, 0.22f, 0.06f), belt);
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "SleepingMatRoll", _torsoPivot, new Vector3(0f, 0.67f, -0.27f), new Vector3(0.15f, 0.24f, 0.15f), matRoll, new Vector3(0f, 0f, 90f));
            CozyVisuals.CreatePart(PrimitiveType.Cylinder, "WaterBottle", _torsoPivot, new Vector3(-0.23f, 0.26f, -0.27f), new Vector3(0.08f, 0.13f, 0.08f), brass);
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "PackLantern", _torsoPivot, new Vector3(0.22f, 0.16f, -0.34f), Vector3.one * 0.11f, lanternGlow);

            // Articulated Arms + Hands (pivoted at shoulder y = 0.54)
            _leftArm = BuildArmPivot("ArmL", new Vector3(-0.30f, 0.54f, 0f), coat, skin);
            _rightArm = BuildArmPivot("ArmR", new Vector3(0.30f, 0.54f, 0f), coat, skin);

            gameObject.SetActive(false);
        }

        private Transform BuildLegPivot(string name, Vector3 hipPos, Material pantsMat, Material bootMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(_visualRoot, false);
            pivot.localPosition = hipPos;
            CozyVisuals.CreatePart(PrimitiveType.Capsule, "ThighCalf", pivot, new Vector3(0f, -0.28f, 0f), new Vector3(0.16f, 0.28f, 0.16f), pantsMat);
            CozyVisuals.CreatePart(PrimitiveType.Cube, "Boot", pivot, new Vector3(0f, -0.56f, 0.05f), new Vector3(0.17f, 0.14f, 0.28f), bootMat);
            return pivot;
        }

        private Transform BuildArmPivot(string name, Vector3 shoulderPos, Material sleeveMat, Material skinMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(_torsoPivot, false);
            pivot.localPosition = shoulderPos;
            CozyVisuals.CreatePart(PrimitiveType.Capsule, "Sleeve", pivot, new Vector3(0f, -0.22f, 0f), new Vector3(0.13f, 0.24f, 0.13f), sleeveMat);
            CozyVisuals.CreatePart(PrimitiveType.Sphere, "Hand", pivot, new Vector3(0f, -0.46f, 0f), Vector3.one * 0.12f, skinMat);
            return pivot;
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
                    _bobPhase += dt * (IsSprinting ? 14f : 10f);
                    _visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_bobPhase)) * 0.08f, 0f);
                    float swing = Mathf.Sin(_bobPhase) * (IsSprinting ? 38f : 24f);
                    if (_leftArm != null) _leftArm.localEulerAngles = new Vector3(swing, 0f, 0f);
                    if (_rightArm != null) _rightArm.localEulerAngles = new Vector3(-swing, 0f, 0f);
                    if (_leftLeg != null) _leftLeg.localEulerAngles = new Vector3(-swing * 1.1f, 0f, 0f);
                    if (_rightLeg != null) _rightLeg.localEulerAngles = new Vector3(swing * 1.1f, 0f, 0f);
                    if (_torsoPivot != null) _torsoPivot.localRotation = Quaternion.Slerp(_torsoPivot.localRotation, Quaternion.Euler(IsSprinting ? 12f : 4f, 0f, 0f), 10f * dt);
                }
            }
            else
            {
                _visualRoot.localPosition = Vector3.Lerp(_visualRoot.localPosition, Vector3.zero, 10f * dt);
                if (_leftArm != null) _leftArm.localRotation = Quaternion.Slerp(_leftArm.localRotation, Quaternion.identity, 10f * dt);
                if (_rightArm != null) _rightArm.localRotation = Quaternion.Slerp(_rightArm.localRotation, Quaternion.identity, 10f * dt);
                if (_leftLeg != null) _leftLeg.localRotation = Quaternion.Slerp(_leftLeg.localRotation, Quaternion.identity, 10f * dt);
                if (_rightLeg != null) _rightLeg.localRotation = Quaternion.Slerp(_rightLeg.localRotation, Quaternion.identity, 10f * dt);
                if (_torsoPivot != null) _torsoPivot.localRotation = Quaternion.Slerp(_torsoPivot.localRotation, Quaternion.identity, 10f * dt);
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
