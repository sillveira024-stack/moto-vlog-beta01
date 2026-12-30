using UnityEngine;
using UnityEngine.UI;
using MotoVlogBeta.Core;
using MotoVlogBeta.Vehicles;
using MotoVlogBeta.Player;
using MotoVlogBeta.Police;
using MotoVlogBeta.Phone;
using MotoVlogBeta.World;

namespace MotoVlogBeta.UI
{
    public class GameplayHUDController : MonoBehaviour
    {
        private MotorcyclePhysics _bike;
        private MotorcycleCameraController _camCtrl;
        private MobileInputController _inputCtrl;
        private VirtualPhoneController _phoneCtrl;

        private GameObject _hudContentRoot;
        private Text _speedTxt;
        private Text _gearRpmTxt;
        private Text _wheelieBannerTxt;
        private Text _clockTxt;
        private Text _camBtnTxt;
        private Text _policeStatusTxt;
        private Image _rpmFillBar;
        private Image _escapeProgressBar;
        private Image _captureWarningBar;
        private GameObject _capturePanel;
        private GameObject _bustedModal;
        private GameObject _pauseModal;
        private readonly Image[] _starIcons = new Image[6];

        private float _escapeBannerTimer;
        private Text _toastTxt;

        public void Initialize(MotorcyclePhysics bike, MotorcycleCameraController camCtrl, Vector3 garageSpawnPos)
        {
            _bike = bike;
            _camCtrl = camCtrl;

            var canvasGo = new GameObject("GameplayHUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            _hudContentRoot = CreateRect("HUD_Content", canvasGo.transform, Vector2.zero, Vector2.one);
            _inputCtrl = canvasGo.AddComponent<MobileInputController>();
            _inputCtrl.targetBike = bike;

            BuildTopBar(_hudContentRoot.transform);
            BuildSpeedometer(_hudContentRoot.transform);
            BuildTouchControls(_hudContentRoot.transform);
            BuildOverlays(canvasGo.transform, garageSpawnPos);

            _phoneCtrl = canvasGo.AddComponent<VirtualPhoneController>();
            _phoneCtrl.Initialize(canvasGo.transform, bike, camCtrl, _hudContentRoot);

            if (PoliceDispatchManager.Instance != null)
            {
                PoliceDispatchManager.Instance.OnWantedStarsChanged += HandleStarsChanged;
                PoliceDispatchManager.Instance.OnEscapedSuccessfully += HandleEscaped;
                PoliceDispatchManager.Instance.OnPlayerBusted += HandleBusted;
            }
            if (_bike != null)
            {
                _bike.OnWheelieEnded += HandleWheelieEnded;
            }
            HandleStarsChanged(0);
        }

        private void OnDestroy()
        {
            if (PoliceDispatchManager.Instance != null)
            {
                PoliceDispatchManager.Instance.OnWantedStarsChanged -= HandleStarsChanged;
                PoliceDispatchManager.Instance.OnEscapedSuccessfully -= HandleEscaped;
                PoliceDispatchManager.Instance.OnPlayerBusted -= HandleBusted;
            }
            if (_bike != null)
            {
                _bike.OnWheelieEnded -= HandleWheelieEnded;
            }
        }

        private void BuildTopBar(Transform parent)
        {
            // Top-Left: Wanted Stars 1..6 + Status
            var starsPanel = CreateRect("WantedStarsPanel", parent, new Vector2(0.02f, 0.86f), new Vector2(0.32f, 0.97f));
            for (int i = 0; i < 6; i++)
            {
                var st = CreateRect($"Star_{i+1}", starsPanel.transform, new Vector2(i * 0.14f, 0.42f), new Vector2(i * 0.14f + 0.12f, 0.95f));
                _starIcons[i] = st.AddComponent<Image>();
                _starIcons[i].color = new Color(0.25f, 0.25f, 0.30f, 0.45f);
                CreateText("S", st.transform, "★", 28, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one);
            }
            _policeStatusTxt = CreateText("PoliceStatus", starsPanel.transform, "", 18, TextAnchor.MiddleLeft, new Color(0.95f, 0.85f, 0.25f), new Vector2(0f, 0f), new Vector2(1f, 0.38f));

            var escBg = CreateRect("EscapeBarBg", starsPanel.transform, new Vector2(0f, -0.15f), new Vector2(0.85f, -0.02f));
            escBg.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            var escFill = CreateRect("Fill", escBg.transform, Vector2.zero, Vector2.one);
            _escapeProgressBar = escFill.AddComponent<Image>();
            _escapeProgressBar.type = Image.Type.Filled;
            _escapeProgressBar.fillMethod = Image.FillMethod.Horizontal;
            _escapeProgressBar.color = new Color(0.15f, 0.85f, 0.45f);
            _escapeProgressBar.fillAmount = 0f;

            // Top-Center: Wheelie & Toast
            _wheelieBannerTxt = CreateText("WheelieBanner", parent, "", 30, TextAnchor.UpperCenter, new Color(0.25f, 0.78f, 1.0f), new Vector2(0.32f, 0.84f), new Vector2(0.68f, 0.97f));
            _toastTxt = CreateText("ToastTxt", parent, "", 24, TextAnchor.UpperCenter, new Color(0.20f, 0.95f, 0.45f), new Vector2(0.28f, 0.75f), new Vector2(0.72f, 0.84f));

            // Top-Right: Clock, Camera, Celular, Pausa
            var rightBar = CreateRect("TopRightBar", parent, new Vector2(0.66f, 0.86f), new Vector2(0.98f, 0.97f));
            _clockTxt = CreateText("Clock", rightBar.transform, "14:30", 22, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 0.1f), new Vector2(0.20f, 0.9f));

            var camBtn = CreateActionBtn(rightBar.transform, "Câmera", new Vector2(0.22f, 0.1f), new Vector2(0.50f, 0.9f), new Color(0.12f, 0.18f, 0.28f, 0.85f), () =>
            {
                _camCtrl?.CycleCameraMode();
                if (_camBtnTxt != null && _camCtrl != null) _camBtnTxt.text = _camCtrl.GetCameraLabelPtBr();
            });
            _camBtnTxt = camBtn.GetComponentInChildren<Text>();
            if (_camBtnTxt != null && _camCtrl != null) _camBtnTxt.text = _camCtrl.GetCameraLabelPtBr();

            CreateActionBtn(rightBar.transform, "CELULAR", new Vector2(0.52f, 0.1f), new Vector2(0.77f, 0.9f), new Color(0.10f, 0.52f, 0.95f, 0.90f), () => _phoneCtrl?.TogglePhone());
            CreateActionBtn(rightBar.transform, "MENU", new Vector2(0.79f, 0.1f), new Vector2(1.0f, 0.9f), new Color(0.24f, 0.24f, 0.28f, 0.88f), TogglePause);
        }

        private void BuildSpeedometer(Transform parent)
        {
            var speedo = CreateRect("SpeedometerPanel", parent, new Vector2(0.41f, 0.03f), new Vector2(0.59f, 0.22f));
            speedo.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.82f);
            var outl = speedo.AddComponent<Outline>();
            outl.effectColor = new Color(0.10f, 0.55f, 1.0f, 0.75f);
            outl.effectDistance = new Vector2(2f, -2f);

            _speedTxt = CreateText("SpeedKmh", speedo.transform, "0", 48, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 0.34f), new Vector2(1f, 0.95f));
            _gearRpmTxt = CreateText("GearRpm", speedo.transform, "KM/H  |  M1  |  1400 RPM", 16, TextAnchor.MiddleCenter, new Color(0.65f, 0.84f, 1.0f), new Vector2(0f, 0.14f), new Vector2(1f, 0.38f));

            var rpmBg = CreateRect("RpmBarBg", speedo.transform, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.12f));
            rpmBg.AddComponent<Image>().color = new Color(0.14f, 0.16f, 0.22f, 1f);
            var rpmFill = CreateRect("RpmFill", rpmBg.transform, Vector2.zero, Vector2.one);
            _rpmFillBar = rpmFill.AddComponent<Image>();
            _rpmFillBar.type = Image.Type.Filled;
            _rpmFillBar.fillMethod = Image.FillMethod.Horizontal;
            _rpmFillBar.color = new Color(0.12f, 0.65f, 1.0f);
        }

        private void BuildTouchControls(Transform parent)
        {
            // Left Side: Arrows & Virtual Steering Wheel
            var arrowsGroup = CreateRect("ArrowsGroup", parent, new Vector2(0.03f, 0.05f), new Vector2(0.30f, 0.25f));
            _inputCtrl.arrowsGroup = arrowsGroup;
            _inputCtrl.btnLeft = CreateHoldBtn(arrowsGroup.transform, "◀", new Vector2(0f, 0f), new Vector2(0.46f, 1f), new Color(0.12f, 0.16f, 0.24f, 0.78f), 42);
            _inputCtrl.btnRight = CreateHoldBtn(arrowsGroup.transform, "▶", new Vector2(0.54f, 0f), new Vector2(1f, 1f), new Color(0.12f, 0.16f, 0.24f, 0.78f), 42);

            var wheelGroup = CreateRect("WheelGroup", parent, new Vector2(0.04f, 0.05f), new Vector2(0.24f, 0.34f));
            _inputCtrl.wheelGroup = wheelGroup;
            var wImg = wheelGroup.AddComponent<Image>();
            wImg.color = new Color(0.14f, 0.18f, 0.26f, 0.72f);
            var wheelRim = CreateRect("WheelCross", wheelGroup.transform, new Vector2(0.12f, 0.44f), new Vector2(0.88f, 0.56f));
            wheelRim.AddComponent<Image>().color = new Color(0.15f, 0.60f, 1.0f, 0.90f);
            var vsw = wheelGroup.AddComponent<VirtualSteeringWheel>();
            vsw.wheelGraphic = wheelGroup.GetComponent<RectTransform>();
            _inputCtrl.steeringWheel = vsw;

            // Right Side: Brake, Throttle, Independent EMPINAR, Corte de Giro!
            var rightPad = CreateRect("RightPedals", parent, new Vector2(0.65f, 0.04f), new Vector2(0.97f, 0.38f));
            _inputCtrl.btnCorteDeGiro = CreateHoldBtn(rightPad.transform, "CORTE\nDE GIRO", new Vector2(0.02f, 0.54f), new Vector2(0.46f, 0.96f), new Color(0.86f, 0.38f, 0.08f, 0.85f), 20);
            _inputCtrl.btnEmpinar = CreateHoldBtn(rightPad.transform, "EMPINAR\n(GRAU)", new Vector2(0.52f, 0.54f), new Vector2(0.98f, 0.96f), new Color(0.10f, 0.55f, 1.0f, 0.88f), 22);
            _inputCtrl.btnBrake = CreateHoldBtn(rightPad.transform, "FREIO", new Vector2(0.02f, 0.02f), new Vector2(0.46f, 0.48f), new Color(0.78f, 0.14f, 0.18f, 0.86f), 26);
            _inputCtrl.btnThrottle = CreateHoldBtn(rightPad.transform, "ACELERAR", new Vector2(0.52f, 0.02f), new Vector2(0.98f, 0.48f), new Color(0.14f, 0.72f, 0.32f, 0.88f), 26);
        }

        private void BuildOverlays(Transform canvasParent, Vector3 garageSpawnPos)
        {
            // Capture warning bar
            _capturePanel = CreateRect("CaptureWarning", canvasParent, new Vector2(0.32f, 0.62f), new Vector2(0.68f, 0.72f));
            _capturePanel.AddComponent<Image>().color = new Color(0.55f, 0.05f, 0.08f, 0.86f);
            CreateText("CapLbl", _capturePanel.transform, "SENDO ABORDADO PELA PM! ACELERE!", 20, TextAnchor.UpperCenter, Color.white, new Vector2(0f, 0.42f), new Vector2(1f, 0.96f));
            var cBg = CreateRect("CapBg", _capturePanel.transform, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.36f));
            cBg.AddComponent<Image>().color = new Color(0.15f, 0.05f, 0.05f, 1f);
            var cFill = CreateRect("CapFill", cBg.transform, Vector2.zero, Vector2.one);
            _captureWarningBar = cFill.AddComponent<Image>();
            _captureWarningBar.type = Image.Type.Filled;
            _captureWarningBar.fillMethod = Image.FillMethod.Horizontal;
            _captureWarningBar.color = new Color(1f, 0.25f, 0.20f);
            _capturePanel.SetActive(false);

            // Busted Modal
            _bustedModal = CreateRect("BustedModal", canvasParent, Vector2.zero, Vector2.one);
            _bustedModal.AddComponent<Image>().color = new Color(0.04f, 0.04f, 0.08f, 0.88f);
            CreateText("BustedTitle", _bustedModal.transform, "PRESO!\n<size=28>A Polícia Militar apreendeu sua motocicleta</size>", 58, TextAnchor.MiddleCenter, new Color(1f, 0.24f, 0.24f), new Vector2(0.1f, 0.45f), new Vector2(0.9f, 0.80f));
            CreateActionBtn(_bustedModal.transform, "SAIR DA DELEGACIA (GARAGEM)", new Vector2(0.32f, 0.24f), new Vector2(0.68f, 0.36f), new Color(0.10f, 0.54f, 1.0f), () =>
            {
                _bustedModal.SetActive(false);
                Time.timeScale = 1f;
                PoliceDispatchManager.Instance?.RespawnAfterBusted(garageSpawnPos);
            });
            _bustedModal.SetActive(false);

            // Pause Modal
            _pauseModal = CreateRect("PauseModal", canvasParent, Vector2.zero, Vector2.one);
            _pauseModal.AddComponent<Image>().color = new Color(0.04f, 0.05f, 0.09f, 0.85f);
            CreateText("PauseTitle", _pauseModal.transform, "PAUSA — MOTOVLOG BETA", 44, TextAnchor.MiddleCenter, Color.white, new Vector2(0.2f, 0.65f), new Vector2(0.8f, 0.85f));
            CreateActionBtn(_pauseModal.transform, "CONTINUAR ROLÊ", new Vector2(0.34f, 0.46f), new Vector2(0.66f, 0.58f), new Color(0.10f, 0.54f, 1.0f), TogglePause);
            CreateActionBtn(_pauseModal.transform, "VOLTAR À GARAGEM / MENU", new Vector2(0.34f, 0.30f), new Vector2(0.66f, 0.42f), new Color(0.75f, 0.18f, 0.22f), () => GameManager.Instance.LoadSceneByName("01_MainMenu"));
            _pauseModal.SetActive(false);
        }

        private void TogglePause()
        {
            if (_pauseModal == null) return;
            bool show = !_pauseModal.activeSelf;
            _pauseModal.SetActive(show);
            Time.timeScale = show ? 0f : 1f;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.C) && _camCtrl != null)
            {
                _camCtrl.CycleCameraMode();
                if (_camBtnTxt != null) _camBtnTxt.text = _camCtrl.GetCameraLabelPtBr();
            }

            if (_bike != null)
            {
                if (_speedTxt != null) _speedTxt.text = Mathf.RoundToInt(_bike.SpeedKmh).ToString();
                if (_gearRpmTxt != null) _gearRpmTxt.text = $"KM/H  |  M{_bike.CurrentGear}  |  {Mathf.RoundToInt(_bike.DisplayRpm)} RPM";
                if (_rpmFillBar != null)
                {
                    _rpmFillBar.fillAmount = _bike.NormalizedRpm;
                    _rpmFillBar.color = _bike.NormalizedRpm > 0.88f ? new Color(1f, 0.22f, 0.18f) : new Color(0.12f, 0.65f, 1f);
                }
                if (_wheelieBannerTxt != null)
                {
                    if (_bike.IsWheelieActive)
                    {
                        _wheelieBannerTxt.text = $"GRAU! {_bike.CurrentWheelieMeters:F1} m  ({Mathf.RoundToInt(_bike.WheeliePitchDeg)}°)";
                    }
                    else if (_bike.CorteDeGiroHeld)
                    {
                        _wheelieBannerTxt.text = "<color=#FF6A1A>CORTANDO GIRO!</color>";
                    }
                    else
                    {
                        _wheelieBannerTxt.text = "";
                    }
                }
            }

            if (_clockTxt != null && DayNightWeatherController.Instance != null)
            {
                _clockTxt.text = DayNightWeatherController.Instance.GetFormattedClock();
            }

            if (PoliceDispatchManager.Instance != null)
            {
                var pd = PoliceDispatchManager.Instance;
                if (_escapeProgressBar != null) _escapeProgressBar.fillAmount = pd.EscapeCooldownProgress;

                if (_policeStatusTxt != null && pd.WantedStars > 0)
                {
                    if (pd.IsPlayerHiddenInHideout) _policeStatusTxt.text = "ESCONDIDO — DESPISTANDO PM!";
                    else if (pd.IsPlayerInNarrowAlley) _policeStatusTxt.text = "NAS VIELAS — FUGA EM ANDAMENTO";
                    else if (!pd.IsBeingSeenByPolice) _policeStatusTxt.text = "PM PROCURANDO VOCÊ...";
                    else _policeStatusTxt.text = "PERSEGUIÇÃO ATIVA!";
                }

                if (_capturePanel != null)
                {
                    bool capturing = pd.CaptureProgress > 0.05f && !pd.IsBusted;
                    _capturePanel.SetActive(capturing);
                    if (_captureWarningBar != null) _captureWarningBar.fillAmount = pd.CaptureProgress;
                }
            }

            if (_escapeBannerTimer > 0f)
            {
                _escapeBannerTimer -= Time.deltaTime;
                if (_escapeBannerTimer <= 0f && _toastTxt != null) _toastTxt.text = "";
            }
        }

        private void HandleStarsChanged(int stars)
        {
            for (int i = 0; i < 6; i++)
            {
                if (_starIcons[i] != null)
                {
                    _starIcons[i].color = i < stars ? new Color(1.0f, 0.78f, 0.12f, 1f) : new Color(0.25f, 0.25f, 0.30f, 0.35f);
                }
            }
            if (_policeStatusTxt != null && stars == 0) _policeStatusTxt.text = "";
        }

        private void HandleWheelieEnded(float meters)
        {
            GameManager.Instance?.RecordWheelieHighlight(meters);
            if (_toastTxt != null)
            {
                _toastTxt.text = $"GRAU PERFEITO: {meters:F1}m! (+Inscritos MotoTube)";
                _escapeBannerTimer = 3.2f;
            }
        }

        private void HandleEscaped(int starsEvaded)
        {
            if (_toastTxt != null)
            {
                _toastTxt.text = $"FUGA COMPLETA! ({starsEvaded} Estrelas despistadas)";
                _escapeBannerTimer = 4.0f;
            }
        }

        private void HandleBusted()
        {
            if (_bustedModal != null) _bustedModal.SetActive(true);
            Time.timeScale = 0.2f;
        }

        private static GameObject CreateRect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return go;
        }

        private static Text CreateText(string name, Transform parent, string text, int size, TextAnchor align, Color col, Vector2 min, Vector2 max)
        {
            var go = CreateRect(name, parent, min, max);
            var t = go.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = col;
            t.supportRichText = true;
            t.fontStyle = FontStyle.Bold;
            return t;
        }

        private static GameObject CreateActionBtn(Transform parent, string label, Vector2 min, Vector2 max, Color bg, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateRect("Btn_" + label, parent, min, max);
            go.AddComponent<Image>().color = bg;
            go.AddComponent<Button>().onClick.AddListener(onClick);
            CreateText("Txt", go.transform, label, 18, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one);
            return go;
        }

        private static TouchHoldButton CreateHoldBtn(Transform parent, string label, Vector2 min, Vector2 max, Color bg, int fontSize)
        {
            var go = CreateRect("Hold_" + label, parent, min, max);
            go.AddComponent<Image>().color = bg;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = new Color(1f, 1f, 1f, 0.28f);
            outl.effectDistance = new Vector2(1.5f, -1.5f);
            var btn = go.AddComponent<TouchHoldButton>();
            CreateText("Txt", go.transform, label, fontSize, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one);
            return btn;
        }
    }
}
