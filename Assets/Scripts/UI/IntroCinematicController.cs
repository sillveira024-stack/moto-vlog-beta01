using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MotoVlogBeta.Core;

namespace MotoVlogBeta.UI
{
    public class IntroCinematicController : MonoBehaviour
    {
        [Header("Stage & Camera")]
        public Camera introCamera;
        public Transform iconStageRoot;
        public Light sweepSpotLight;
        public Light rimBlueLight;

        [Header("Durations")]
        public float unityBrandDuration = 3.0f;
        public float iconRevealDuration = 4.6f;

        private CanvasGroup _unityGroup;
        private CanvasGroup _iconTitleGroup;
        private Image _fadeOverlay;
        private AudioSource _audio;

        private void Awake()
        {
            GameManager.EnsureExists();
        }

        private void Start()
        {
            BuildIntroEnvironmentIfNeeded();
            StartCoroutine(PlayOpeningSequence());
        }

        private void BuildIntroEnvironmentIfNeeded()
        {
            if (introCamera == null) introCamera = Camera.main;
            if (introCamera != null)
            {
                introCamera.backgroundColor = new Color(0.02f, 0.025f, 0.035f, 1f);
                introCamera.clearFlags = CameraClearFlags.SolidColor;
                introCamera.transform.position = new Vector3(0.45f, 0.25f, -5.2f);
                introCamera.transform.LookAt(Vector3.zero);
            }

            var cat = MotoVlogAssetCatalog.Get();

            if (iconStageRoot == null)
            {
                var prefab = cat != null ? cat.introIconStagePrefab : null;
                if (prefab != null)
                {
                    var stage = Instantiate(prefab, Vector3.zero, Quaternion.identity);
                    iconStageRoot = stage.transform;
                }
                else
                {
                    var stage = new GameObject("MotoVlogBeta_IconStage");
                    iconStageRoot = stage.transform;
                }
            }

            // Apply official MotoVlog Beta icon texture & normal map faithfully!
            var iconTex = cat != null ? cat.officialIconTexture : null;
            var normTex = cat != null ? cat.officialIconNormal : null;
            foreach (var r in iconStageRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.name.Contains("Icon_OfficialFace") && iconTex != null)
                {
                    r.material.SetTexture("_BaseMap", iconTex);
                    if (normTex != null) r.material.SetTexture("_BumpMap", normTex);
                    r.material.SetFloat("_Metallic", 0.55f);
                    r.material.SetFloat("_Smoothness", 0.88f);
                }
            }

            if (sweepSpotLight == null)
            {
                var lGo = new GameObject("IntroSweepSpot");
                sweepSpotLight = lGo.AddComponent<Light>();
                sweepSpotLight.type = LightType.Spot;
                sweepSpotLight.spotAngle = 48f;
                sweepSpotLight.range = 14f;
                sweepSpotLight.intensity = 18f;
                sweepSpotLight.color = new Color(0.85f, 0.94f, 1.0f);
                lGo.transform.position = new Vector3(-2.8f, 1.4f, -3.2f);
                lGo.transform.LookAt(Vector3.zero);
            }

            if (rimBlueLight == null)
            {
                var rGo = new GameObject("IntroBlueRim");
                rimBlueLight = rGo.AddComponent<Light>();
                rimBlueLight.type = LightType.Point;
                rimBlueLight.range = 9f;
                rimBlueLight.intensity = 9f;
                rimBlueLight.color = new Color(0.10f, 0.55f, 1.0f);
                rGo.transform.position = new Vector3(1.8f, -0.4f, -1.6f);
            }

            iconStageRoot.gameObject.SetActive(false);

            // Audio
            _audio = gameObject.AddComponent<AudioSource>();
            if (cat != null && cat.introWhoosh != null) _audio.clip = cat.introWhoosh;

            // UI Overlay for Unity brand opening + Official Title + Fade
            var canvasGo = new GameObject("IntroCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            // 1. Unity Brand Panel (follows Unity trademark presentation cleanly)
            var unityPanel = new GameObject("UnityBrandPanel");
            unityPanel.transform.SetParent(canvasGo.transform, false);
            var upRt = unityPanel.AddComponent<RectTransform>();
            upRt.anchorMin = Vector2.zero; upRt.anchorMax = Vector2.one;
            upRt.offsetMin = Vector2.zero; upRt.offsetMax = Vector2.zero;
            unityPanel.AddComponent<Image>().color = new Color(0.04f, 0.045f, 0.06f, 1f);
            _unityGroup = unityPanel.AddComponent<CanvasGroup>();

            var splashTex = cat != null ? cat.unitySplashMark : null;
            if (splashTex != null)
            {
                var logoGo = new GameObject("UnityMark");
                logoGo.transform.SetParent(unityPanel.transform, false);
                var lRt = logoGo.AddComponent<RectTransform>();
                lRt.anchorMin = new Vector2(0.5f, 0.55f);
                lRt.anchorMax = new Vector2(0.5f, 0.55f);
                lRt.sizeDelta = new Vector2(380f, 220f);
                var img = logoGo.AddComponent<RawImage>();
                img.texture = splashTex;
            }

            var madeWithGo = new GameObject("MadeWithUnityTxt");
            madeWithGo.transform.SetParent(unityPanel.transform, false);
            var mwRt = madeWithGo.AddComponent<RectTransform>();
            mwRt.anchorMin = new Vector2(0.2f, 0.28f);
            mwRt.anchorMax = new Vector2(0.8f, 0.44f);
            var mwTxt = madeWithGo.AddComponent<Text>();
            mwTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mwTxt.text = "MADE WITH\nUNITY";
            mwTxt.fontSize = 44;
            mwTxt.fontStyle = FontStyle.Bold;
            mwTxt.alignment = TextAnchor.MiddleCenter;
            mwTxt.color = new Color(0.95f, 0.97f, 1.0f);

            // 2. MotoVlog Beta Caption Overlay during 3D Icon Stage
            var capGo = new GameObject("IconTitleOverlay");
            capGo.transform.SetParent(canvasGo.transform, false);
            var cRt = capGo.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.15f, 0.06f);
            cRt.anchorMax = new Vector2(0.85f, 0.22f);
            _iconTitleGroup = capGo.AddComponent<CanvasGroup>();
            _iconTitleGroup.alpha = 0f;
            var cTxt = capGo.AddComponent<Text>();
            cTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            cTxt.text = "MOTOVLOG BETA\n<size=24>SIMULADOR DE MOTOCICLETAS BRASIL</size>";
            cTxt.supportRichText = true;
            cTxt.fontSize = 46;
            cTxt.fontStyle = FontStyle.Bold;
            cTxt.alignment = TextAnchor.MiddleCenter;
            cTxt.color = new Color(0.92f, 0.96f, 1.0f);

            // 3. Fade Overlay
            var fadeGo = new GameObject("FadeOverlay");
            fadeGo.transform.SetParent(canvasGo.transform, false);
            var fRt = fadeGo.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            _fadeOverlay = fadeGo.AddComponent<Image>();
            _fadeOverlay.color = new Color(0f, 0f, 0f, 1f);
            _fadeOverlay.raycastTarget = false;
        }

        private IEnumerator PlayOpeningSequence()
        {
            // Phase 1: Unity Brand Reveal
            yield return FadeOverlay(1f, 0f, 0.65f);
            float t = 0f;
            while (t < unityBrandDuration - 0.8f)
            {
                t += Time.deltaTime;
                if (_unityGroup != null)
                {
                    _unityGroup.transform.localScale = Vector3.one * Mathf.Lerp(0.96f, 1.03f, t / unityBrandDuration);
                }
                yield return null;
            }
            yield return FadeOverlay(0f, 1f, 0.55f);

            // Phase 2: Official MotoVlog Beta 3D Icon Presentation (depth, camera orbit, sweeping reflections)
            if (_unityGroup != null) _unityGroup.gameObject.SetActive(false);
            if (iconStageRoot != null) iconStageRoot.gameObject.SetActive(true);
            if (_audio != null && _audio.clip != null) _audio.Play();

            yield return FadeOverlay(1f, 0f, 0.6f);

            float elapsed = 0f;
            while (elapsed < iconRevealDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / iconRevealDuration);
                float smoothU = Mathf.SmoothStep(0f, 1f, u);

                // Cinematic camera dolly + subtle parallax orbit
                if (introCamera != null)
                {
                    Vector3 camPos = Vector3.Lerp(new Vector3(1.15f, 0.35f, -5.0f), new Vector3(-0.35f, 0.08f, -3.35f), smoothU);
                    introCamera.transform.position = camPos;
                    introCamera.transform.LookAt(new Vector3(0f, 0f, 0f));
                }

                // Subtle 3D float & tilt on official icon stage
                if (iconStageRoot != null)
                {
                    float yaw = Mathf.Lerp(16f, -7f, smoothU);
                    float pitch = Mathf.Sin(u * Mathf.PI) * 4f;
                    iconStageRoot.rotation = Quaternion.Euler(pitch, yaw, 0f);
                }

                // Sweeping spotlight catching brushed metal bevels & electric blue glow
                if (sweepSpotLight != null)
                {
                    float lx = Mathf.Lerp(-3.2f, 3.2f, smoothU);
                    sweepSpotLight.transform.position = new Vector3(lx, 1.6f, -2.9f);
                    sweepSpotLight.transform.LookAt(Vector3.zero);
                }
                if (rimBlueLight != null)
                {
                    rimBlueLight.intensity = 7f + Mathf.Sin(elapsed * 3.5f) * 3.5f;
                }

                if (_iconTitleGroup != null)
                {
                    _iconTitleGroup.alpha = Mathf.Clamp01((u - 0.18f) * 3.5f);
                }

                yield return null;
            }

            // Phase 3: Smooth transition into Main Menu
            yield return FadeOverlay(0f, 1f, 0.7f);
            GameManager.Instance.LoadSceneByName("01_MainMenu");
        }

        private IEnumerator FadeOverlay(float from, float to, float duration)
        {
            if (_fadeOverlay == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                Color c = _fadeOverlay.color;
                c.a = Mathf.Lerp(from, to, t / duration);
                _fadeOverlay.color = c;
                yield return null;
            }
            Color finalC = _fadeOverlay.color;
            finalC.a = to;
            _fadeOverlay.color = finalC;
        }
    }
}
