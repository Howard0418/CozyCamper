using UnityEngine;

namespace CozyCamper
{
    /// <summary>
    /// Smooth third-person orbit camera for OnFoot exploration, Driving chase view, and Roof Building inspection.
    /// Includes scroll zoom, right-mouse / Q-C orbit, and terrain height anti-clipping.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("On-Foot Orbit")]
        public float onFootDistance = 8.5f;
        public float minDistance = 5.0f;
        public float maxDistance = 14.5f;
        public float mouseSensitivity = 2.6f;
        public float keyOrbitSpeed = 85f;
        public float minPitch = 12f;
        public float maxPitch = 62f;

        private float _yaw = 15f;
        private float _pitch = 26f;
        private float _buildYaw = 35f;
        private float _buildPitch = 40f;
        private float _buildDist = 8.6f;
        private bool _insideCabinFP;
        private bool _drivingCockpitFP;
        private float _fpYawOffset;
        private float _fpPitch = 8f;

        public void SyncYawFromTransform(Transform target)
        {
            if (target != null) _yaw = target.eulerAngles.y;
        }

        public void TickCamera(float dt, PlayMode mode, CamperVanController van, OnFootController explorer)
        {
            if (van == null) return;

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            bool rmb = Input.GetMouseButton(1);
            float mx = rmb ? Input.GetAxis("Mouse X") * mouseSensitivity : 0f;
            float my = rmb ? Input.GetAxis("Mouse Y") * mouseSensitivity : 0f;

            float keyTurn = 0f;
            if (Input.GetKey(KeyCode.Q)) keyTurn -= keyOrbitSpeed * dt;
            if (Input.GetKey(KeyCode.C)) keyTurn += keyOrbitSpeed * dt;

            Vector3 desiredPos;
            Vector3 lookTarget;

            if (mode == PlayMode.OnFoot && explorer != null)
            {
                van.SetCockpitDrivingMode(false);
                _yaw += mx * 1.4f + keyTurn;
                _pitch = Mathf.Clamp(_pitch - my * 1.2f, minPitch, maxPitch);
                onFootDistance = Mathf.Clamp(onFootDistance - scroll * 5.5f, minDistance, maxDistance);

                Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
                lookTarget = explorer.transform.position + Vector3.up * 1.45f;
                desiredPos = lookTarget + rot * (Vector3.back * onFootDistance);
            }
            else if (mode == PlayMode.RoofBuilding)
            {
                if (Input.GetKeyDown(KeyCode.V))
                {
                    _insideCabinFP = !_insideCabinFP;
                    _fpYawOffset = 0f;
                    _fpPitch = 8f;
                    CozyGameManager.Instance?.ShowToast(_insideCabinFP ? "👁 已切換：走入車內第一人稱視角（右鍵／Q-C 環顧，V 返回俯視）" : "👁 已切換：車內裝潢俯視角（按 V 走進車內看風景）", new Color(0.28f, 0.68f, 0.82f));
                }

                Vector3 focus = van.InteriorFloorOrigin != null ? van.InteriorFloorOrigin.position : van.transform.position + Vector3.up * 0.8f;
                if (_insideCabinFP)
                {
                    // Walk-in first-person cabin view standing at rear doorway looking through the sunlit cabin & windows!
                    _fpYawOffset = Mathf.Clamp(_fpYawOffset + mx * 1.4f + keyTurn, -75f, 75f);
                    _fpPitch = Mathf.Clamp(_fpPitch - my * 1.1f, -24f, 32f);
                    desiredPos = focus + van.transform.TransformDirection(new Vector3(0.05f, 1.08f, -1.35f));
                    Quaternion lookRot = van.transform.rotation * Quaternion.Euler(_fpPitch, _fpYawOffset, 0f);
                    lookTarget = desiredPos + lookRot * (Vector3.forward * 3.5f);
                }
                else
                {
                    // Dollhouse cutaway orbit camera zoomed nicely into the camper van interior!
                    _buildYaw += mx * 1.4f + keyTurn;
                    _buildPitch = Mathf.Clamp(_buildPitch - my * 1.1f, 28f, 72f);
                    _buildDist = Mathf.Clamp(_buildDist - scroll * 4.0f, 4.2f, 9.5f);

                    Quaternion rot = Quaternion.Euler(_buildPitch, _buildYaw, 0f);
                    lookTarget = focus + Vector3.up * 0.35f;
                    desiredPos = lookTarget + rot * (Vector3.back * Mathf.Min(_buildDist, 6.2f));
                }
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.V))
                {
                    _drivingCockpitFP = !_drivingCockpitFP;
                    _fpYawOffset = 0f;
                    CozyGameManager.Instance?.ShowToast(_drivingCockpitFP ? "🚗 已切換：第一人稱駕駛座視角（按 V 切回車外視角）" : "🚗 已切換：第三人稱追隨視角（按 V 進入駕駛座）", new Color(0.24f, 0.68f, 0.86f));
                }

                van.SetCockpitDrivingMode(_drivingCockpitFP);

                if (_drivingCockpitFP)
                {
                    // Immersive Outbound-style first-person driver cockpit view behind wooden dash & steering wheel!
                    if (rmb) _fpYawOffset = Mathf.Clamp(_fpYawOffset + mx * 1.3f, -55f, 55f);
                    else _fpYawOffset = Mathf.Lerp(_fpYawOffset, 0f, 1f - Mathf.Exp(-5f * dt));

                    desiredPos = van.transform.TransformPoint(new Vector3(-0.42f, 1.56f, 0.92f));
                    Quaternion lookRot = van.transform.rotation * Quaternion.Euler(4f, _fpYawOffset, 0f);
                    lookTarget = desiredPos + lookRot * (Vector3.forward * 14f);
                    transform.position = desiredPos;
                    transform.LookAt(lookTarget);
                    return;
                }

                // Driving chase camera with subtle speed zoom & optional right-mouse look-around
                float speed01 = Mathf.Clamp01(Mathf.Abs(van.CurrentSpeed) / Mathf.Max(1f, van.maxSpeed));
                float chaseDist = Mathf.Lerp(11.8f, 14.2f, speed01);
                if (rmb)
                {
                    _yaw += mx * 1.3f;
                }
                else
                {
                    float vanYaw = van.transform.eulerAngles.y;
                    _yaw = Mathf.LerpAngle(_yaw, vanYaw, 1f - Mathf.Exp(-4.5f * dt));
                }

                Quaternion rot = Quaternion.Euler(24f, _yaw, 0f);
                lookTarget = van.transform.position + Vector3.up * 2.0f;
                desiredPos = lookTarget + rot * (Vector3.back * chaseDist);
            }

            // Terrain anti-clipping so camera never goes underground on hills
            float minGroundY = WorldBuilder.SampleHeight(desiredPos.x, desiredPos.z) + 0.9f;
            if (desiredPos.y < minGroundY) desiredPos.y = minGroundY;

            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-8.5f * dt));
            transform.LookAt(lookTarget);
        }
    }
}
