using System.Collections.Generic;
using UnityEngine;
using MotoVlogBeta.Core;

namespace MotoVlogBeta.World
{
    public class DayNightWeatherController : MonoBehaviour
    {
        public static DayNightWeatherController Instance { get; private set; }

        [Header("Cycle Settings")]
        [Range(0f, 24f)] public float timeOfDay = 14.5f;
        public float dayDurationSeconds = 420f; // 7 min full cycle
        public bool autoCycle = true;
        public WeatherPreset currentWeather = WeatherPreset.Ensolarado;

        [Header("Scene References")]
        public Light sunLight;
        public Material skyDayMat;
        public Material skySunsetMat;
        public Material skyNightMat;
        public Material skyStormMat;
        public Material roadAsphaltMaterial;
        public Texture2D dryAsphaltAlbedo;
        public Texture2D wetAsphaltAlbedo;
        public Texture2D dryAsphaltMetGloss;
        public Texture2D wetAsphaltMetGloss;

        private readonly List<Light> _streetLights = new List<Light>();
        private ParticleSystem _rainParticles;
        private AudioSource _ambienceAudio;
        private AudioSource _rainAudio;
        private AudioSource _thunderAudio;
        private AudioClip _dayAmbClip;
        private AudioClip _nightAmbClip;
        private AudioClip _rainClip;
        private AudioClip _thunderClip;
        private float _thunderTimer = 14f;
        private float _lightningFlash;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                timeOfDay = GameManager.Instance.Settings.preferredTimeOfDay;
                currentWeather = GameManager.Instance.Settings.preferredWeather;
                autoCycle = GameManager.Instance.Settings.autoDayNightCycle;
            }

            var cat = MotoVlogAssetCatalog.Get();
            if (cat != null)
            {
                if (skyDayMat == null) skyDayMat = cat.skyDayMat;
                if (skySunsetMat == null) skySunsetMat = cat.skySunsetMat;
                if (skyNightMat == null) skyNightMat = cat.skyNightMat;
                if (skyStormMat == null) skyStormMat = cat.skyStormMat;
                if (roadAsphaltMaterial == null) roadAsphaltMaterial = cat.roadAsphaltMat;
                if (dryAsphaltAlbedo == null) dryAsphaltAlbedo = cat.dryAsphaltAlbedo;
                if (wetAsphaltAlbedo == null) wetAsphaltAlbedo = cat.wetAsphaltAlbedo;
                if (dryAsphaltMetGloss == null) dryAsphaltMetGloss = cat.dryAsphaltMetGloss;
                if (wetAsphaltMetGloss == null) wetAsphaltMetGloss = cat.wetAsphaltMetGloss;

                _dayAmbClip = cat.cityAmbienceDay;
                _nightAmbClip = cat.cityAmbienceNight;
                _rainClip = cat.rainHeavyLoop;
                _thunderClip = cat.thunderClap;
            }

            _ambienceAudio = Create2DLoop("CityAmbienceAudio");
            _rainAudio = Create2DLoop("RainAudio");
            var tGo = new GameObject("ThunderAudio");
            tGo.transform.SetParent(transform, false);
            _thunderAudio = tGo.AddComponent<AudioSource>();

            BuildRainParticleSystem();
            ApplyWeather(currentWeather);
        }

        private AudioSource Create2DLoop(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.loop = true;
            s.spatialBlend = 0f;
            return s;
        }

        public void RegisterStreetLight(Light l)
        {
            if (l != null && !_streetLights.Contains(l)) _streetLights.Add(l);
        }

        private void BuildRainParticleSystem()
        {
            var go = new GameObject("RainWeatherFX");
            go.transform.SetParent(transform, false);
            _rainParticles = go.AddComponent<ParticleSystem>();
            var main = _rainParticles.main;
            main.loop = true;
            main.maxParticles = 1400;
            main.startLifetime = 0.75f;
            main.startSpeed = 24f;
            main.startSize = 0.045f;
            main.startColor = new Color(0.75f, 0.85f, 0.96f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var shape = _rainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 1f, 36f);

            var rend = _rainParticles.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 6.5f;
            _rainParticles.Stop();
        }

        public void ApplyWeather(WeatherPreset weather)
        {
            currentWeather = weather;
            if (GameManager.Instance != null) GameManager.Instance.Settings.preferredWeather = weather;

            bool raining = weather == WeatherPreset.ChuvaLeve || weather == WeatherPreset.Tempestade;
            if (_rainParticles != null)
            {
                var em = _rainParticles.emission;
                em.rateOverTime = weather == WeatherPreset.Tempestade ? 950f : (weather == WeatherPreset.ChuvaLeve ? 420f : 0f);
                if (raining && !_rainParticles.isPlaying) _rainParticles.Play();
                else if (!raining && _rainParticles.isPlaying) _rainParticles.Stop();
            }

            // Wet asphalt reflection boost during rain
            if (roadAsphaltMaterial != null)
            {
                if (raining && wetAsphaltAlbedo != null)
                {
                    roadAsphaltMaterial.SetTexture("_BaseMap", wetAsphaltAlbedo);
                    if (wetAsphaltMetGloss != null) roadAsphaltMaterial.SetTexture("_MetallicGlossMap", wetAsphaltMetGloss);
                    roadAsphaltMaterial.SetFloat("_Smoothness", 0.88f);
                }
                else if (dryAsphaltAlbedo != null)
                {
                    roadAsphaltMaterial.SetTexture("_BaseMap", dryAsphaltAlbedo);
                    if (dryAsphaltMetGloss != null) roadAsphaltMaterial.SetTexture("_MetallicGlossMap", dryAsphaltMetGloss);
                    roadAsphaltMaterial.SetFloat("_Smoothness", 0.25f);
                }
            }
        }

        private void Update()
        {
            if (autoCycle && dayDurationSeconds > 10f)
            {
                timeOfDay = (timeOfDay + (24f / dayDurationSeconds) * Time.deltaTime) % 24f;
            }

            // Keep rain centered above active camera
            if (_rainParticles != null && Camera.main != null)
            {
                Vector3 camPos = Camera.main.transform.position;
                _rainParticles.transform.position = camPos + Camera.main.transform.forward * 10f + Vector3.up * 13f;
                _rainParticles.transform.rotation = Quaternion.Euler(96f, 0f, 0f);
            }

            UpdateLightingAndSky();
            UpdateWeatherAudio();
        }

        private void UpdateLightingAndSky()
        {
            float sunAngle = (timeOfDay / 24f) * 360f - 90f;
            bool isNight = timeOfDay < 6.0f || timeOfDay > 18.8f;
            bool isSunset = (timeOfDay >= 17.0f && timeOfDay <= 18.8f) || (timeOfDay >= 5.5f && timeOfDay <= 7.2f);
            bool stormy = currentWeather == WeatherPreset.Tempestade || currentWeather == WeatherPreset.ChuvaLeve;

            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(isNight ? 35f : Mathf.Clamp(sunAngle, 8f, 172f), 150f, 0f);
                float baseInt = isNight ? 0.25f : (isSunset ? 0.95f : 1.45f);
                if (stormy) baseInt *= 0.52f;
                if (_lightningFlash > 0f)
                {
                    _lightningFlash -= Time.deltaTime * 5f;
                    baseInt += Mathf.Max(0f, _lightningFlash) * 2.5f;
                }
                sunLight.intensity = baseInt;
                sunLight.color = isNight
                    ? new Color(0.32f, 0.45f, 0.72f)
                    : (isSunset ? new Color(1.0f, 0.62f, 0.34f) : (stormy ? new Color(0.68f, 0.74f, 0.82f) : new Color(1.0f, 0.96f, 0.88f)));
            }

            // Ambient lighting & Fog
            RenderSettings.ambientLight = isNight
                ? new Color(0.08f, 0.10f, 0.16f)
                : (isSunset ? new Color(0.36f, 0.24f, 0.22f) : (stormy ? new Color(0.24f, 0.27f, 0.32f) : new Color(0.42f, 0.46f, 0.52f)));

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = stormy ? 0.0065f : (isNight ? 0.0038f : 0.0020f);
            RenderSettings.fogColor = isNight ? new Color(0.04f, 0.05f, 0.09f) : (stormy ? new Color(0.28f, 0.32f, 0.38f) : new Color(0.64f, 0.75f, 0.88f));

            // Skybox selection
            Material targetSky = stormy && skyStormMat != null ? skyStormMat
                : (isNight && skyNightMat != null ? skyNightMat
                : (isSunset && skySunsetMat != null ? skySunsetMat : skyDayMat));
            if (targetSky != null && RenderSettings.skybox != targetSky)
            {
                RenderSettings.skybox = targetSky;
            }

            // Urban street lights toggle ON automatically at dusk/night or heavy storm
            bool streetLampsOn = timeOfDay < 6.4f || timeOfDay > 18.0f || currentWeather == WeatherPreset.Tempestade;
            for (int i = 0; i < _streetLights.Count; i++)
            {
                if (_streetLights[i] != null) _streetLights[i].enabled = streetLampsOn;
            }
        }

        private void UpdateWeatherAudio()
        {
            float ambVol = GameManager.Instance != null ? GameManager.Instance.Settings.ambientVolume : 0.7f;
            bool isNight = timeOfDay < 6.0f || timeOfDay > 18.8f;

            if (_ambienceAudio != null)
            {
                AudioClip desiredAmb = isNight ? _nightAmbClip : _dayAmbClip;
                if (desiredAmb != null && _ambienceAudio.clip != desiredAmb)
                {
                    _ambienceAudio.clip = desiredAmb;
                    _ambienceAudio.Play();
                }
                _ambienceAudio.volume = 0.45f * ambVol;
            }

            bool raining = currentWeather == WeatherPreset.ChuvaLeve || currentWeather == WeatherPreset.Tempestade;
            if (_rainAudio != null)
            {
                if (_rainClip != null && _rainAudio.clip != _rainClip)
                {
                    _rainAudio.clip = _rainClip;
                    _rainAudio.Play();
                }
                float targetRainVol = currentWeather == WeatherPreset.Tempestade ? 0.75f * ambVol : (raining ? 0.38f * ambVol : 0f);
                _rainAudio.volume = Mathf.Lerp(_rainAudio.volume, targetRainVol, Time.deltaTime * 2f);
            }

            if (currentWeather == WeatherPreset.Tempestade)
            {
                _thunderTimer -= Time.deltaTime;
                if (_thunderTimer <= 0f)
                {
                    _thunderTimer = Random.Range(12f, 26f);
                    _lightningFlash = 1.0f;
                    if (_thunderAudio != null && _thunderClip != null) _thunderAudio.PlayOneShot(_thunderClip, 0.8f * ambVol);
                }
            }
        }

        public string GetFormattedClock()
        {
            int hrs = Mathf.FloorToInt(timeOfDay) % 24;
            int mins = Mathf.FloorToInt((timeOfDay - Mathf.Floor(timeOfDay)) * 60f);
            return $"{hrs:00}:{mins:00}";
        }
    }
}
