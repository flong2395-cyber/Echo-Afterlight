using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

namespace EchoAfterlight.World
{
    /// <summary>
    /// Applies the Gothic Dark treatment to the scene that owns the Zone 01 artwork.
    /// Shared materials remain untouched and the persistent global light is restored exactly.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class Zone01GothicNightController : MonoBehaviour
    {
        [Header("Comparison")]
        [Tooltip("Disable to restore the original lighting and post-processing.")]
        [FormerlySerializedAs("gothicNight")]
        [SerializeField] private bool gothicDark = true;

        [Header("Gothic Dark - Global Light 2D")]
        [SerializeField] private Color globalLightColor = new Color(0.84f, 0.78f, 0.84f, 1f);
        [SerializeField, Range(0f, 2f)] private float globalLightIntensity = 0.72f;

        [Header("Gothic Dark - Post-processing")]
        [SerializeField] private VolumeProfile gothicNightProfile;
        [SerializeField] private float volumePriority = 90f;
        [SerializeField, Range(0f, 1f)] private float volumeWeight = 1f;

        private readonly List<OriginalLightState> originalLights = new List<OriginalLightState>();
        private GameObject previewLightObject;
        private Light2D previewLight;
        private GameObject volumeObject;
        private Volume volume;

        public bool GothicDark
        {
            get => gothicDark;
            set
            {
                if (gothicDark == value)
                {
                    return;
                }

                gothicDark = value;
                ApplyCurrentPreset();
            }
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyCurrentPreset();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            RestoreOriginalLights();
            DestroyHelpers();
        }

        private void OnDestroy()
        {
            RestoreOriginalLights();
            DestroyHelpers();
        }

        private void OnValidate()
        {
            globalLightIntensity = Mathf.Max(0f, globalLightIntensity);
            volumeWeight = Mathf.Clamp01(volumeWeight);

            if (isActiveAndEnabled)
            {
                ApplyCurrentPreset();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (gothicDark)
            {
                ApplyCurrentPreset();
            }
        }

        [ContextMenu("Comparison/Original")]
        private void UseOriginal()
        {
            GothicDark = false;
        }

        [ContextMenu("Comparison/Gothic Dark")]
        private void UseGothicDark()
        {
            GothicDark = true;
        }

        private void ApplyCurrentPreset()
        {
            EnsureVolume();

            if (volume != null)
            {
                volume.sharedProfile = gothicNightProfile;
                volume.priority = volumePriority;
                volume.weight = volumeWeight;
                volume.enabled = gothicDark && gothicNightProfile != null;
            }

            if (!gothicDark)
            {
                RestoreOriginalLights();
                SetPreviewLightActive(false);
                return;
            }

            // In Edit Mode the fallback light previews this scene without dirtying the
            // persistent gameplay scene. In Play Mode its existing Global Light 2D is reused.
            if (Application.isPlaying)
            {
                CaptureAndApplyRuntimeGlobalLight();
                SetPreviewLightActive(!HasCapturedRuntimeLight());
            }
            else
            {
                SetPreviewLightActive(!HasExternalGlobalLight());
            }
        }

        private void CaptureAndApplyRuntimeGlobalLight()
        {
            Light2D light = FindReusableGlobalLight();
            if (light == null)
            {
                return;
            }

            if (!TryGetOriginalState(light, out OriginalLightState state))
            {
                state = new OriginalLightState(light, light.color, light.intensity, light.enabled);
                originalLights.Add(state);
            }

            light.color = globalLightColor;
            light.intensity = globalLightIntensity;
            light.enabled = true;
        }

        private bool HasExternalGlobalLight()
        {
            return FindReusableGlobalLight() != null;
        }

        private Light2D FindReusableGlobalLight()
        {
            Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Light2D fallback = null;

            for (int i = 0; i < lights.Length; i++)
            {
                Light2D light = lights[i];
                if (light != null && light != previewLight && light.lightType == Light2D.LightType.Global)
                {
                    if (light.gameObject.scene.name == "GameplayPersistent")
                    {
                        return light;
                    }

                    fallback ??= light;
                }
            }

            return fallback;
        }

        private bool HasCapturedRuntimeLight()
        {
            for (int i = 0; i < originalLights.Count; i++)
            {
                if (originalLights[i].Light != null)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryGetOriginalState(Light2D light, out OriginalLightState result)
        {
            for (int i = 0; i < originalLights.Count; i++)
            {
                if (originalLights[i].Light == light)
                {
                    result = originalLights[i];
                    return true;
                }
            }

            result = default;
            return false;
        }

        private void RestoreOriginalLights()
        {
            for (int i = 0; i < originalLights.Count; i++)
            {
                OriginalLightState state = originalLights[i];
                if (state.Light == null)
                {
                    continue;
                }

                state.Light.color = state.Color;
                state.Light.intensity = state.Intensity;
                state.Light.enabled = state.Enabled;
            }

            originalLights.Clear();
        }

        private void EnsureVolume()
        {
            if (volume != null)
            {
                return;
            }

            volumeObject = new GameObject("Zone01 Gothic Dark - Volume (Runtime Preview)")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            volumeObject.transform.SetParent(transform, false);
            volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
        }

        private void EnsurePreviewLight()
        {
            if (previewLight != null)
            {
                return;
            }

            previewLightObject = new GameObject("Zone01 Gothic Dark - Global Light 2D (Preview)")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            previewLightObject.transform.SetParent(transform, false);
            previewLight = previewLightObject.AddComponent<Light2D>();
            previewLight.lightType = Light2D.LightType.Global;
            previewLight.blendStyleIndex = 0;
        }

        private void SetPreviewLightActive(bool active)
        {
            if (active)
            {
                EnsurePreviewLight();
                previewLight.color = globalLightColor;
                previewLight.intensity = globalLightIntensity;
                previewLight.enabled = true;
                previewLightObject.SetActive(true);
            }
            else if (previewLightObject != null)
            {
                previewLightObject.SetActive(false);
            }
        }

        private void DestroyHelpers()
        {
            DestroyHelper(volumeObject);
            DestroyHelper(previewLightObject);
            volumeObject = null;
            volume = null;
            previewLightObject = null;
            previewLight = null;
        }

        private static void DestroyHelper(Object helper)
        {
            if (helper == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(helper);
            }
            else
            {
                DestroyImmediate(helper);
            }
        }

        private readonly struct OriginalLightState
        {
            public OriginalLightState(Light2D light, Color color, float intensity, bool enabled)
            {
                Light = light;
                Color = color;
                Intensity = intensity;
                Enabled = enabled;
            }

            public Light2D Light { get; }
            public Color Color { get; }
            public float Intensity { get; }
            public bool Enabled { get; }
        }
    }
}
