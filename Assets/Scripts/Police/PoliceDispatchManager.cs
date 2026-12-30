using System;
using System.Collections.Generic;
using UnityEngine;
using MotoVlogBeta.Core;
using MotoVlogBeta.Vehicles;

namespace MotoVlogBeta.Police
{
    public class PoliceDispatchManager : MonoBehaviour
    {
        public static PoliceDispatchManager Instance { get; private set; }

        [Header("Player References")]
        public MotorcyclePhysics playerBike;
        public bool IsPlayerHiddenInHideout { get; set; }
        public bool IsPlayerInNarrowAlley { get; set; }

        [Header("Wanted & Pursuit State")]
        public int WantedStars { get; private set; } // 0..6
        public bool IsBeingSeenByPolice { get; private set; }
        public float EscapeCooldownProgress { get; private set; } // 0..1 when escaping
        public float CaptureProgress { get; private set; }        // 0..1 when boxed in
        public bool IsBusted { get; private set; }

        public event Action<int> OnWantedStarsChanged;
        public event Action<int> OnEscapedSuccessfully;
        public event Action OnPlayerBusted;

        private readonly List<PolicePatrolUnit> _activeUnits = new List<PolicePatrolUnit>();
        private readonly List<Vector3> _cityPatrolLoop = new List<Vector3>
        {
            new Vector3(-210f, 0.4f, -210f),
            new Vector3(0f, 0.4f, -210f),
            new Vector3(95f, 0.4f, -210f),
            new Vector3(95f, 0.4f, 0f),
            new Vector3(95f, 0.4f, 210f),
            new Vector3(0f, 0.4f, 210f),
            new Vector3(-210f, 0.4f, 210f),
            new Vector3(-210f, 0.4f, 0f),
            new Vector3(-110f, 0.4f, -110f),
            new Vector3(0f, 0.4f, 110f)
        };

        private AudioSource _dispatchAudio;
        private AudioClip _radioClip;
        private AudioClip _bustedClip;
        private float _crimeHeat;
        private float _timeOutOfSight;
        private float _captureTimer;
        private float _wheelieCheckCooldown;

        private void Awake()
        {
            Instance = this;
            _dispatchAudio = gameObject.AddComponent<AudioSource>();
            _dispatchAudio.spatialBlend = 0f;
            var cat = MotoVlogAssetCatalog.Get();
            if (cat != null)
            {
                _radioClip = cat.policeRadioSquelch;
                _bustedClip = cat.policeBustedSting;
            }
        }

        private void Start()
        {
            // Spawn initial 4 patrolling police units across city avenues
            SpawnPatrolUnits(4);
        }

        public void RegisterExistingUnit(PolicePatrolUnit unit)
        {
            if (unit != null && !_activeUnits.Contains(unit))
            {
                _activeUnits.Add(unit);
                unit.SetPatrolRoute(_cityPatrolLoop, _activeUnits.Count);
                if (playerBike != null) unit.SetPlayerTarget(playerBike.transform);
            }
        }

        public void SetPlayerBike(MotorcyclePhysics bike)
        {
            playerBike = bike;
            foreach (var u in _activeUnits)
            {
                if (u != null) u.SetPlayerTarget(bike != null ? bike.transform : null);
            }
        }

        private void SpawnPatrolUnits(int count)
        {
            for (int i = 0; i < count; i++)
            {
                bool bikeUnit = (i % 3 == 2);
                Vector3 pos = _cityPatrolLoop[i % _cityPatrolLoop.Count];
                SpawnUnitAt(pos, bikeUnit, i);
            }
        }

        private PolicePatrolUnit SpawnUnitAt(Vector3 pos, bool interceptorBike, int routeIdx)
        {
            var cat = MotoVlogAssetCatalog.Get();
            GameObject prefab = cat != null ? (interceptorBike ? cat.policeMotoPrefab : cat.policeCarPrefab) : null;
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, pos, Quaternion.identity);
            }
            else
            {
                go = new GameObject(interceptorBike ? "PoliceMoto_PM" : "PoliceCar_PM");
                go.transform.position = pos;
            }
            go.name = interceptorBike ? $"PM_ROCAM_{_activeUnits.Count + 1}" : $"PM_Viatura_{_activeUnits.Count + 1}";

            var col = go.GetComponent<Collider>();
            if (col == null)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.75f, 0f);
                box.size = interceptorBike ? new Vector3(0.75f, 1.3f, 2.0f) : new Vector3(1.85f, 1.5f, 4.3f);
            }

            // Add flashing red/blue point lights
            var redGo = new GameObject("RedSirenLight");
            redGo.transform.SetParent(go.transform, false);
            redGo.transform.localPosition = new Vector3(-0.3f, 1.75f, 0f);
            var rl = redGo.AddComponent<Light>();
            rl.type = LightType.Point;
            rl.color = new Color(1f, 0.1f, 0.1f);
            rl.range = 14f;
            rl.intensity = 4f;
            rl.enabled = false;

            var blueGo = new GameObject("BlueSirenLight");
            blueGo.transform.SetParent(go.transform, false);
            blueGo.transform.localPosition = new Vector3(0.3f, 1.75f, 0f);
            var bl = blueGo.AddComponent<Light>();
            bl.type = LightType.Point;
            bl.color = new Color(0.1f, 0.45f, 1f);
            bl.range = 14f;
            bl.intensity = 4f;
            bl.enabled = false;

            var unit = go.AddComponent<PolicePatrolUnit>();
            unit.isInterceptorBike = interceptorBike;
            unit.redLight = rl;
            unit.blueLight = bl;
            unit.SetPatrolRoute(_cityPatrolLoop, routeIdx);
            if (playerBike != null) unit.SetPlayerTarget(playerBike.transform);
            _activeUnits.Add(unit);
            return unit;
        }

        private void Update()
        {
            if (playerBike == null || IsBusted) return;

            Transform pTr = playerBike.transform;
            // Detect narrow favela alleys (Morro hillside x > 110 & high slope)
            IsPlayerInNarrowAlley = pTr.position.x > 115f && pTr.position.y > 2.2f;

            // 1. Check line of sight & proximity from police units
            bool anySeen = false;
            float closestUnitDist = float.MaxValue;
            bool hidden = IsPlayerHiddenInHideout || IsPlayerInNarrowAlley;

            for (int i = 0; i < _activeUnits.Count; i++)
            {
                var u = _activeUnits[i];
                if (u == null) continue;
                float d = Vector3.Distance(u.transform.position, pTr.position);
                if (d < closestUnitDist) closestUnitDist = d;

                if (u.CanSeePlayer(pTr, hidden))
                {
                    anySeen = true;
                }
            }

            IsBeingSeenByPolice = anySeen;

            // 2. Trigger & escalate chase when wheelieing (empinar), corte de giro, or reckless speed near cops!
            _wheelieCheckCooldown -= Time.deltaTime;
            bool doingWheelie = playerBike.IsWheelieActive;
            bool loudCorte = playerBike.CorteDeGiroHeld;

            if ((doingWheelie || loudCorte) && closestUnitDist < 65f && !IsPlayerHiddenInHideout)
            {
                if (WantedStars == 0)
                {
                    SetWantedStars(1);
                }
                else if (_wheelieCheckCooldown <= 0f)
                {
                    _crimeHeat += doingWheelie ? 22f : 14f;
                    _wheelieCheckCooldown = 1.5f;
                }
            }

            if (WantedStars > 0)
            {
                if (anySeen)
                {
                    _timeOutOfSight = 0f;
                    EscapeCooldownProgress = 0f;
                    _crimeHeat += Time.deltaTime * (doingWheelie ? 12f : 4.2f);
                    if (_crimeHeat >= WantedStars * 45f && WantedStars < 6)
                    {
                        SetWantedStars(WantedStars + 1);
                    }
                    // Alert units to chase player directly
                    foreach (var u in _activeUnits)
                    {
                        if (u != null) u.AssignChaseTarget(pTr.position, true);
                    }
                }
                else
                {
                    // Player is out of sight (alleys / hideouts!) -> Searching + Escape cooldown
                    float hideMultiplier = IsPlayerHiddenInHideout ? 3.2f : (IsPlayerInNarrowAlley ? 2.0f : 1.0f);
                    _timeOutOfSight += Time.deltaTime * hideMultiplier;
                    float requiredEscapeSec = 10f + WantedStars * 3.5f;
                    EscapeCooldownProgress = Mathf.Clamp01(_timeOutOfSight / requiredEscapeSec);

                    foreach (var u in _activeUnits)
                    {
                        if (u != null && u.CurrentState == PoliceUnitState.Chasing)
                        {
                            u.AssignChaseTarget(pTr.position, false);
                        }
                    }

                    if (_timeOutOfSight >= requiredEscapeSec)
                    {
                        int evaded = WantedStars;
                        ClearWantedStars();
                        GameManager.Instance?.RecordPoliceEscape(evaded);
                        OnEscapedSuccessfully?.Invoke(evaded);
                    }
                }

                // 3. Check capture / busted condition!
                if (closestUnitDist < 9.5f && playerBike.SpeedKmh < 6.5f && !IsPlayerHiddenInHideout)
                {
                    _captureTimer += Time.deltaTime;
                    CaptureProgress = Mathf.Clamp01(_captureTimer / 3.2f);
                    if (CaptureProgress >= 1f)
                    {
                        TriggerBusted();
                    }
                }
                else
                {
                    _captureTimer = Mathf.Max(0f, _captureTimer - Time.deltaTime * 1.5f);
                    CaptureProgress = Mathf.Clamp01(_captureTimer / 3.2f);
                }
            }
        }

        private void SetWantedStars(int stars)
        {
            stars = Mathf.Clamp(stars, 0, 6);
            if (stars == WantedStars) return;
            WantedStars = stars;
            OnWantedStarsChanged?.Invoke(WantedStars);

            if (WantedStars > 0)
            {
                if (_dispatchAudio != null && _radioClip != null)
                {
                    float pvol = GameManager.Instance != null ? GameManager.Instance.Settings.policeVolume : 0.85f;
                    _dispatchAudio.PlayOneShot(_radioClip, pvol * 0.8f);
                }

                // Ensure enough pursuing police units up to star count + 1
                int targetUnits = Mathf.Min(7, 2 + WantedStars);
                while (_activeUnits.Count < targetUnits && playerBike != null)
                {
                    Vector2 offset2D = UnityEngine.Random.insideUnitCircle.normalized * 75f;
                    Vector3 spawnPos = new Vector3(
                        Mathf.Clamp(playerBike.transform.position.x + offset2D.x, -215f, 95f),
                        0.5f,
                        Mathf.Clamp(playerBike.transform.position.z + offset2D.y, -215f, 215f));
                    SpawnUnitAt(spawnPos, _activeUnits.Count % 2 == 1 || WantedStars >= 3, _activeUnits.Count);
                }
            }
        }

        public void ClearWantedStars()
        {
            WantedStars = 0;
            _crimeHeat = 0f;
            _timeOutOfSight = 0f;
            _captureTimer = 0f;
            EscapeCooldownProgress = 0f;
            CaptureProgress = 0f;
            IsBusted = false;
            foreach (var u in _activeUnits)
            {
                if (u != null) u.ReturnToPatrol();
            }
            OnWantedStarsChanged?.Invoke(0);
        }

        private void TriggerBusted()
        {
            IsBusted = true;
            if (_dispatchAudio != null && _bustedClip != null)
            {
                _dispatchAudio.PlayOneShot(_bustedClip, 0.9f);
            }
            OnPlayerBusted?.Invoke();
        }

        public void RespawnAfterBusted(Vector3 garageSpawnPos)
        {
            ClearWantedStars();
            if (playerBike != null)
            {
                var rb = playerBike.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                playerBike.transform.SetPositionAndRotation(garageSpawnPos, Quaternion.identity);
            }
        }

        public IReadOnlyList<PolicePatrolUnit> GetActiveUnits() => _activeUnits;
    }
}
