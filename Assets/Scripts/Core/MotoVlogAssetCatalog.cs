using System;
using System.Collections.Generic;
using UnityEngine;

namespace MotoVlogBeta.Core
{
    [Serializable]
    public class EngineAudioSet
    {
        public string prefix;
        public AudioClip idle;
        public AudioClip low;
        public AudioClip mid;
        public AudioClip high;
        public AudioClip revLimiter;
        public AudioClip decel;
    }

    [CreateAssetMenu(fileName = "MotoVlogAssetCatalog", menuName = "MotoVlog Beta/Asset Catalog")]
    public class MotoVlogAssetCatalog : ScriptableObject
    {
        private static MotoVlogAssetCatalog _cached;
        public static MotoVlogAssetCatalog Get()
        {
            if (_cached == null)
            {
                _cached = Resources.Load<MotoVlogAssetCatalog>("MotoVlogAssetCatalog");
            }
            return _cached;
        }

        [Header("Official Branding & UI")]
        public Texture2D officialIconTexture;
        public Texture2D officialIconNormal;
        public Texture2D unitySplashMark;
        public Texture2D speedometerDial;

        [Header("Vehicles & Rider Prefabs")]
        public GameObject[] motorcyclePrefabs = new GameObject[5]; // 0=AfricaTwin..4=Mobilete
        public GameObject riderPrefab;
        public GameObject policeCarPrefab;
        public GameObject policeMotoPrefab;
        public GameObject introIconStagePrefab;

        [Header("Environment & Weather")]
        public Material skyDayMat;
        public Material skySunsetMat;
        public Material skyNightMat;
        public Material skyStormMat;
        public Material roadAsphaltMat;
        public Texture2D dryAsphaltAlbedo;
        public Texture2D wetAsphaltAlbedo;
        public Texture2D dryAsphaltMetGloss;
        public Texture2D wetAsphaltMetGloss;

        [Header("Audio Assets")]
        public List<EngineAudioSet> engineAudioSets = new List<EngineAudioSet>();
        public AudioClip[] exhaustBackfires;
        public AudioClip tireAsphaltSkid;
        public AudioClip tireDirtGravel;
        public AudioClip bikeImpactCrash;
        public AudioClip tailScrapeSparks;
        public AudioClip policeSirenWail;
        public AudioClip policeSirenYelp;
        public AudioClip policeRadioSquelch;
        public AudioClip policeBustedSting;
        public AudioClip cityAmbienceDay;
        public AudioClip cityAmbienceNight;
        public AudioClip rainHeavyLoop;
        public AudioClip windSpeedLoop;
        public AudioClip thunderClap;
        public AudioClip introWhoosh;
        public AudioClip menuGarageTheme;
        public AudioClip uiClick;
        public AudioClip phoneNotification;

        public GameObject GetMotorcyclePrefab(int index)
        {
            if (motorcyclePrefabs != null && index >= 0 && index < motorcyclePrefabs.Length)
                return motorcyclePrefabs[index];
            return null;
        }

        public EngineAudioSet GetEngineAudioSet(string prefix)
        {
            if (engineAudioSets == null) return null;
            for (int i = 0; i < engineAudioSets.Count; i++)
            {
                if (engineAudioSets[i] != null && string.Equals(engineAudioSets[i].prefix, prefix, StringComparison.OrdinalIgnoreCase))
                    return engineAudioSets[i];
            }
            return null;
        }
    }
}
