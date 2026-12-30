using UnityEngine;
using MotoVlogBeta.Core;

namespace MotoVlogBeta.Vehicles
{
    public class MotorcycleCameraController : MonoBehaviour
    {
        public Transform targetBike;
        public MotorcyclePhysics bikePhysics;
        public Transform firstPersonAnchor;
        public Transform helmetFaceAnchor;

        [Header("Third Person Settings")]
        public float chaseDistance = 3.85f;
        public float chaseHeight = 1.48f;
        public float positionDamping = 11f;
        public float rotationDamping = 9f;
        public float baseFov = 62f;
        public float maxSpeedFov = 78f;

        public CameraViewMode CurrentMode { get; private set; } = CameraViewMode.TerceiraPessoa;

        private Camera _cam;
        private Vector3 _smoothVel;
        private float _wheelieCamLift;
        private float _shakeTimer;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (GameManager.Instance != null)
            {
                CurrentMode = GameManager.Instance.Settings.defaultCamera;
            }
        }

        public void SetTarget(MotorcyclePhysics bike, Transform riderHeadAnchor = null)
        {
            bikePhysics = bike;
            targetBike = bike != null ? bike.transform : null;
            if (targetBike != null)
            {
                firstPersonAnchor = FindChildOrCreate(bike.visualRoot != null ? bike.visualRoot : targetBike, "FirstPersonCamAnchor", new Vector3(0f, 1.18f, 0.24f));
                helmetFaceAnchor = riderHeadAnchor != null
                    ? FindChildOrCreate(riderHeadAnchor, "HelmetCamAnchor", new Vector3(0f, 0.04f, 0.14f))
                    : FindChildOrCreate(bike.visualRoot != null ? bike.visualRoot : targetBike, "HelmetFaceCamAnchor", new Vector3(0f, 1.44f, -0.10f));
            }
        }

        private static Transform FindChildOrCreate(Transform parent, string name, Vector3 localPos)
        {
            if (parent == null) return null;
            var t = parent.Find(name);
            if (t == null)
            {
                var go = new GameObject(name);
                t = go.transform;
                t.SetParent(parent, false);
                t.localPosition = localPos;
                t.localRotation = Quaternion.identity;
            }
            return t;
        }

        public void CycleCameraMode()
        {
            int next = ((int)CurrentMode + 1) % 3;
            SetCameraMode((CameraViewMode)next);
        }

        public void SetCameraMode(CameraViewMode mode)
        {
            CurrentMode = mode;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.Settings.defaultCamera = mode;
            }
        }

        public string GetCameraLabelPtBr()
        {
            switch (CurrentMode)
            {
                case CameraViewMode.PrimeiraPessoa: return "1ª Pessoa (Painel)";
                case CameraViewMode.RostoPiloto: return "Câmera do Capacete";
                default: return "3ª Pessoa";
            }
        }

        public void TriggerImpactShake()
        {
            _shakeTimer = 0.25f;
        }

        private void LateUpdate()
        {
            if (targetBike == null) return;

            float speed = bikePhysics != null ? bikePhysics.SpeedKmh : 0f;
            float wheelieDeg = bikePhysics != null ? bikePhysics.WheeliePitchDeg : 0f;
            float leanDeg = bikePhysics != null ? bikePhysics.LeanAngleDeg : 0f;

            if (_cam != null)
            {
                float targetFov = CurrentMode == CameraViewMode.TerceiraPessoa
                    ? Mathf.Lerp(baseFov, maxSpeedFov, Mathf.Clamp01(speed / 240f))
                    : Mathf.Lerp(baseFov + 8f, maxSpeedFov + 10f, Mathf.Clamp01(speed / 240f));
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 6f);
            }

            if (CurrentMode == CameraViewMode.PrimeiraPessoa && firstPersonAnchor != null)
            {
                transform.position = firstPersonAnchor.position;
                Quaternion look = firstPersonAnchor.rotation * Quaternion.Euler(4f, 0f, -leanDeg * 0.25f);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 22f);
            }
            else if (CurrentMode == CameraViewMode.RostoPiloto && helmetFaceAnchor != null)
            {
                // Realistic MotoVlog helmet cam at rider eye level with micro-vibration & turn look-ahead
                float steerLook = bikePhysics != null ? bikePhysics.SteerInput * 9f : 0f;
                Vector3 microShake = new Vector3(
                    Mathf.Sin(Time.time * 24f) * 0.0025f,
                    Mathf.Cos(Time.time * 31f) * 0.0025f,
                    0f) * Mathf.Clamp01(speed / 90f);
                transform.position = helmetFaceAnchor.position + microShake;
                Quaternion helmetRot = helmetFaceAnchor.rotation * Quaternion.Euler(5f - wheelieDeg * 0.15f, steerLook, -leanDeg * 0.35f);
                transform.rotation = Quaternion.Slerp(transform.rotation, helmetRot, Time.deltaTime * 18f);
            }
            else
            {
                // Third Person dynamic chase camera with obstacle raycast & wheelie framing
                float desiredLift = Mathf.Clamp(wheelieDeg / 45f, 0f, 1f) * 0.45f;
                _wheelieCamLift = Mathf.Lerp(_wheelieCamLift, desiredLift, Time.deltaTime * 5f);

                Vector3 flatFwd = Vector3.ProjectOnPlane(targetBike.forward, Vector3.up).normalized;
                if (flatFwd.sqrMagnitude < 0.01f) flatFwd = targetBike.forward;

                float distBoost = Mathf.Clamp01(speed / 220f) * 0.65f + _wheelieCamLift * 0.4f;
                Vector3 targetFocus = targetBike.position + Vector3.up * (0.95f + _wheelieCamLift * 0.35f);
                Vector3 desiredPos = targetFocus - flatFwd * (chaseDistance + distBoost) + Vector3.up * (chaseHeight - 0.55f + _wheelieCamLift * 0.3f);

                // Keep camera out of walls/buildings
                if (Physics.Linecast(targetFocus, desiredPos, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.collider.transform.IsChildOf(targetBike))
                    {
                        desiredPos = hit.point + hit.normal * 0.28f;
                    }
                }

                transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _smoothVel, 1f / positionDamping);
                Quaternion desiredRot = Quaternion.LookRotation(targetFocus - transform.position, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * rotationDamping);
            }

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                transform.position += Random.insideUnitSphere * 0.045f;
            }
        }
    }
}
