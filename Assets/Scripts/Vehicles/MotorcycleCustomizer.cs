using UnityEngine;
using MotoVlogBeta.Core;

namespace MotoVlogBeta.Vehicles
{
    public class MotorcycleCustomizer : MonoBehaviour
    {
        private Light _neonLight;
        private Renderer[] _allRenderers;

        public void ApplyCustomization(BikeCustomizationData data)
        {
            if (data == null) return;
            _allRenderers = GetComponentsInChildren<Renderer>(true);

            ColorUtility.TryParseHtmlString(data.primaryColorHex, out Color primaryCol);
            ColorUtility.TryParseHtmlString(data.secondaryColorHex, out Color secondaryCol);
            ColorUtility.TryParseHtmlString(data.rimColorHex, out Color rimCol);
            ColorUtility.TryParseHtmlString(data.neonColorHex, out Color neonCol);

            foreach (var rend in _allRenderers)
            {
                if (rend == null) continue;
                string objName = rend.gameObject.name;

                // Toggle mirrors & rear fender
                if (objName.Contains("Mirrors"))
                {
                    rend.enabled = data.showMirrors;
                    continue;
                }
                if (objName.Contains("LicensePlate"))
                {
                    rend.enabled = data.showRearFender;
                    continue;
                }

                // Exhaust customization (Original / Sport Titanium / Shorty Direct)
                if (objName.Contains("Exhaust_System"))
                {
                    float exScale = data.exhaustStyle == 2 ? 0.72f : (data.exhaustStyle == 1 ? 1.08f : 1.0f);
                    rend.transform.localScale = new Vector3(1f, 1f, exScale);
                }

                foreach (var mat in rend.materials)
                {
                    if (mat == null) continue;
                    string mn = mat.name;
                    if (mn.Contains("Paint_Primary"))
                    {
                        SetUrpColor(mat, primaryCol, 0.72f, 0.85f);
                    }
                    else if (mn.Contains("Paint_Secondary"))
                    {
                        SetUrpColor(mat, secondaryCol, 0.55f, 0.78f);
                    }
                    else if (mn.Contains("Wheel_Rim"))
                    {
                        SetUrpColor(mat, rimCol, 0.85f, 0.80f);
                    }
                    else if (mn.Contains("Metal_Exhaust"))
                    {
                        Color exCol = data.exhaustStyle == 1
                            ? new Color(0.55f, 0.65f, 0.88f) // burnt titanium tint
                            : (data.exhaustStyle == 2 ? new Color(0.22f, 0.22f, 0.24f) : new Color(0.75f, 0.72f, 0.66f));
                        SetUrpColor(mat, exCol, 0.94f, 0.82f);
                    }
                }
            }

            // Suspension height visual adjustment
            var phys = GetComponent<MotorcyclePhysics>();
            if (phys != null && phys.visualRoot != null)
            {
                Vector3 p = phys.visualRoot.localPosition;
                p.y = data.suspensionOffset;
                phys.visualRoot.localPosition = p;
            }

            // Neon underglow light
            if (data.neonEnabled)
            {
                if (_neonLight == null)
                {
                    var go = new GameObject("UnderGlow_Neon");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                    _neonLight = go.AddComponent<Light>();
                    _neonLight.type = LightType.Point;
                    _neonLight.range = 4.2f;
                    _neonLight.intensity = 2.6f;
                }
                _neonLight.enabled = true;
                _neonLight.color = neonCol;
            }
            else if (_neonLight != null)
            {
                _neonLight.enabled = false;
            }
        }

        private static void SetUrpColor(Material mat, Color col, float metallic, float smoothness)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        }
    }
}
