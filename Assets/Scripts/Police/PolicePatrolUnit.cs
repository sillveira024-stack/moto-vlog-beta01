using System.Collections.Generic;
using UnityEngine;
using MotoVlogBeta.Core;

namespace MotoVlogBeta.Police
{
    public enum PoliceUnitState
    {
        Patrolling,
        Chasing,
        Searching
    }

    [RequireComponent(typeof(Rigidbody))]
    public class PolicePatrolUnit : MonoBehaviour
    {
        public bool isInterceptorBike = false;
        public float patrolSpeed = 13f;
        public float chaseMaxSpeed = 36f;
        public float turnSpeed = 4.2f;
        public float detectionRange = 55f;
        public float hearingRange = 40f;

        public Light redLight;
        public Light blueLight;
        public Renderer redBarRenderer;
        public Renderer blueBarRenderer;
        public AudioSource sirenAudio;

        public PoliceUnitState CurrentState { get; private set; } = PoliceUnitState.Patrolling;
        public Vector3 LastKnownPlayerPos { get; private set; }

        private Rigidbody _rb;
        private List<Vector3> _patrolWaypoints = new List<Vector3>();
        private int _wpIndex;
        private Transform _player;
        private float _sirenFlashTimer;
        private float _stuckTimer;
        private Vector3 _lastPos;
        private Transform[] _wheelTransforms;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = isInterceptorBike ? 220f : 1450f;
            _rb.centerOfMass = new Vector3(0f, 0.4f, 0f);
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _rb.linearDamping = 0.6f;

            var wheels = new List<Transform>();
            foreach (var tr in GetComponentsInChildren<Transform>(true))
            {
                if (tr.name.StartsWith("Wheel_")) wheels.Add(tr);
            }
            _wheelTransforms = wheels.ToArray();

            if (sirenAudio == null)
            {
                sirenAudio = gameObject.AddComponent<AudioSource>();
                sirenAudio.spatialBlend = 0.9f;
                sirenAudio.loop = true;
                sirenAudio.minDistance = 4f;
                sirenAudio.maxDistance = 120f;
                var cat = MotoVlogAssetCatalog.Get();
                var clip = cat != null ? (isInterceptorBike ? cat.policeSirenYelp : cat.policeSirenWail) : null;
                if (clip != null) sirenAudio.clip = clip;
            }
            _lastPos = transform.position;
        }

        public void SetPatrolRoute(List<Vector3> points, int startIndex)
        {
            _patrolWaypoints = points ?? new List<Vector3>();
            _wpIndex = _patrolWaypoints.Count > 0 ? startIndex % _patrolWaypoints.Count : 0;
        }

        public void SetPlayerTarget(Transform player)
        {
            _player = player;
        }

        public void AssignChaseTarget(Vector3 pos, bool directSight)
        {
            LastKnownPlayerPos = pos;
            CurrentState = directSight ? PoliceUnitState.Chasing : PoliceUnitState.Searching;
        }

        public void ReturnToPatrol()
        {
            CurrentState = PoliceUnitState.Patrolling;
        }

        public bool CanSeePlayer(Transform player, bool playerInAlleyOrHideout)
        {
            if (player == null || playerInAlleyOrHideout) return false;
            Vector3 toPlayer = player.position - transform.position;
            float dist = toPlayer.magnitude;
            if (dist > detectionRange) return false;

            Vector3 origin = transform.position + Vector3.up * 1.3f;
            Vector3 target = player.position + Vector3.up * 1.0f;
            if (Physics.Linecast(origin, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(player) && !hit.transform.IsChildOf(transform))
                {
                    return false;
                }
            }
            return true;
        }

        private void Update()
        {
            UpdateLightsAndSiren();
        }

        private void UpdateLightsAndSiren()
        {
            bool alert = CurrentState != PoliceUnitState.Patrolling;
            float vol = GameManager.Instance != null ? GameManager.Instance.Settings.policeVolume : 0.85f;

            if (sirenAudio != null)
            {
                sirenAudio.volume = alert ? 0.65f * vol : 0f;
                if (alert && !sirenAudio.isPlaying && sirenAudio.clip != null) sirenAudio.Play();
                else if (!alert && sirenAudio.isPlaying) sirenAudio.Stop();
            }

            _sirenFlashTimer += Time.deltaTime * (alert ? 12f : 3f);
            bool redOn = alert ? Mathf.Sin(_sirenFlashTimer) > 0f : false;
            bool blueOn = alert ? Mathf.Sin(_sirenFlashTimer) <= 0f : false;

            if (redLight != null) redLight.enabled = redOn;
            if (blueLight != null) blueLight.enabled = blueOn;
        }

        private void FixedUpdate()
        {
            Vector3 goal = transform.position + transform.forward * 10f;
            float desiredSpeed = patrolSpeed;

            if (CurrentState == PoliceUnitState.Patrolling)
            {
                if (_patrolWaypoints.Count > 0)
                {
                    goal = _patrolWaypoints[_wpIndex];
                    if (Vector3.Distance(new Vector3(transform.position.x, 0, transform.position.z), new Vector3(goal.x, 0, goal.z)) < 9f)
                    {
                        _wpIndex = (_wpIndex + 1) % _patrolWaypoints.Count;
                        goal = _patrolWaypoints[_wpIndex];
                    }
                }
            }
            else if (CurrentState == PoliceUnitState.Chasing && _player != null)
            {
                LastKnownPlayerPos = _player.position;
                goal = _player.position;
                float stars = PoliceDispatchManager.Instance != null ? PoliceDispatchManager.Instance.WantedStars : 1;
                desiredSpeed = Mathf.Lerp(chaseMaxSpeed * 0.70f, chaseMaxSpeed * (isInterceptorBike ? 1.15f : 1.0f), stars / 6f);
            }
            else if (CurrentState == PoliceUnitState.Searching)
            {
                goal = LastKnownPlayerPos;
                desiredSpeed = patrolSpeed * 1.45f;
                if (Vector3.Distance(transform.position, goal) < 10f)
                {
                    // Orbit search pattern near last known position
                    float ang = Time.time * 0.6f;
                    goal = LastKnownPlayerPos + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 18f;
                }
            }

            // Keep patrol cars out of steep favela hill (> 11m elevation) unless interceptor bike!
            if (!isInterceptorBike && goal.x > 105f)
            {
                goal.x = 100f;
            }

            Vector3 dir = goal - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.5f)
            {
                dir.Normalize();
                // Simple raycast obstacle avoidance
                if (Physics.Raycast(transform.position + Vector3.up * 0.8f, transform.forward, 8.5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    dir = (dir + transform.right * 1.3f).normalized;
                }
                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, targetRot, Time.fixedDeltaTime * turnSpeed));
            }

            // Drive forward & snap smoothly to ground height
            Vector3 vel = transform.forward * desiredSpeed;
            vel.y = _rb.linearVelocity.y;
            _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, vel, Time.fixedDeltaTime * 3.5f);

            // Spin wheels visually
            if (_wheelTransforms != null)
            {
                float spinDeg = desiredSpeed * Time.fixedDeltaTime * Mathf.Rad2Deg / 0.33f;
                foreach (var w in _wheelTransforms)
                {
                    if (w != null) w.Rotate(spinDeg, 0f, 0f, Space.Self);
                }
            }

            // Unstick check
            _stuckTimer += Time.fixedDeltaTime;
            if (_stuckTimer > 2.5f)
            {
                if (Vector3.Distance(transform.position, _lastPos) < 1.2f)
                {
                    _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, 75f, 0f));
                }
                _lastPos = transform.position;
                _stuckTimer = 0f;
            }
        }
    }
}
