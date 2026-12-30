using System;
using UnityEngine;
using MotoVlogBeta.Core;

namespace MotoVlogBeta.Vehicles
{
    [RequireComponent(typeof(Rigidbody))]
    public class MotorcyclePhysics : MonoBehaviour
    {
        [Header("Specification")]
        public MotorcycleSpec spec;

        [Header("Physics Colliders")]
        public WheelCollider frontWheelCollider;
        public WheelCollider rearWheelCollider;

        [Header("Visual Hierarchy (auto-bound by name if left empty)")]
        public Transform visualRoot;
        public Transform steeringForkUpper;
        public Transform steeringForkLower;
        public Transform rearSwingarm;
        public Transform frontWheelVisual;
        public Transform rearWheelVisual;
        public Transform speedNeedle;
        public Transform exhaustTip;
        public ParticleSystem exhaustFlameFx;
        public ParticleSystem dirtDustFx;
        public ParticleSystem tailScrapeSparksFx;

        // Live input state
        public float ThrottleInput { get; set; }
        public float BrakeInput { get; set; }
        public float SteerInput { get; set; }
        public bool WheelieButtonHeld { get; set; } // Empinar — 100% independent of ThrottleInput!
        public bool CorteDeGiroHeld { get; set; }   // Rev limiter — clutch disengaged, rapid redline cut!

        // Telemetry
        public float SpeedKmh { get; private set; }
        public float NormalizedRpm { get; private set; }
        public float DisplayRpm { get; private set; }
        public int CurrentGear { get; private set; } = 1;
        public float LeanAngleDeg { get; private set; }
        public float WheeliePitchDeg { get; private set; }
        public bool IsWheelieActive { get; private set; }
        public float CurrentWheelieMeters { get; private set; }
        public bool IsOnDirtSurface { get; private set; }
        public bool IsRevLimiterCutting { get; private set; }

        public event Action OnRevLimiterPulse;
        public event Action<float> OnWheelieEnded;
        public event Action OnHardLanding;

        private Rigidbody _rb;
        private Vector3 _forkLowerDefaultLocalPos;
        private Quaternion _swingarmDefaultLocalRot;
        private Quaternion _forkUpperDefaultLocalRot;
        private float _wheelSpinFront;
        private float _wheelSpinRear;
        private float _currentSteerDeg;
        private float _currentLeanDeg;
        private float _wheelieAngle;
        private float _wheelieAngularVel;
        private float _limiterPhase;
        private bool _wasInWheelie;
        private float _airTime;
        private bool _wasFrontGrounded = true;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (spec == null) spec = MotorcycleCatalog.CreateRuntimeSpec(MotorcycleId.Hornet600);
            AutoBindHierarchy();
            ConfigureRigidbodyAndWheels();
        }

        public void Initialize(MotorcycleSpec newSpec)
        {
            spec = newSpec;
            AutoBindHierarchy();
            ConfigureRigidbodyAndWheels();
        }

        private void AutoBindHierarchy()
        {
            if (visualRoot == null)
            {
                foreach (Transform ch in transform)
                {
                    if (ch.name.Contains("Visual") || ch.Find("Chassis_Body") != null)
                    {
                        visualRoot = ch;
                        break;
                    }
                }
                if (visualRoot == null) visualRoot = transform;
            }

            if (steeringForkUpper == null) steeringForkUpper = FindDeepChild(visualRoot, "Steering_Fork_Upper");
            if (steeringForkLower == null) steeringForkLower = FindDeepChild(visualRoot, "Steering_Fork_Lower");
            if (rearSwingarm == null) rearSwingarm = FindDeepChild(visualRoot, "Rear_Swingarm");
            if (frontWheelVisual == null) frontWheelVisual = FindDeepChild(visualRoot, "Wheel_Front");
            if (rearWheelVisual == null) rearWheelVisual = FindDeepChild(visualRoot, "Wheel_Rear");
            if (speedNeedle == null) speedNeedle = FindDeepChild(visualRoot, "SpeedNeedle");
            if (exhaustTip == null) exhaustTip = FindDeepChild(visualRoot, "ExhaustTip");

            if (steeringForkLower != null) _forkLowerDefaultLocalPos = steeringForkLower.localPosition;
            if (rearSwingarm != null) _swingarmDefaultLocalRot = rearSwingarm.localRotation;
            if (steeringForkUpper != null) _forkUpperDefaultLocalRot = steeringForkUpper.localRotation;
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            if (parent == null) return null;
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindDeepChild(parent.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private void ConfigureRigidbodyAndWheels()
        {
            _rb.mass = Mathf.Max(40f, spec.massKg);
            _rb.centerOfMass = new Vector3(0f, 0.34f, 0.02f);
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.angularDamping = 2.8f;
            _rb.linearDamping = 0.04f;
            // Keep upright via controlled motorcycle balance torque rather than freezing pitch completely
            _rb.constraints = RigidbodyConstraints.FreezeRotationZ;

            SetupWheelCollider(frontWheelCollider);
            SetupWheelCollider(rearWheelCollider);
        }

        private void SetupWheelCollider(WheelCollider wc)
        {
            if (wc == null) return;
            wc.suspensionDistance = spec.suspensionTravel;
            var spr = wc.suspensionSpring;
            spr.spring = spec.suspensionSpring;
            spr.damper = spec.suspensionDamper;
            spr.targetPosition = 0.45f;
            wc.suspensionSpring = spr;

            var fwd = wc.forwardFriction;
            fwd.stiffness = 1.45f;
            wc.forwardFriction = fwd;

            var side = wc.sidewaysFriction;
            side.stiffness = 1.75f;
            wc.sidewaysFriction = side;
        }

        private void FixedUpdate()
        {
            if (_rb == null || spec == null) return;

            float dt = Time.fixedDeltaTime;
            float forwardVel = Vector3.Dot(_rb.linearVelocity, transform.forward);
            SpeedKmh = Mathf.Abs(forwardVel) * 3.6f;

            // Detect surface type (dirt road vs asphalt)
            UpdateSurfaceDetection();

            // 1. Steering & dynamic lean stabilization
            float speedFactor = Mathf.Clamp01(SpeedKmh / 95f);
            float effectiveSteerMax = Mathf.Lerp(spec.maxSteerAngle, spec.maxSteerAngle * 0.28f, speedFactor);
            float targetSteer = SteerInput * effectiveSteerMax;
            _currentSteerDeg = Mathf.MoveTowards(_currentSteerDeg, targetSteer, dt * 165f);

            if (frontWheelCollider != null)
                frontWheelCollider.steerAngle = _currentSteerDeg;

            // Gyroscopic lean into turns (visual + physical CoM shift)
            float targetLean = -SteerInput * spec.maxLeanAngle * Mathf.Clamp01(SpeedKmh / 24f);
            _currentLeanDeg = Mathf.Lerp(_currentLeanDeg, targetLean, dt * 7.5f);
            LeanAngleDeg = _currentLeanDeg;

            // Dynamic anti-tip / cornering steer torque
            if (Mathf.Abs(SteerInput) > 0.02f && SpeedKmh > 3f)
            {
                float turnRate = SteerInput * Mathf.Lerp(2.3f, 0.9f, speedFactor) * Mathf.Sign(forwardVel >= -0.2f ? 1f : -1f);
                _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, turnRate * dt * 52f, 0f));
            }

            // 2. Drive, Braking & Corte de Giro (Rev Limiter)
            bool clutchDisengaged = CorteDeGiroHeld;
            float speedCapRatio = Mathf.Clamp01(SpeedKmh / spec.maxSpeedKmh);
            float gripMod = IsOnDirtSurface ? spec.dirtGripMultiplier : 1.0f;

            if (rearWheelCollider != null && frontWheelCollider != null)
            {
                if (!clutchDisengaged && ThrottleInput > 0.02f && forwardVel * 3.6f < spec.maxSpeedKmh)
                {
                    float torqueCurve = 1.0f - (speedCapRatio * speedCapRatio * 0.78f);
                    rearWheelCollider.motorTorque = ThrottleInput * spec.engineForceN * torqueCurve * gripMod;
                }
                else
                {
                    rearWheelCollider.motorTorque = 0f;
                }

                // Reverse nudge at standstill when holding brake
                if (BrakeInput > 0.1f && SpeedKmh < 2.5f && forwardVel <= 0.2f && !WheelieButtonHeld)
                {
                    rearWheelCollider.motorTorque = -BrakeInput * spec.engineForceN * 0.28f;
                    rearWheelCollider.brakeTorque = 0f;
                    frontWheelCollider.brakeTorque = 0f;
                }
                else
                {
                    float brakeForce = BrakeInput * spec.brakeForceN * gripMod;
                    frontWheelCollider.brakeTorque = brakeForce * 0.65f;
                    rearWheelCollider.brakeTorque = brakeForce * 0.35f;
                }
            }

            // 3. Independent Empinar (Wheelie / Grau) Physics — works even WITHOUT Throttle!
            UpdateWheeliePhysics(dt, forwardVel);

            // 4. Engine RPM, Gear & Corte de Giro Pulse Simulation
            UpdateEngineSimulation(dt);
        }

        private void UpdateSurfaceDetection()
        {
            IsOnDirtSurface = false;
            if (rearWheelCollider != null && rearWheelCollider.GetGroundHit(out WheelHit hit))
            {
                if (hit.collider != null)
                {
                    string n = hit.collider.name;
                    if (n.IndexOf("Dirt", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Terra", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        IsOnDirtSurface = true;
                    }
                }
            }
            if (dirtDustFx != null)
            {
                var em = dirtDustFx.emission;
                em.enabled = IsOnDirtSurface && SpeedKmh > 10f;
            }
        }

        private void UpdateWheeliePhysics(float dt, float forwardVel)
        {
            bool rearGrounded = rearWheelCollider != null && rearWheelCollider.isGrounded;
            bool frontGrounded = frontWheelCollider != null && frontWheelCollider.isGrounded;

            if (!frontGrounded && rearGrounded && _wheelieAngle > 8f)
            {
                _airTime += dt;
            }
            else if (frontGrounded && !_wasFrontGrounded && _airTime > 0.25f)
            {
                OnHardLanding?.Invoke();
                _airTime = 0f;
            }
            _wasFrontGrounded = frontGrounded;

            if (WheelieButtonHeld && (rearGrounded || _wheelieAngle > 2f))
            {
                // Independent clutch-kick pop: if standing still or slow, smoothly pitch nose up even with zero throttle!
                float targetPitch = spec.wheelieTargetAngle + Mathf.Clamp(ThrottleInput * 10f, 0f, 10f);
                float error = targetPitch - _wheelieAngle;
                float springAcc = error * 22f - _wheelieAngularVel * 6.5f;
                _wheelieAngularVel += springAcc * dt;
                _wheelieAngle = Mathf.Clamp(_wheelieAngle + _wheelieAngularVel * dt, 0f, 68f);

                // Subtle forward momentum assist if rider pops wheelie at very low speed
                if (SpeedKmh < 14f && rearGrounded)
                {
                    _rb.AddForce(transform.forward * (spec.massKg * 1.4f), ForceMode.Force);
                }
            }
            else
            {
                // Gravity + braking pull front wheel down
                float pullDown = -75f - BrakeInput * 140f;
                _wheelieAngularVel += pullDown * dt;
                _wheelieAngle += _wheelieAngularVel * dt;
                if (_wheelieAngle <= 0f)
                {
                    if (_wheelieAngularVel < -45f) OnHardLanding?.Invoke();
                    _wheelieAngle = 0f;
                    _wheelieAngularVel = 0f;
                }
            }

            WheeliePitchDeg = _wheelieAngle;
            IsWheelieActive = _wheelieAngle >= 14f;

            if (IsWheelieActive)
            {
                CurrentWheelieMeters += Mathf.Abs(forwardVel) * dt;
                _wasInWheelie = true;
            }
            else if (_wasInWheelie)
            {
                _wasInWheelie = false;
                if (CurrentWheelieMeters >= 4f)
                {
                    OnWheelieEnded?.Invoke(CurrentWheelieMeters);
                }
                CurrentWheelieMeters = 0f;
            }

            if (tailScrapeSparksFx != null)
            {
                var em = tailScrapeSparksFx.emission;
                em.enabled = _wheelieAngle > 60f && SpeedKmh > 12f;
            }
        }

        private void UpdateEngineSimulation(float dt)
        {
            if (CorteDeGiroHeld)
            {
                // Rapid redline cut bounce ~14 Hz
                _limiterPhase += dt * 14f;
                bool cut = Mathf.Sin(_limiterPhase * Mathf.PI * 2f) > 0f;
                float bounceRpm = cut ? 0.99f : 0.90f;
                NormalizedRpm = Mathf.Lerp(NormalizedRpm, bounceRpm, dt * 36f);
                if (cut && !IsRevLimiterCutting)
                {
                    OnRevLimiterPulse?.Invoke();
                    if (exhaustFlameFx != null) exhaustFlameFx.Emit(3);
                }
                IsRevLimiterCutting = cut;
            }
            else
            {
                IsRevLimiterCutting = false;
                if (spec.gearCount <= 1)
                {
                    CurrentGear = 1;
                    float speedNorm = Mathf.Clamp01(SpeedKmh / Mathf.Max(10f, spec.maxSpeedKmh));
                    float target = Mathf.Max(speedNorm * 0.95f, ThrottleInput * 0.85f);
                    NormalizedRpm = Mathf.Lerp(NormalizedRpm, Mathf.Clamp(target, 0.14f, 0.98f), dt * 6f);
                }
                else
                {
                    float speedRatio = Mathf.Clamp01(SpeedKmh / spec.maxSpeedKmh);
                    int gear = Mathf.Clamp(Mathf.FloorToInt(speedRatio * spec.gearCount) + 1, 1, spec.gearCount);
                    CurrentGear = gear;
                    float gearMin = (gear - 1f) / spec.gearCount * 0.82f;
                    float gearMax = (float)gear / spec.gearCount;
                    float gearProgress = Mathf.InverseLerp(gearMin, gearMax, speedRatio);
                    float targetRpm = Mathf.Lerp(0.25f, 0.94f, gearProgress);
                    if (ThrottleInput > 0.05f && SpeedKmh < 12f)
                        targetRpm = Mathf.Max(targetRpm, 0.35f + ThrottleInput * 0.45f);
                    if (WheelieButtonHeld && ThrottleInput <= 0.05f)
                        targetRpm = Mathf.Max(targetRpm, 0.48f);
                    NormalizedRpm = Mathf.Lerp(NormalizedRpm, Mathf.Clamp(targetRpm, 0.12f, 0.98f), dt * 8f);
                }
            }

            DisplayRpm = Mathf.Lerp(spec.idleRpm, spec.maxRpm, NormalizedRpm);
        }

        private void LateUpdate()
        {
            if (visualRoot == null) return;

            // Apply lean roll and independent wheelie pitch around rear contact zone
            visualRoot.localRotation = Quaternion.Euler(-_wheelieAngle, 0f, _currentLeanDeg);

            // Steering fork yaw
            if (steeringForkUpper != null)
            {
                steeringForkUpper.localRotation = _forkUpperDefaultLocalRot * Quaternion.Euler(0f, _currentSteerDeg, 0f);
            }

            // Telescopic front suspension compression from WheelCollider pose
            if (steeringForkLower != null && frontWheelCollider != null)
            {
                frontWheelCollider.GetWorldPose(out Vector3 wPos, out _);
                Vector3 localHit = steeringForkUpper != null ? steeringForkUpper.InverseTransformPoint(wPos) : transform.InverseTransformPoint(wPos);
                float compression = Mathf.Clamp((localHit.y + 0.62f) * 0.45f, -spec.suspensionTravel * 0.5f, spec.suspensionTravel * 0.6f);
                steeringForkLower.localPosition = _forkLowerDefaultLocalPos + new Vector3(0f, compression, 0f);
            }

            // Rear swingarm vertical articulation
            if (rearSwingarm != null && rearWheelCollider != null)
            {
                rearWheelCollider.GetWorldPose(out Vector3 rwPos, out _);
                float diff = Mathf.Clamp((transform.InverseTransformPoint(rwPos).y - 0.32f) * 28f, -12f, 12f);
                rearSwingarm.localRotation = _swingarmDefaultLocalRot * Quaternion.Euler(diff, 0f, 0f);
            }

            // Wheel spin proportional to speed
            float rFront = frontWheelCollider != null ? Mathf.Max(0.20f, frontWheelCollider.radius) : 0.31f;
            float rRear = rearWheelCollider != null ? Mathf.Max(0.20f, rearWheelCollider.radius) : 0.31f;
            float speedMs = SpeedKmh / 3.6f * Mathf.Sign(Vector3.Dot(_rb.linearVelocity, transform.forward) >= -0.05f ? 1f : -1f);

            _wheelSpinFront = (_wheelSpinFront + (speedMs / rFront) * Mathf.Rad2Deg * Time.deltaTime) % 360f;
            _wheelSpinRear = (_wheelSpinRear + ((CorteDeGiroHeld ? 0f : speedMs) / rRear) * Mathf.Rad2Deg * Time.deltaTime) % 360f;

            if (frontWheelVisual != null)
                frontWheelVisual.localRotation = Quaternion.Euler(_wheelSpinFront, 0f, 0f);
            if (rearWheelVisual != null)
                rearWheelVisual.localRotation = Quaternion.Euler(_wheelSpinRear, 0f, 0f);

            // Dashboard speedometer needle rotation (-125° to +125°)
            if (speedNeedle != null)
            {
                float ratio = Mathf.Clamp01(SpeedKmh / Mathf.Max(40f, spec.maxSpeedKmh));
                speedNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(120f, -120f, ratio));
            }
        }
    }
}
