using UnityEngine;
using MotoVlogBeta.Vehicles;

namespace MotoVlogBeta.Player
{
    public class RiderPoseController : MonoBehaviour
    {
        public MotorcyclePhysics bike;
        public Transform pelvis;
        public Transform spine;
        public Transform head;
        public Transform thighL;
        public Transform shinL;
        public Transform upperArmL;
        public Transform upperArmR;

        private Quaternion _pelvisBase;
        private Quaternion _spineBase;
        private Quaternion _headBase;
        private Quaternion _thighLBase;
        private Quaternion _shinLBase;
        private Quaternion _armLBase;
        private Quaternion _armRBase;
        private bool _bound;

        private void Start()
        {
            TryBind();
        }

        public void TryBind()
        {
            if (bike == null) bike = GetComponentInParent<MotorcyclePhysics>();
            pelvis = FindDeep(transform, "Pelvis");
            spine = FindDeep(transform, "Spine");
            head = FindDeep(transform, "Head");
            thighL = FindDeep(transform, "Thigh_L");
            shinL = FindDeep(transform, "Shin_L");
            upperArmL = FindDeep(transform, "UpperArm_L");
            upperArmR = FindDeep(transform, "UpperArm_R");

            if (pelvis) _pelvisBase = pelvis.localRotation;
            if (spine) _spineBase = spine.localRotation;
            if (head) _headBase = head.localRotation;
            if (thighL) _thighLBase = thighL.localRotation;
            if (shinL) _shinLBase = shinL.localRotation;
            if (upperArmL) _armLBase = upperArmL.localRotation;
            if (upperArmR) _armRBase = upperArmR.localRotation;
            _bound = pelvis != null || spine != null;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var f = FindDeep(root.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        private void LateUpdate()
        {
            if (!_bound || bike == null) return;

            float dt = Time.deltaTime * 8f;
            float lean = bike.LeanAngleDeg;
            float speed = bike.SpeedKmh;
            float wheelie = bike.WheeliePitchDeg;

            // High-speed aerodynamic tuck, counter-lean on wheelie
            float tuckAngle = Mathf.Clamp01((speed - 75f) / 140f) * 22f - Mathf.Clamp01(wheelie / 45f) * 24f;

            if (pelvis != null)
            {
                pelvis.localRotation = Quaternion.Slerp(pelvis.localRotation, _pelvisBase * Quaternion.Euler(0f, 0f, lean * 0.25f), dt);
            }
            if (spine != null)
            {
                spine.localRotation = Quaternion.Slerp(spine.localRotation, _spineBase * Quaternion.Euler(tuckAngle, 0f, lean * 0.35f), dt);
            }
            if (head != null)
            {
                float lookYaw = bike.SteerInput * 18f;
                head.localRotation = Quaternion.Slerp(head.localRotation, _headBase * Quaternion.Euler(-tuckAngle * 0.6f, lookYaw, -lean * 0.3f), dt);
            }

            // Left leg drops to asphalt when stopped or crawling (< 6 km/h)
            float stopBlend = 1f - Mathf.Clamp01((speed - 2f) / 6f);
            if (thighL != null)
            {
                thighL.localRotation = Quaternion.Slerp(thighL.localRotation, _thighLBase * Quaternion.Euler(stopBlend * 22f, 0f, stopBlend * -18f), dt);
            }
            if (shinL != null)
            {
                shinL.localRotation = Quaternion.Slerp(shinL.localRotation, _shinLBase * Quaternion.Euler(stopBlend * 32f, 0f, 0f), dt);
            }
        }
    }
}
