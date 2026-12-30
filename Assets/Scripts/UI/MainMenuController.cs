using UnityEngine;
using UnityEngine.UI;
using MotoVlogBeta.Core;
using MotoVlogBeta.Vehicles;

namespace MotoVlogBeta.UI
{
    public class MainMenuController : MonoBehaviour
    {
        public Transform bikeTurntable;
        public Camera showroomCamera;

        private GameObject _currentShowroomBike;
        private MotorcycleSpec _currentSpec;
        private AudioSource _audio;

        private GameObject _panelPrincipal;
        private GameObject _panelGaragem;
        private GameObject _panelOficina;
        private GameObject _panelConfig;
        private GameObject _panelCreditos;

        private Text _garageInfoTxt;
        private Text _oficinaStatusTxt;
        private Text _configQualityTxt;
        private Text _configCameraTxt;
        private Text _configControlTxt;
        private Text _configSensTxt;
        private Text _configVolTxt;

        private readonly string[] _paintPaletteHex = { "#DB1A1F", "#1268E6", "#F2F4F8", "#E3A008", "#191B20", "#1CA64C", "#8E24AA", "#FF5722" };
        private readonly string[] _paintPaletteNames = { "Vermelho Racing", "Azul Neon", "Branco Pérola", "Amarelo Hornet", "Preto Fosco", "Verde Brasil", "Roxo Camaleão", "Laranja Rally" };
        private int _paintCursor;
        private int _rimCursor;

        private void Awake()
        {
            GameManager.EnsureExists();
        }

        private void Start()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            var cat = MotoVlogAssetCatalog.Get();
            if (cat != null && cat.menuGarageTheme != null)
            {
                var bgMusic = gameObject.AddComponent<AudioSource>();
                bgMusic.clip = cat.menuGarageTheme;
                bgMusic.loop = true;
                bgMusic.volume = 0.25f * GameManager.Instance.Settings.ambientVolume;
                bgMusic.Play();
            }
            SetupShowroomEnvironment();
            BuildMenuCanvas();
            SpawnShowroomBike(GameManager.Instance.Settings.selectedBikeIndex);
            ShowPanel(_panelPrincipal);
        }

        private void SetupShowroomEnvironment()
        {
            if (showroomCamera == null) showroomCamera = Camera.main;
            if (showroomCamera != null)
            {
                showroomCamera.transform.position = new Vector3(-2.6f, 1.38f, 3.05f);
                showroomCamera.transform.LookAt(new Vector3(0f, 0.72f, 0f));
            }

            if (bikeTurntable == null)
            {
                var tt = new GameObject("BikeTurntable");
                tt.transform.position = new Vector3(0f, 0.10f, 0f);
                bikeTurntable = tt.transform;
            }
        }

        private void Update()
        {
            if (bikeTurntable != null)
            {
                bikeTurntable.Rotate(0f, 14f * Time.deltaTime, 0f, Space.World);
            }
        }

        private void SpawnShowroomBike(int bikeIndex)
        {
            bikeIndex = Mathf.Clamp(bikeIndex, 0, 4);
            GameManager.Instance.Settings.selectedBikeIndex = bikeIndex;
            GameManager.Instance.SaveSettings();

            if (_currentShowroomBike != null) Destroy(_currentShowroomBike);
            _currentSpec = MotorcycleCatalog.CreateRuntimeSpec((MotorcycleId)bikeIndex);

            var cat = MotoVlogAssetCatalog.Get();
            var prefab = cat != null ? cat.GetMotorcyclePrefab(bikeIndex) : null;
            if (prefab != null)
            {
                _currentShowroomBike = Instantiate(prefab, bikeTurntable);
                _currentShowroomBike.transform.localPosition = Vector3.zero;
                _currentShowroomBike.transform.localRotation = Quaternion.identity;
            }
            else
            {
                _currentShowroomBike = new GameObject(_currentSpec.displayName);
                _currentShowroomBike.transform.SetParent(bikeTurntable, false);
            }

            var cust = _currentShowroomBike.AddComponent<MotorcycleCustomizer>();
            cust.ApplyCustomization(GameManager.Instance.Settings.GetCustomization(bikeIndex));

            if (_garageInfoTxt != null)
            {
                _garageInfoTxt.text =
                    $"<b>{_currentSpec.displayName}</b>\n" +
                    $"<color=#4CA6FF>{_currentSpec.categoryLabel}</color>\n\n" +
                    $"Cilindrada: {_currentSpec.engineCc} cc\n" +
                    $"Potência: {_currentSpec.horsePower:F1} cv\n" +
                    $"Vel. Máxima: {_currentSpec.maxSpeedKmh:F0} km/h\n" +
                    $"Peso: {_currentSpec.massKg:F0} kg\n\n" +
                    $"{_currentSpec.descriptionPtBr}";
            }
            RefreshOficinaStatus();
        }

        private void PreviewEngineRev()
        {
            if (_currentSpec == null || _audio == null) return;
            var cat = MotoVlogAssetCatalog.Get();
            var set = cat != null ? cat.GetEngineAudioSet(_currentSpec.audioPrefix) : null;
            var clip = set != null ? (set.revLimiter != null ? set.revLimiter : set.high) : null;
            if (clip != null) _audio.PlayOneShot(clip, GameManager.Instance.Settings.engineVolume * 0.7f);
        }

        private void BuildMenuCanvas()
        {
            var canvasGo = new GameObject("MainMenuCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            // Left sleek glass sidebar + Brand header with Official Icon!
            var header = CreateRect("Header", canvasGo.transform, new Vector2(0.03f, 0.80f), new Vector2(0.45f, 0.96f));
            var cat = MotoVlogAssetCatalog.Get();
            var iconTex = cat != null ? cat.officialIconTexture : null;
            if (iconTex != null)
            {
                var icGo = CreateRect("OfficialIcon", header.transform, new Vector2(0f, 0.08f), new Vector2(0.18f, 0.92f));
                var rImg = icGo.AddComponent<RawImage>();
                rImg.texture = iconTex;
            }
            CreateText("Title", header.transform, "MOTOVLOG <color=#1A8CFF>BETA</color>\n<size=20>BRASIL 3D SIMULATOR</size>", 40, TextAnchor.MiddleLeft, Color.white, new Vector2(0.20f, 0f), new Vector2(1f, 1f));

            // 1. Principal Panel
            _panelPrincipal = CreateRect("PanelPrincipal", canvasGo.transform, new Vector2(0.03f, 0.10f), new Vector2(0.32f, 0.76f));
            CreateButton(_panelPrincipal.transform, "JOGAR", new Vector2(0f, 0.80f), new Vector2(1f, 0.96f), new Color(0.10f, 0.54f, 1.0f), () => GameManager.Instance.LoadSceneByName("02_CidadeBrasil"));
            CreateButton(_panelPrincipal.transform, "GARAGEM", new Vector2(0f, 0.61f), new Vector2(1f, 0.77f), new Color(0.14f, 0.17f, 0.24f), () => ShowPanel(_panelGaragem));
            CreateButton(_panelPrincipal.transform, "OFICINA", new Vector2(0f, 0.42f), new Vector2(1f, 0.58f), new Color(0.14f, 0.17f, 0.24f), () => ShowPanel(_panelOficina));
            CreateButton(_panelPrincipal.transform, "CONFIGURAÇÕES", new Vector2(0f, 0.23f), new Vector2(1f, 0.39f), new Color(0.14f, 0.17f, 0.24f), () => { RefreshConfigTexts(); ShowPanel(_panelConfig); });
            CreateButton(_panelPrincipal.transform, "CRÉDITOS", new Vector2(0f, 0.04f), new Vector2(1f, 0.20f), new Color(0.14f, 0.17f, 0.24f), () => ShowPanel(_panelCreditos));

            // 2. Garagem Panel
            _panelGaragem = CreateGlassPanel("PanelGaragem", canvasGo.transform, new Vector2(0.03f, 0.08f), new Vector2(0.42f, 0.78f));
            CreateText("GarTitle", _panelGaragem.transform, "GARAGEM DE MOTOS", 28, TextAnchor.UpperLeft, new Color(0.25f, 0.72f, 1f), new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f));
            _garageInfoTxt = CreateText("GarInfo", _panelGaragem.transform, "", 20, TextAnchor.UpperLeft, Color.white, new Vector2(0.05f, 0.26f), new Vector2(0.95f, 0.84f));
            CreateButton(_panelGaragem.transform, "< ANTERIOR", new Vector2(0.05f, 0.14f), new Vector2(0.36f, 0.24f), new Color(0.18f, 0.22f, 0.30f), () => SpawnShowroomBike((GameManager.Instance.Settings.selectedBikeIndex + 4) % 5));
            CreateButton(_panelGaragem.transform, "RONCO MOTOR", new Vector2(0.38f, 0.14f), new Vector2(0.66f, 0.24f), new Color(0.85f, 0.42f, 0.10f), PreviewEngineRev);
            CreateButton(_panelGaragem.transform, "PRÓXIMA >", new Vector2(0.68f, 0.14f), new Vector2(0.95f, 0.24f), new Color(0.18f, 0.22f, 0.30f), () => SpawnShowroomBike((GameManager.Instance.Settings.selectedBikeIndex + 1) % 5));
            CreateButton(_panelGaragem.transform, "VOLTAR AO MENU", new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.12f), new Color(0.10f, 0.54f, 1.0f), () => ShowPanel(_panelPrincipal));

            // 3. Oficina Panel
            _panelOficina = CreateGlassPanel("PanelOficina", canvasGo.transform, new Vector2(0.03f, 0.08f), new Vector2(0.42f, 0.78f));
            CreateText("OfiTitle", _panelOficina.transform, "OFICINA & CUSTOMIZAÇÃO", 26, TextAnchor.UpperLeft, new Color(0.25f, 0.72f, 1f), new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f));
            _oficinaStatusTxt = CreateText("OfiStat", _panelOficina.transform, "", 18, TextAnchor.UpperLeft, new Color(0.85f, 0.90f, 0.95f), new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.86f));
            CreateButton(_panelOficina.transform, "TROCAR PINTURA", new Vector2(0.05f, 0.54f), new Vector2(0.48f, 0.65f), new Color(0.20f, 0.25f, 0.35f), CyclePaintColor);
            CreateButton(_panelOficina.transform, "COR DAS RODAS", new Vector2(0.52f, 0.54f), new Vector2(0.95f, 0.65f), new Color(0.20f, 0.25f, 0.35f), CycleRimColor);
            CreateButton(_panelOficina.transform, "ESCAPAMENTO", new Vector2(0.05f, 0.40f), new Vector2(0.48f, 0.51f), new Color(0.20f, 0.25f, 0.35f), CycleExhaustStyle);
            CreateButton(_panelOficina.transform, "SUSPENSÃO +/-", new Vector2(0.52f, 0.40f), new Vector2(0.95f, 0.51f), new Color(0.20f, 0.25f, 0.35f), CycleSuspension);
            CreateButton(_panelOficina.transform, "RETROVISORES ON/OFF", new Vector2(0.05f, 0.26f), new Vector2(0.48f, 0.37f), new Color(0.20f, 0.25f, 0.35f), ToggleMirrors);
            CreateButton(_panelOficina.transform, "NEON LED ON/OFF", new Vector2(0.52f, 0.26f), new Vector2(0.95f, 0.37f), new Color(0.14f, 0.35f, 0.72f), ToggleNeon);
            CreateButton(_panelOficina.transform, "SALVAR E VOLTAR", new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.14f), new Color(0.10f, 0.54f, 1.0f), () => { GameManager.Instance.SaveSettings(); ShowPanel(_panelPrincipal); });

            // 4. Configurações Panel
            _panelConfig = CreateGlassPanel("PanelConfig", canvasGo.transform, new Vector2(0.03f, 0.08f), new Vector2(0.44f, 0.78f));
            CreateText("CfgTitle", _panelConfig.transform, "CONFIGURAÇÕES", 28, TextAnchor.UpperLeft, new Color(0.25f, 0.72f, 1f), new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f));
            _configQualityTxt = CreateText("CfgQual", _panelConfig.transform, "", 20, TextAnchor.MiddleLeft, Color.white, new Vector2(0.05f, 0.72f), new Vector2(0.60f, 0.84f));
            CreateButton(_panelConfig.transform, "ALTERAR", new Vector2(0.64f, 0.73f), new Vector2(0.95f, 0.83f), new Color(0.20f, 0.25f, 0.35f), () =>
            {
                var s = GameManager.Instance.Settings;
                s.graphicsQuality = (s.graphicsQuality + 1) % 4;
                GameManager.Instance.SaveSettings();
                RefreshConfigTexts();
            });

            _configVolTxt = CreateText("CfgVol", _panelConfig.transform, "", 20, TextAnchor.MiddleLeft, Color.white, new Vector2(0.05f, 0.58f), new Vector2(0.60f, 0.70f));
            CreateButton(_panelConfig.transform, "VOLUME +/-", new Vector2(0.64f, 0.59f), new Vector2(0.95f, 0.69f), new Color(0.20f, 0.25f, 0.35f), () =>
            {
                var s = GameManager.Instance.Settings;
                s.masterVolume = s.masterVolume >= 0.99f ? 0.25f : Mathf.Min(1f, s.masterVolume + 0.25f);
                GameManager.Instance.SaveSettings();
                RefreshConfigTexts();
            });

            _configSensTxt = CreateText("CfgSens", _panelConfig.transform, "", 20, TextAnchor.MiddleLeft, Color.white, new Vector2(0.05f, 0.44f), new Vector2(0.60f, 0.56f));
            CreateButton(_panelConfig.transform, "SENSIB. +/-", new Vector2(0.64f, 0.45f), new Vector2(0.95f, 0.55f), new Color(0.20f, 0.25f, 0.35f), () =>
            {
                var s = GameManager.Instance.Settings;
                s.steeringSensitivity = s.steeringSensitivity >= 1.8f ? 0.6f : s.steeringSensitivity + 0.25f;
                GameManager.Instance.SaveSettings();
                RefreshConfigTexts();
            });

            _configCameraTxt = CreateText("CfgCam", _panelConfig.transform, "", 20, TextAnchor.MiddleLeft, Color.white, new Vector2(0.05f, 0.30f), new Vector2(0.60f, 0.42f));
            CreateButton(_panelConfig.transform, "CÂMERA", new Vector2(0.64f, 0.31f), new Vector2(0.95f, 0.41f), new Color(0.20f, 0.25f, 0.35f), () =>
            {
                var s = GameManager.Instance.Settings;
                s.defaultCamera = (CameraViewMode)(((int)s.defaultCamera + 1) % 3);
                GameManager.Instance.SaveSettings();
                RefreshConfigTexts();
            });

            _configControlTxt = CreateText("CfgCtrl", _panelConfig.transform, "", 20, TextAnchor.MiddleLeft, Color.white, new Vector2(0.05f, 0.16f), new Vector2(0.60f, 0.28f));
            CreateButton(_panelConfig.transform, "CONTROLE", new Vector2(0.64f, 0.17f), new Vector2(0.95f, 0.27f), new Color(0.20f, 0.25f, 0.35f), () =>
            {
                var s = GameManager.Instance.Settings;
                s.controlScheme = (ControlScheme)(((int)s.controlScheme + 1) % 3);
                GameManager.Instance.SaveSettings();
                RefreshConfigTexts();
            });

            CreateButton(_panelConfig.transform, "VOLTAR AO MENU", new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.13f), new Color(0.10f, 0.54f, 1.0f), () => ShowPanel(_panelPrincipal));

            // 5. Créditos Panel
            _panelCreditos = CreateGlassPanel("PanelCreditos", canvasGo.transform, new Vector2(0.03f, 0.08f), new Vector2(0.42f, 0.78f));
            CreateText("CredTitle", _panelCreditos.transform, "CRÉDITOS — MOTOVLOG BETA", 26, TextAnchor.UpperLeft, new Color(0.25f, 0.72f, 1f), new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f));
            CreateText("CredBody", _panelCreditos.transform,
                "Desenvolvido em Unity 6 LTS + Universal Render Pipeline\n\n" +
                "• Simulação 3D de Motocicletas Brasileiras\n" +
                "• Africa Twin, BMW S1000, Hornet 600, Motorizada & Mobilete\n" +
                "• Mapa Cidade Brasil, Favela com Morros, Vielas & Estradas de Terra\n" +
                "• Sistema Policial 1 a 6 Estrelas com Fuga e Esconderijos\n" +
                "• Celular Virtual In-Game e Câmera MotoVlog no Capacete\n\n" +
                "Projeto Offline — Modo Carreira Livre Brasil",
                20, TextAnchor.UpperLeft, Color.white, new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.84f));
            CreateButton(_panelCreditos.transform, "VOLTAR AO MENU", new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.14f), new Color(0.10f, 0.54f, 1.0f), () => ShowPanel(_panelPrincipal));
        }

        private void RefreshConfigTexts()
        {
            var s = GameManager.Instance.Settings;
            string[] qNames = { "Baixo", "Médio", "Alto", "Ultra" };
            string[] cNames = { "3ª Pessoa", "1ª Pessoa", "Rosto Piloto" };
            string[] ctrlNames = { "Setas", "Volante Virtual", "Inclinômetro" };
            if (_configQualityTxt) _configQualityTxt.text = $"Qualidade Gráfica: {qNames[Mathf.Clamp(s.graphicsQuality, 0, 3)]}";
            if (_configVolTxt) _configVolTxt.text = $"Volume Geral: {Mathf.RoundToInt(s.masterVolume * 100f)}%";
            if (_configSensTxt) _configSensTxt.text = $"Sensibilidade: {s.steeringSensitivity:F2}x";
            if (_configCameraTxt) _configCameraTxt.text = $"Câmera Padrão: {cNames[(int)s.defaultCamera]}";
            if (_configControlTxt) _configControlTxt.text = $"Direção: {ctrlNames[(int)s.controlScheme]}";
        }

        private void CyclePaintColor()
        {
            _paintCursor = (_paintCursor + 1) % _paintPaletteHex.Length;
            var cust = GameManager.Instance.Settings.GetCustomization(GameManager.Instance.Settings.selectedBikeIndex);
            cust.primaryColorHex = _paintPaletteHex[_paintCursor];
            ApplyCurrentCustomization();
        }

        private void CycleRimColor()
        {
            _rimCursor = (_rimCursor + 1) % _paintPaletteHex.Length;
            var cust = GameManager.Instance.Settings.GetCustomization(GameManager.Instance.Settings.selectedBikeIndex);
            cust.rimColorHex = _paintPaletteHex[_rimCursor];
            ApplyCurrentCustomization();
        }

        private void CycleExhaustStyle()
        {
            var cust = GameManager.Instance.Settings.GetCustomization(GameManager.Instance.Settings.selectedBikeIndex);
            cust.exhaustStyle = (cust.exhaustStyle + 1) % 3;
            ApplyCurrentCustomization();
        }

        private void CycleSuspension()
        {
            var cust = GameManager.Instance.Settings.GetCustomization(GameManager.Instance.Settings.selectedBikeIndex);
            cust.suspensionOffset = cust.suspensionOffset > 0.02f ? -0.04f : cust.suspensionOffset + 0.04f;
            ApplyCurrentCustomization();
        }

        private void ToggleMirrors()
        {
            var cust = GameManager.Instance.Settings.GetCustomization(GameManager.Instance.Settings.selectedBikeIndex);
            cust.showMirrors = !cust.showMirrors;
            ApplyCurrentCustomization();
        }

        private void ToggleNeon()
        {
            var cust = GameManager.Instance.Settings.GetCustomization(GameManager.Instance.Settings.selectedBikeIndex);
            cust.neonEnabled = !cust.neonEnabled;
            ApplyCurrentCustomization();
        }

        private void ApplyCurrentCustomization()
        {
            var cust = GameManager.Instance.Settings.GetCustomization(GameManager.Instance.Settings.selectedBikeIndex);
            if (_currentShowroomBike != null)
            {
                _currentShowroomBike.GetComponent<MotorcycleCustomizer>()?.ApplyCustomization(cust);
            }
            RefreshOficinaStatus();
        }

        private void RefreshOficinaStatus()
        {
            if (_oficinaStatusTxt == null || GameManager.Instance == null) return;
            var cust = GameManager.Instance.Settings.GetCustomization(GameManager.Instance.Settings.selectedBikeIndex);
            string[] exNames = { "Original", "Esportivo Titânio", "Só o Cano" };
            string suspStr = cust.suspensionOffset < -0.01f ? "Rebaixada" : (cust.suspensionOffset > 0.01f ? "Elevada" : "Padrão");
            _oficinaStatusTxt.text =
                $"Pintura: {_paintPaletteNames[_paintCursor % _paintPaletteNames.Length]}\n" +
                $"Escape: {exNames[cust.exhaustStyle % 3]}  |  Suspensão: {suspStr}\n" +
                $"Retrovisores: {(cust.showMirrors ? "Sim" : "Removidos")}  |  Neon LED: {(cust.neonEnabled ? "Ativo" : "Desligado")}";
        }

        private void ShowPanel(GameObject target)
        {
            _panelPrincipal?.SetActive(target == _panelPrincipal);
            _panelGaragem?.SetActive(target == _panelGaragem);
            _panelOficina?.SetActive(target == _panelOficina);
            _panelConfig?.SetActive(target == _panelConfig);
            _panelCreditos?.SetActive(target == _panelCreditos);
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

        private static GameObject CreateGlassPanel(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var go = CreateRect(name, parent, min, max);
            go.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.11f, 0.88f);
            var outl = go.AddComponent<Outline>();
            outl.effectColor = new Color(0.10f, 0.55f, 1.0f, 0.55f);
            outl.effectDistance = new Vector2(2f, -2f);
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

        private static void CreateButton(Transform parent, string label, Vector2 min, Vector2 max, Color bg, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateRect("Btn_" + label, parent, min, max);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = new Color(0.20f, 0.65f, 1.0f, 0.35f);
            outl.effectDistance = new Vector2(1.5f, -1.5f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            CreateText("Label", go.transform, label, 22, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one);
        }
    }
}
