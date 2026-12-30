using UnityEngine;
using MotoVlogBeta.Core;
using MotoVlogBeta.Vehicles;

namespace MotoVlogBeta.Player
{
    public class MobileInputController : MonoBehaviour
    {
        public MotorcyclePhysics targetBike;

        [Header("Touch Controls")]
        public TouchHoldButton btnLeft;
        public TouchHoldButton btnRight;
        public TouchHoldButton btnThrottle;
        public TouchHoldButton btnBrake;
        public TouchHoldButton btnEmpinar;
        public TouchHoldButton btnCorteDeGiro;
        public VirtualSteeringWheel steeringWheel;

        public GameObject arrowsGroup;
        public GameObject wheelGroup;

        private void Start()
        {
            RefreshControlSchemeVisibility();
            if (GameManager.Instance != null)
                GameManager.Instance.OnSettingsChanged += RefreshControlSchemeVisibility;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnSettingsChanged -= RefreshControlSchemeVisibility;
        }

        public void RefreshControlSchemeVisibility()
        {
            var scheme = GameManager.Instance != null ? GameManager.Instance.Settings.controlScheme : ControlScheme.Setas;
            if (arrowsGroup != null) arrowsGroup.SetActive(scheme == ControlScheme.Setas);
            if (wheelGroup != null) wheelGroup.SetActive(scheme == ControlScheme.VolanteVirtual);
        }

        private void Update()
        {
            if (targetBike == null) return;

            var settings = GameManager.Instance != null ? GameManager.Instance.Settings : null;
            float sens = settings != null ? settings.steeringSensitivity : 1.0f;
            var scheme = settings != null ? settings.controlScheme : ControlScheme.Setas;

            // 1. Steering (Touch scheme + Keyboard fallback)
            float steer = Input.GetAxis("Horizontal");
            if (scheme == ControlScheme.Setas)
            {
                if (btnLeft != null && btnLeft.IsPressed) steer -= 1f;
                if (btnRight != null && btnRight.IsPressed) steer += 1f;
            }
            else if (scheme == ControlScheme.VolanteVirtual && steeringWheel != null)
            {
                if (Mathf.Abs(steeringWheel.SteerOutput) > 0.02f)
                    steer = steeringWheel.SteerOutput;
            }
            else if (scheme == ControlScheme.Inclinometro)
            {
                float tilt = Input.acceleration.x * 2.2f;
                if (Mathf.Abs(tilt) > 0.05f) steer = tilt;
            }
            targetBike.SteerInput = Mathf.Clamp(steer * sens, -1f, 1f);

            // 2. Throttle & Brake
            float throttle = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f;
            if (btnThrottle != null && btnThrottle.IsPressed) throttle = 1f;
            targetBike.ThrottleInput = throttle;

            float brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f;
            if (btnBrake != null && btnBrake.IsPressed) brake = 1f;
            targetBike.BrakeInput = brake;

            // 3. Empinar (100% independent of Throttle!)
            bool wheelie = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.E);
            if (btnEmpinar != null && btnEmpinar.IsPressed) wheelie = true;
            targetBike.WheelieButtonHeld = wheelie;

            // 4. Corte de Giro (Rev Limiter)
            bool corte = Input.GetKey(KeyCode.R) || Input.GetKey(KeyCode.Q);
            if (btnCorteDeGiro != null && btnCorteDeGiro.IsPressed) corte = true;
            targetBike.CorteDeGiroHeld = corte;
        }
    }
}
