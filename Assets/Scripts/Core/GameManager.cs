using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MotoVlogBeta.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameSettingsData Settings { get; private set; } = new GameSettingsData();
        public event Action OnSettingsChanged;

        private string SavePath => Path.Combine(Application.persistentDataPath, "motovlog_beta_save.json");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Force landscape orientation on Android
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            LoadSettings();
            ApplyGraphicsAndAudio();
        }

        public static GameManager EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("MotoVlog_GameManager");
            return go.AddComponent<GameManager>();
        }

        public void LoadSettings()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    var loaded = JsonUtility.FromJson<GameSettingsData>(json);
                    if (loaded != null) Settings = loaded;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MotoVlogBeta] Falha ao carregar save: {e.Message}");
            }
            Settings.EnsureDefaultCustomizations();
        }

        public void SaveSettings()
        {
            try
            {
                Settings.EnsureDefaultCustomizations();
                string json = JsonUtility.ToJson(Settings, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MotoVlogBeta] Falha ao salvar configurações: {e.Message}");
            }
            ApplyGraphicsAndAudio();
            OnSettingsChanged?.Invoke();
        }

        public void ApplyGraphicsAndAudio()
        {
            int q = Mathf.Clamp(Settings.graphicsQuality, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            if (QualitySettings.names.Length > 0)
            {
                QualitySettings.SetQualityLevel(q, true);
            }
            Application.targetFrameRate = Settings.graphicsQuality >= 2 ? 60 : 30;
            AudioListener.volume = Mathf.Clamp01(Settings.masterVolume);
        }

        public void LoadSceneByName(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public void RecordWheelieHighlight(float meters)
        {
            if (meters > Settings.bestWheelieMeters)
            {
                Settings.bestWheelieMeters = meters;
            }
            Settings.motovlogSubscribers += Mathf.Max(5, Mathf.RoundToInt(meters * 1.8f));
            SaveSettings();
        }

        public void RecordPoliceEscape(int starsEvaded)
        {
            Settings.totalPoliceEscapes += 1;
            Settings.motovlogSubscribers += starsEvaded * 120;
            SaveSettings();
        }
    }
}
