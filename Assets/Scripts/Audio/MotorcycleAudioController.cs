using UnityEngine;
using MotoVlogBeta.Core;
using MotoVlogBeta.Vehicles;

namespace MotoVlogBeta.Audio
{
    [RequireComponent(typeof(MotorcyclePhysics))]
    public class MotorcycleAudioController : MonoBehaviour
    {
        [Header("Engine Layer Clips (loaded by audioPrefix if null)")]
        public AudioClip idleClip;
        public AudioClip lowClip;
        public AudioClip midClip;
        public AudioClip highClip;
        public AudioClip revLimiterClip;
        public AudioClip decelClip;

        [Header("FX Clips")]
        public AudioClip[] backfireClips;
        public AudioClip asphaltSkidClip;
        public AudioClip dirtGravelClip;
        public AudioClip crashImpactClip;

        private MotorcyclePhysics _bike;
        private AudioSource _srcIdle;
        private AudioSource _srcLow;
        private AudioSource _srcMid;
        private AudioSource _srcHigh;
        private AudioSource _srcLimiter;
        private AudioSource _srcDecel;
        private AudioSource _srcSurface;
        private AudioSource _srcFx;

        private float _prevThrottle;
        private float _prevRpm;
        private bool _initialized;

        private void Awake()
        {
            _bike = GetComponent<MotorcyclePhysics>();
            _srcIdle = CreateLoopSource("Audio_Idle", 0.7f);
            _srcLow = CreateLoopSource("Audio_Low", 0.75f);
            _srcMid = CreateLoopSource("Audio_Mid", 0.80f);
            _srcHigh = CreateLoopSource("Audio_High", 0.85f);
            _srcLimiter = CreateLoopSource("Audio_RevLimiter", 0.95f);
            _srcDecel = CreateLoopSource("Audio_Decel", 0.65f);
            _srcSurface = CreateLoopSource("Audio_Surface", 0.55f);

            var fxGo = new GameObject("Audio_ExhaustFX");
            fxGo.transform.SetParent(transform, false);
            _srcFx = fxGo.AddComponent<AudioSource>();
            _srcFx.spatialBlend = 0.85f;
            _srcFx.playOnAwake = false;
        }

        private AudioSource CreateLoopSource(string objName, float spatial)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = spatial;
            src.minDistance = 2.5f;
            src.maxDistance = 65f;
            src.volume = 0f;
            return src;
        }

        private void OnEnable()
        {
            if (_bike != null)
            {
                _bike.OnRevLimiterPulse += HandleLimiterPulse;
                _bike.OnHardLanding += HandleHardLanding;
            }
        }

        private void OnDisable()
        {
            if (_bike != null)
            {
                _bike.OnRevLimiterPulse -= HandleLimiterPulse;
                _bike.OnHardLanding -= HandleHardLanding;
            }
        }

        private void Start()
        {
            LoadClipsForSpec(_bike.spec);
        }

        public void LoadClipsForSpec(MotorcycleSpec spec)
        {
            if (spec == null) return;
            string prefix = string.IsNullOrEmpty(spec.audioPrefix) ? "Hornet600" : spec.audioPrefix;
            var cat = MotoVlogAssetCatalog.Get();

            if (cat != null)
            {
                var set = cat.GetEngineAudioSet(prefix);
                if (set != null)
                {
                    if (idleClip == null) idleClip = set.idle;
                    if (lowClip == null) lowClip = set.low;
                    if (midClip == null) midClip = set.mid;
                    if (highClip == null) highClip = set.high;
                    if (revLimiterClip == null) revLimiterClip = set.revLimiter;
                    if (decelClip == null) decelClip = set.decel;
                }
                if ((backfireClips == null || backfireClips.Length == 0) && cat.exhaustBackfires != null)
                    backfireClips = cat.exhaustBackfires;
                if (asphaltSkidClip == null) asphaltSkidClip = cat.tireAsphaltSkid;
                if (dirtGravelClip == null) dirtGravelClip = cat.tireDirtGravel;
                if (crashImpactClip == null) crashImpactClip = cat.bikeImpactCrash;
            }

            AssignAndPlay(_srcIdle, idleClip);
            AssignAndPlay(_srcLow, lowClip);
            AssignAndPlay(_srcMid, midClip);
            AssignAndPlay(_srcHigh, highClip);
            AssignAndPlay(_srcLimiter, revLimiterClip);
            AssignAndPlay(_srcDecel, decelClip);
            _initialized = true;
        }

        private static void AssignAndPlay(AudioSource src, AudioClip clip)
        {
            if (src == null || clip == null) return;
            src.clip = clip;
            if (!src.isPlaying) src.Play();
        }

        private void Update()
        {
            if (!_initialized || _bike == null) return;

            float engVol = GameManager.Instance != null ? GameManager.Instance.Settings.engineVolume : 0.9f;
            float rpm = _bike.NormalizedRpm;
            bool cutting = _bike.CorteDeGiroHeld;

            if (cutting)
            {
                _srcIdle.volume = 0f;
                _srcLow.volume = 0f;
                _srcMid.volume = 0.15f * engVol;
                _srcHigh.volume = 0.25f * engVol;
                _srcLimiter.volume = 0.95f * engVol;
                _srcLimiter.pitch = Mathf.Lerp(0.95f, 1.14f, rpm);
                _srcDecel.volume = 0f;
            }
            else
            {
                _srcLimiter.volume = Mathf.Lerp(_srcLimiter.volume, 0f, Time.deltaTime * 14f);

                // Crossfade 4 RPM bands cleanly
                float wIdle = Mathf.Clamp01(1f - Mathf.InverseLerp(0.14f, 0.34f, rpm));
                float wLow = Mathf.Clamp01(Mathf.InverseLerp(0.15f, 0.32f, rpm)) * (1f - Mathf.InverseLerp(0.45f, 0.65f, rpm));
                float wMid = Mathf.Clamp01(Mathf.InverseLerp(0.38f, 0.58f, rpm)) * (1f - Mathf.InverseLerp(0.72f, 0.88f, rpm));
                float wHigh = Mathf.Clamp01(Mathf.InverseLerp(0.68f, 0.86f, rpm));

                float loadBoost = 0.72f + _bike.ThrottleInput * 0.28f;
                _srcIdle.volume = wIdle * 0.65f * engVol;
                _srcLow.volume = wLow * loadBoost * 0.80f * engVol;
                _srcMid.volume = wMid * loadBoost * 0.85f * engVol;
                _srcHigh.volume = wHigh * loadBoost * 0.92f * engVol;

                _srcIdle.pitch = Mathf.Lerp(0.92f, 1.25f, rpm / 0.35f);
                _srcLow.pitch = Mathf.Lerp(0.85f, 1.30f, Mathf.InverseLerp(0.15f, 0.55f, rpm));
                _srcMid.pitch = Mathf.Lerp(0.86f, 1.28f, Mathf.InverseLerp(0.38f, 0.82f, rpm));
                _srcHigh.pitch = Mathf.Lerp(0.88f, 1.26f, Mathf.InverseLerp(0.68f, 1.0f, rpm));

                bool isDecel = _bike.ThrottleInput < 0.05f && rpm > 0.38f && _bike.SpeedKmh > 25f;
                _srcDecel.volume = Mathf.Lerp(_srcDecel.volume, isDecel ? 0.65f * engVol : 0f, Time.deltaTime * 8f);
            }

            // Backfire pop on sudden throttle lift from high RPM
            if (_prevThrottle > 0.55f && _bike.ThrottleInput < 0.08f && _prevRpm > 0.68f)
            {
                PlayBackfirePop(engVol);
            }

            // Surface sound (dirt gravel vs braking screech)
            UpdateSurfaceAudio(engVol);

            _prevThrottle = _bike.ThrottleInput;
            _prevRpm = rpm;
        }

        private void UpdateSurfaceAudio(float engVol)
        {
            if (_srcSurface == null) return;
            AudioClip desired = null;
            float targetVol = 0f;

            if (_bike.IsOnDirtSurface && _bike.SpeedKmh > 8f)
            {
                desired = dirtGravelClip;
                targetVol = Mathf.Clamp01(_bike.SpeedKmh / 70f) * 0.55f * engVol;
            }
            else if (_bike.BrakeInput > 0.7f && _bike.SpeedKmh > 35f)
            {
                desired = asphaltSkidClip;
                targetVol = Mathf.Clamp01((_bike.SpeedKmh - 25f) / 80f) * 0.50f * engVol;
            }

            if (desired != null && _srcSurface.clip != desired)
            {
                _srcSurface.clip = desired;
                _srcSurface.Play();
            }
            _srcSurface.volume = Mathf.Lerp(_srcSurface.volume, targetVol, Time.deltaTime * 10f);
        }

        private void HandleLimiterPulse()
        {
            float engVol = GameManager.Instance != null ? GameManager.Instance.Settings.engineVolume : 0.9f;
            if (Random.value > 0.45f) PlayBackfirePop(engVol * 0.8f);
        }

        private void HandleHardLanding()
        {
            if (crashImpactClip == null || _srcFx == null) return;
            float engVol = GameManager.Instance != null ? GameManager.Instance.Settings.engineVolume : 0.9f;
            _srcFx.PlayOneShot(crashImpactClip, 0.75f * engVol);
        }

        private void PlayBackfirePop(float volume)
        {
            if (_srcFx == null || backfireClips == null || backfireClips.Length == 0) return;
            var clip = backfireClips[Random.Range(0, backfireClips.Length)];
            if (clip != null)
            {
                _srcFx.pitch = Random.Range(0.88f, 1.16f);
                _srcFx.PlayOneShot(clip, Mathf.Clamp01(volume));
            }
        }
    }
}
