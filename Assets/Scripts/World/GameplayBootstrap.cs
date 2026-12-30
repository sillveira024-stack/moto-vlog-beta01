using UnityEngine;
using MotoVlogBeta.Core;
using MotoVlogBeta.Vehicles;
using MotoVlogBeta.Player;
using MotoVlogBeta.Audio;
using MotoVlogBeta.Police;
using MotoVlogBeta.UI;

namespace MotoVlogBeta.World
{
    public class GameplayBootstrap : MonoBehaviour
    {
        [Header("Scene Spawn Points")]
        public Transform playerSpawnPoint;
        public DayNightWeatherController weatherController;
        public PoliceDispatchManager policeDispatch;

        private void Awake()
        {
            GameManager.EnsureExists();
        }

        private void Start()
        {
            EnsureWorldCollidersAndLights();

            Vector3 spawnPos = playerSpawnPoint != null ? playerSpawnPoint.position : new Vector3(-2f, 0.35f, -15f);
            Quaternion spawnRot = playerSpawnPoint != null ? playerSpawnPoint.rotation : Quaternion.identity;

            var bike = SpawnPlayerMotorcycle(spawnPos, spawnRot);

            var mainCam = Camera.main;
            MotorcycleCameraController camCtrl = null;
            if (mainCam != null)
            {
                camCtrl = mainCam.GetComponent<MotorcycleCameraController>();
                if (camCtrl == null) camCtrl = mainCam.gameObject.AddComponent<MotorcycleCameraController>();
                Transform headAnchor = FindChildByName(bike.transform, "Head");
                camCtrl.SetTarget(bike, headAnchor);
            }

            if (policeDispatch == null) policeDispatch = FindAnyObjectByType<PoliceDispatchManager>();
            if (policeDispatch == null)
            {
                var pdGo = new GameObject("PoliceDispatchManager");
                policeDispatch = pdGo.AddComponent<PoliceDispatchManager>();
            }
            policeDispatch.SetPlayerBike(bike);

            var hudGo = new GameObject("GameplayHUD_Controller");
            var hud = hudGo.AddComponent<GameplayHUDController>();
            hud.Initialize(bike, camCtrl, spawnPos);
        }

        private void EnsureWorldCollidersAndLights()
        {
            if (weatherController == null) weatherController = FindAnyObjectByType<DayNightWeatherController>();

            foreach (var mf in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                if (mf.GetComponentInParent<MotorcyclePhysics>() != null) continue;
                if (mf.GetComponentInParent<PolicePatrolUnit>() != null) continue;
                if (mf.GetComponent<Collider>() == null)
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }

            if (weatherController != null)
            {
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (l != null && l.type == LightType.Point && l.gameObject.name.Contains("StreetLamp"))
                    {
                        weatherController.RegisterStreetLight(l);
                    }
                }
            }
        }

        private MotorcyclePhysics SpawnPlayerMotorcycle(Vector3 pos, Quaternion rot)
        {
            int idx = GameManager.Instance != null ? GameManager.Instance.Settings.selectedBikeIndex : 0;
            var spec = MotorcycleCatalog.CreateRuntimeSpec((MotorcycleId)idx);

            var bikeRoot = new GameObject($"Player_{spec.id}");
            bikeRoot.transform.SetPositionAndRotation(pos, rot);

            var rb = bikeRoot.AddComponent<Rigidbody>();
            rb.mass = spec.massKg;

            var bodyColGo = new GameObject("ChassisCollider");
            bodyColGo.transform.SetParent(bikeRoot.transform, false);
            var box = bodyColGo.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.72f, 0.0f);
            box.size = new Vector3(0.46f, 0.62f, 1.38f);

            // Instantiate detailed 3D FBX visual
            var cat = MotoVlogAssetCatalog.Get();
            var modelPrefab = cat != null ? cat.GetMotorcyclePrefab(idx) : null;
            GameObject visualObj;
            if (modelPrefab != null)
            {
                visualObj = Instantiate(modelPrefab, bikeRoot.transform);
                visualObj.name = "VisualRoot";
                visualObj.transform.localPosition = Vector3.zero;
                visualObj.transform.localRotation = Quaternion.identity;
            }
            else
            {
                visualObj = new GameObject("VisualRoot");
                visualObj.transform.SetParent(bikeRoot.transform, false);
            }

            // Create physical WheelColliders matching exact front/rear wheel visual coordinates
            Transform frontVis = FindChildByName(visualObj.transform, "Wheel_Front");
            Transform rearVis = FindChildByName(visualObj.transform, "Wheel_Rear");

            Vector3 frontLocal = frontVis != null ? bikeRoot.transform.InverseTransformPoint(frontVis.position) : new Vector3(0f, 0.32f, 0.72f);
            Vector3 rearLocal = rearVis != null ? bikeRoot.transform.InverseTransformPoint(rearVis.position) : new Vector3(0f, 0.32f, -0.72f);

            var wcFront = CreateWheelCollider("WheelCollider_Front", bikeRoot.transform, new Vector3(0f, frontLocal.y + spec.suspensionTravel * 0.4f, frontLocal.z), Mathf.Max(0.24f, frontLocal.y));
            var wcRear = CreateWheelCollider("WheelCollider_Rear", bikeRoot.transform, new Vector3(0f, rearLocal.y + spec.suspensionTravel * 0.4f, rearLocal.z), Mathf.Max(0.24f, rearLocal.y));

            var phys = bikeRoot.AddComponent<MotorcyclePhysics>();
            phys.spec = spec;
            phys.visualRoot = visualObj.transform;
            phys.frontWheelCollider = wcFront;
            phys.rearWheelCollider = wcRear;

            // Attach detailed articulated Rider
            var riderPrefab = cat != null ? cat.riderPrefab : null;
            if (riderPrefab != null)
            {
                var riderGo = Instantiate(riderPrefab, visualObj.transform);
                riderGo.name = "Rider_Realistic";
                riderGo.transform.localPosition = Vector3.zero;
                riderGo.transform.localRotation = Quaternion.identity;
                var pose = riderGo.AddComponent<RiderPoseController>();
                pose.bike = phys;
            }

            // Particle FX (Exhaust Flames, Dirt Dust, Tail Scrape Sparks)
            Transform exTip = FindChildByName(visualObj.transform, "ExhaustTip");
            phys.exhaustFlameFx = CreateParticleFx("ExhaustFlameFX", exTip != null ? exTip : visualObj.transform, new Color(1f, 0.48f, 0.10f), 0.14f, 6f, false);
            phys.dirtDustFx = CreateParticleFx("DirtDustFX", bikeRoot.transform, new Color(0.55f, 0.32f, 0.18f, 0.5f), 0.45f, 3.2f, true);
            phys.tailScrapeSparksFx = CreateParticleFx("TailSparksFX", visualObj.transform, new Color(1f, 0.78f, 0.25f), 0.08f, 9f, true);
            phys.tailScrapeSparksFx.transform.localPosition = new Vector3(0f, 0.6f, -0.9f);

            phys.Initialize(spec);

            // Audio & Customization
            var aud = bikeRoot.AddComponent<MotorcycleAudioController>();
            aud.LoadClipsForSpec(spec);

            var customizer = bikeRoot.AddComponent<MotorcycleCustomizer>();
            if (GameManager.Instance != null)
            {
                customizer.ApplyCustomization(GameManager.Instance.Settings.GetCustomization(idx));
            }

            return phys;
        }

        private static WheelCollider CreateWheelCollider(string name, Transform parent, Vector3 localPos, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var wc = go.AddComponent<WheelCollider>();
            wc.radius = radius;
            wc.mass = 18f;
            return wc;
        }

        private static ParticleSystem CreateParticleFx(string name, Transform parent, Color col, float size, float speed, bool looping)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = looping;
            main.playOnAwake = false;
            main.startLifetime = 0.35f;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = col;
            var em = ps.emission;
            em.enabled = looping;
            em.rateOverTime = looping ? 35f : 0f;
            ps.Stop();
            return ps;
        }

        private static Transform FindChildByName(Transform root, string target)
        {
            if (root == null) return null;
            if (root.name == target) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildByName(root.GetChild(i), target);
                if (found != null) return found;
            }
            return null;
        }
    }
}
