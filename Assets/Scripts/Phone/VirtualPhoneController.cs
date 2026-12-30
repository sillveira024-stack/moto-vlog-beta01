using UnityEngine;
using UnityEngine.UI;
using MotoVlogBeta.Core;
using MotoVlogBeta.Vehicles;
using MotoVlogBeta.Police;
using MotoVlogBeta.World;

namespace MotoVlogBeta.Phone
{
    public class VirtualPhoneController : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        private RectTransform _phonePanel;
        private CanvasGroup _phoneCanvasGroup;
        private GameObject _homeScreen;
        private GameObject _motoTubeScreen;
        private GameObject _gpsScreen;
        private GameObject _zapScreen;
        private GameObject _climaScreen;

        private Text _clockHeaderTxt;
        private Text _motoTubeStatsTxt;
        private Text _zapLogTxt;
        private RectTransform _gpsPlayerDot;
        private RectTransform _gpsMapArea;
        private readonly RectTransform[] _gpsPoliceDots = new RectTransform[8];

        private AudioSource _uiAudio;
        private AudioClip _notifClip;
        private AudioClip _clickClip;
        private float _animT;
        private MotorcyclePhysics _playerBike;
        private MotorcycleCameraController _camCtrl;
        private GameObject _hudRoot;

        public void Initialize(Transform parentCanvas, MotorcyclePhysics bike, MotorcycleCameraController cam, GameObject hudRoot)
        {
            _playerBike = bike;
            _camCtrl = cam;
            _hudRoot = hudRoot;

            _uiAudio = gameObject.AddComponent<AudioSource>();
            _uiAudio.spatialBlend = 0f;
            var cat = MotoVlogAssetCatalog.Get();
            if (cat != null)
            {
                _notifClip = cat.phoneNotification;
                _clickClip = cat.uiClick;
            }

            BuildPhoneUI(parentCanvas);
            SetOpen(false, instant: true);
        }

        private void BuildPhoneUI(Transform parent)
        {
            var rootGo = new GameObject("VirtualPhone_Device");
            rootGo.transform.SetParent(parent, false);
            _phonePanel = rootGo.AddComponent<RectTransform>();
            _phonePanel.anchorMin = new Vector2(0.5f, 0.5f);
            _phonePanel.anchorMax = new Vector2(0.5f, 0.5f);
            _phonePanel.sizeDelta = new Vector2(360f, 640f);
            _phonePanel.anchoredPosition = new Vector2(0f, -720f);

            _phoneCanvasGroup = rootGo.AddComponent<CanvasGroup>();

            // Sleek titanium bezel
            var bezelImg = rootGo.AddComponent<Image>();
            bezelImg.color = new Color(0.06f, 0.07f, 0.09f, 0.98f);
            var outline = rootGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.10f, 0.55f, 1.0f, 0.85f);
            outline.effectDistance = new Vector2(3f, -3f);

            // Screen inner container
            var screenGo = CreateRect("PhoneScreen", rootGo.transform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
            screenGo.AddComponent<Image>().color = new Color(0.07f, 0.09f, 0.14f, 1f);

            // Top status bar
            var statusBar = CreateRect("StatusBar", screenGo.transform, new Vector2(0f, 0.92f), new Vector2(1f, 1f));
            statusBar.AddComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.95f);
            _clockHeaderTxt = CreateText("ClockTxt", statusBar.transform, "14:30  |  4G  |  94%", 16, TextAnchor.MiddleCenter, Color.white);

            // Close / Home navigation bar at bottom
            var navBar = CreateRect("NavBar", screenGo.transform, new Vector2(0f, 0f), new Vector2(1f, 0.10f));
            navBar.AddComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.95f);
            CreateNavButton("Voltar", navBar.transform, new Vector2(0.04f, 0.15f), new Vector2(0.48f, 0.85f), new Color(0.16f, 0.22f, 0.34f), () => ShowApp(_homeScreen));
            CreateNavButton("Fechar", navBar.transform, new Vector2(0.52f, 0.15f), new Vector2(0.96f, 0.85f), new Color(0.75f, 0.16f, 0.20f), () => SetOpen(false));

            // Content area
            var content = CreateRect("AppContent", screenGo.transform, new Vector2(0.02f, 0.11f), new Vector2(0.98f, 0.91f));

            BuildHomeScreen(content.transform);
            BuildMotoTubeScreen(content.transform);
            BuildGpsScreen(content.transform);
            BuildZapScreen(content.transform);
            BuildClimaScreen(content.transform);

            ShowApp(_homeScreen);
        }

        private void BuildHomeScreen(Transform parent)
        {
            _homeScreen = CreateRect("HomeScreen", parent, Vector2.zero, Vector2.one);
            CreateText("WallpaperTitle", _homeScreen.transform, "MOTOVLOG OS", 22, TextAnchor.UpperCenter, new Color(0.25f, 0.72f, 1f), new Vector2(0f, 0.78f), new Vector2(1f, 0.96f));

            CreateAppIcon(_homeScreen.transform, "MotoTube", new Color(0.86f, 0.14f, 0.18f), new Vector2(0.08f, 0.56f), new Vector2(0.46f, 0.78f), () => { RefreshMotoTube(); ShowApp(_motoTubeScreen); });
            CreateAppIcon(_homeScreen.transform, "Mapa GPS", new Color(0.14f, 0.58f, 0.32f), new Vector2(0.54f, 0.56f), new Vector2(0.92f, 0.78f), () => ShowApp(_gpsScreen));
            CreateAppIcon(_homeScreen.transform, "MotoZap", new Color(0.10f, 0.65f, 0.45f), new Vector2(0.08f, 0.30f), new Vector2(0.46f, 0.52f), () => { RefreshZap(); ShowApp(_zapScreen); });
            CreateAppIcon(_homeScreen.transform, "Clima/Hora", new Color(0.18f, 0.46f, 0.88f), new Vector2(0.54f, 0.30f), new Vector2(0.92f, 0.52f), () => ShowApp(_climaScreen));
            CreateAppIcon(_homeScreen.transform, "Trocar Câmera", new Color(0.48f, 0.28f, 0.78f), new Vector2(0.08f, 0.05f), new Vector2(0.46f, 0.26f), () => { _camCtrl?.CycleCameraMode(); PlayClick(); });
            CreateAppIcon(_homeScreen.transform, "Modo Vlog (HUD)", new Color(0.82f, 0.50f, 0.10f), new Vector2(0.54f, 0.05f), new Vector2(0.92f, 0.26f), () =>
            {
                if (_hudRoot != null) _hudRoot.SetActive(!_hudRoot.activeSelf);
                PlayClick();
            });
        }

        private void BuildMotoTubeScreen(Transform parent)
        {
            _motoTubeScreen = CreateRect("MotoTubeScreen", parent, Vector2.zero, Vector2.one);
            CreateText("MTHeader", _motoTubeScreen.transform, "MOTOTUBE BRASIL", 21, TextAnchor.UpperCenter, new Color(1f, 0.25f, 0.25f), new Vector2(0f, 0.84f), new Vector2(1f, 0.98f));
            _motoTubeStatsTxt = CreateText("MTStats", _motoTubeScreen.transform, "", 17, TextAnchor.MiddleCenter, Color.white, new Vector2(0.06f, 0.26f), new Vector2(0.94f, 0.82f));
            CreateNavButton("Publicar Clipe do Rolê", _motoTubeScreen.transform, new Vector2(0.10f, 0.06f), new Vector2(0.90f, 0.20f), new Color(0.85f, 0.15f, 0.20f), () =>
            {
                GameManager.Instance?.RecordWheelieHighlight(Mathf.Max(8f, _playerBike != null ? _playerBike.SpeedKmh * 0.2f : 12f));
                RefreshMotoTube();
                PlayNotif();
            });
        }

        private void BuildGpsScreen(Transform parent)
        {
            _gpsScreen = CreateRect("GPSScreen", parent, Vector2.zero, Vector2.one);
            CreateText("GPSHeader", _gpsScreen.transform, "GPS CIDADE BRASIL", 19, TextAnchor.UpperCenter, new Color(0.3f, 0.95f, 0.55f), new Vector2(0f, 0.88f), new Vector2(1f, 0.99f));

            var mapGo = CreateRect("GPSMapArea", _gpsScreen.transform, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.85f));
            mapGo.AddComponent<Image>().color = new Color(0.11f, 0.15f, 0.18f, 1f);
            _gpsMapArea = mapGo.GetComponent<RectTransform>();

            // Zone markers (Favela east, dirt NW, Garage center)
            CreateMapMarker(mapGo.transform, "Favela", new Vector2(0.78f, 0.50f), new Color(0.95f, 0.55f, 0.20f), 14f);
            CreateMapMarker(mapGo.transform, "Terra", new Vector2(0.20f, 0.78f), new Color(0.65f, 0.40f, 0.22f), 14f);
            CreateMapMarker(mapGo.transform, "Oficina", new Vector2(0.45f, 0.46f), new Color(0.20f, 0.75f, 1.0f), 14f);

            // Player dot
            _gpsPlayerDot = CreateMapMarker(mapGo.transform, "Player", new Vector2(0.5f, 0.5f), new Color(0.15f, 1.0f, 0.35f), 12f);

            for (int i = 0; i < _gpsPoliceDots.Length; i++)
            {
                _gpsPoliceDots[i] = CreateMapMarker(mapGo.transform, $"Cop{i}", new Vector2(0.5f, 0.5f), new Color(1.0f, 0.2f, 0.2f), 9f);
                _gpsPoliceDots[i].gameObject.SetActive(false);
            }

            CreateText("GPSLegend", _gpsScreen.transform, "Verde: Você | Azul: Oficina | Laranja: Morro/Esconderijos | Vermelho: PM", 12, TextAnchor.MiddleCenter, new Color(0.8f, 0.85f, 0.9f), new Vector2(0.03f, 0.01f), new Vector2(0.97f, 0.13f));
        }

        private void BuildZapScreen(Transform parent)
        {
            _zapScreen = CreateRect("MotoZapScreen", parent, Vector2.zero, Vector2.one);
            CreateText("ZapHeader", _zapScreen.transform, "MOTOZAP — GRUPO DO GRAU", 18, TextAnchor.UpperCenter, new Color(0.2f, 0.9f, 0.55f), new Vector2(0f, 0.86f), new Vector2(1f, 0.98f));
            _zapLogTxt = CreateText("ZapMsgs", _zapScreen.transform, "", 15, TextAnchor.UpperLeft, Color.white, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.84f));
        }

        private void BuildClimaScreen(Transform parent)
        {
            _climaScreen = CreateRect("ClimaScreen", parent, Vector2.zero, Vector2.one);
            CreateText("ClimaHeader", _climaScreen.transform, "CLIMA & HORÁRIO", 19, TextAnchor.UpperCenter, new Color(0.4f, 0.82f, 1f), new Vector2(0f, 0.86f), new Vector2(1f, 0.98f));

            CreateNavButton("Sol / Dia (14:00)", _climaScreen.transform, new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.82f), new Color(0.85f, 0.58f, 0.12f), () => SetTimeAndWeather(14f, WeatherPreset.Ensolarado));
            CreateNavButton("Pôr do Sol (17:45)", _climaScreen.transform, new Vector2(0.08f, 0.50f), new Vector2(0.92f, 0.64f), new Color(0.82f, 0.34f, 0.16f), () => SetTimeAndWeather(17.75f, WeatherPreset.Nublado));
            CreateNavButton("Noite Urbana (22:30)", _climaScreen.transform, new Vector2(0.08f, 0.32f), new Vector2(0.92f, 0.46f), new Color(0.14f, 0.24f, 0.52f), () => SetTimeAndWeather(22.5f, WeatherPreset.Ensolarado));
            CreateNavButton("Tempestade / Chuva", _climaScreen.transform, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.28f), new Color(0.16f, 0.42f, 0.62f), () => SetTimeAndWeather(16f, WeatherPreset.Tempestade));
        }

        private void SetTimeAndWeather(float hour, WeatherPreset weather)
        {
            if (DayNightWeatherController.Instance != null)
            {
                DayNightWeatherController.Instance.timeOfDay = hour;
                DayNightWeatherController.Instance.ApplyWeather(weather);
            }
            PlayClick();
        }

        private void RefreshMotoTube()
        {
            var s = GameManager.Instance != null ? GameManager.Instance.Settings : new GameSettingsData();
            string bikeName = _playerBike != null && _playerBike.spec != null ? _playerBike.spec.displayName : "Moto";
            _motoTubeStatsTxt.text =
                $"CANAL: MOTOVLOG_BR\n\n" +
                $"Inscritos: {s.motovlogSubscribers:N0}\n" +
                $"Recorde no Grau: {s.bestWheelieMeters:F1} m\n" +
                $"Fugas da PM: {s.totalPoliceEscapes}\n\n" +
                $"Moto Atual:\n{bikeName}";
        }

        private void RefreshZap()
        {
            int stars = PoliceDispatchManager.Instance != null ? PoliceDispatchManager.Instance.WantedStars : 0;
            string statusLine = stars > 0
                ? $"[Lucas Grau]: MANO! Tá com {stars} estrelas! Sobe pro morro ou entra no esconderijo!"
                : "[Lucas Grau]: Pista limpa! Bora mandar aquele corte de giro na avenida!";
            string weatherLine = DayNightWeatherController.Instance != null && DayNightWeatherController.Instance.currentWeather >= WeatherPreset.ChuvaLeve
                ? "[Borracharia]: Asfalto molhado hein, cuidado no freio da frente!"
                : "[Oficina Zé]: Sua moto tá revisada, passa lá na garagem pra pintar ou mexer no escape!";
            _zapLogTxt.text = $"{statusLine}\n\n{weatherLine}\n\n[Rafa 1000]: Quem mandar o maior grau hoje ganha mais inscritos no MotoTube!";
        }

        private void ShowApp(GameObject target)
        {
            _homeScreen?.SetActive(target == _homeScreen);
            _motoTubeScreen?.SetActive(target == _motoTubeScreen);
            _gpsScreen?.SetActive(target == _gpsScreen);
            _zapScreen?.SetActive(target == _zapScreen);
            _climaScreen?.SetActive(target == _climaScreen);
            PlayClick();
        }

        public void TogglePhone()
        {
            SetOpen(!IsOpen);
        }

        public void SetOpen(bool open, bool instant = false)
        {
            IsOpen = open;
            if (open) PlayNotif();
            if (instant && _phonePanel != null)
            {
                _animT = open ? 1f : 0f;
                _phonePanel.anchoredPosition = open ? Vector2.zero : new Vector2(0f, -720f);
                if (_phoneCanvasGroup != null) _phoneCanvasGroup.alpha = open ? 1f : 0f;
                _phonePanel.gameObject.SetActive(open);
            }
            else if (_phonePanel != null)
            {
                if (open) _phonePanel.gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.P)) TogglePhone();

            if (_phonePanel != null)
            {
                float target = IsOpen ? 1f : 0f;
                _animT = Mathf.MoveTowards(_animT, target, Time.deltaTime * 6.5f);
                float eased = Mathf.SmoothStep(0f, 1f, _animT);
                _phonePanel.anchoredPosition = Vector2.Lerp(new Vector2(0f, -720f), Vector2.zero, eased);
                if (_phoneCanvasGroup != null) _phoneCanvasGroup.alpha = eased;
                if (!IsOpen && _animT <= 0.001f && _phonePanel.gameObject.activeSelf)
                {
                    _phonePanel.gameObject.SetActive(false);
                }
            }

            if (!IsOpen) return;

            if (_clockHeaderTxt != null && DayNightWeatherController.Instance != null)
            {
                _clockHeaderTxt.text = $"{DayNightWeatherController.Instance.GetFormattedClock()}  |  4G  |  94%";
            }

            // Live GPS map dots
            if (_gpsScreen != null && _gpsScreen.activeSelf && _gpsMapArea != null && _playerBike != null)
            {
                PositionOnMap(_gpsPlayerDot, _playerBike.transform.position);
                var units = PoliceDispatchManager.Instance != null ? PoliceDispatchManager.Instance.GetActiveUnits() : null;
                for (int i = 0; i < _gpsPoliceDots.Length; i++)
                {
                    if (units != null && i < units.Count && units[i] != null)
                    {
                        _gpsPoliceDots[i].gameObject.SetActive(true);
                        PositionOnMap(_gpsPoliceDots[i], units[i].transform.position);
                    }
                    else
                    {
                        _gpsPoliceDots[i].gameObject.SetActive(false);
                    }
                }
            }
        }

        private void PositionOnMap(RectTransform dot, Vector3 worldPos)
        {
            if (dot == null) return;
            float nx = Mathf.InverseLerp(-460f, 460f, worldPos.x);
            float ny = Mathf.InverseLerp(-460f, 460f, worldPos.z);
            dot.anchorMin = new Vector2(nx, ny);
            dot.anchorMax = new Vector2(nx, ny);
            dot.anchoredPosition = Vector2.zero;
        }

        private void PlayClick()
        {
            if (_uiAudio != null && _clickClip != null) _uiAudio.PlayOneShot(_clickClip, 0.65f);
        }

        private void PlayNotif()
        {
            if (_uiAudio != null && _notifClip != null) _uiAudio.PlayOneShot(_notifClip, 0.65f);
        }

        private static GameObject CreateRect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static Text CreateText(string name, Transform parent, string text, int size, TextAnchor align, Color color, Vector2? min = null, Vector2? max = null)
        {
            var go = CreateRect(name, parent, min ?? Vector2.zero, max ?? Vector2.one);
            var txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = text;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.fontStyle = FontStyle.Bold;
            return txt;
        }

        private static void CreateNavButton(string label, Transform parent, Vector2 min, Vector2 max, Color bg, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateRect("Btn_" + label, parent, min, max);
            go.AddComponent<Image>().color = bg;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateText("Txt", go.transform, label, 15, TextAnchor.MiddleCenter, Color.white);
        }

        private static void CreateAppIcon(Transform parent, string label, Color bg, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateRect("App_" + label, parent, min, max);
            go.AddComponent<Image>().color = bg;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateText("AppLabel", go.transform, label, 15, TextAnchor.MiddleCenter, Color.white);
        }

        private static RectTransform CreateMapMarker(Transform parent, string name, Vector2 normPos, Color col, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = normPos;
            rt.anchorMax = normPos;
            rt.sizeDelta = new Vector2(size, size);
            go.AddComponent<Image>().color = col;
            return rt;
        }
    }
}
