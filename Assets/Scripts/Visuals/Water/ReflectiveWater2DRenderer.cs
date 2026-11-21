using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.Universal;
using UnityCamera = UnityEngine.Camera;

namespace EchoAfterlight.Visuals.Water
{
    [DefaultExecutionOrder(1000)]
    internal sealed class ReflectiveWater2DRenderer : MonoBehaviour
    {
        private const string RuntimeObjectName = "[ReflectiveWater2D] Shared Reflection Renderer";
        private const int MinimumTextureDimension = 128;

        private static readonly int ReflectionTextureId = Shader.PropertyToID("_ReflectionTexture");
        private static readonly int ReflectionTextureMetricsId = Shader.PropertyToID("_ReflectionTextureMetrics");
        private static readonly int ReflectionWorldToClipId = Shader.PropertyToID("_ReflectionWorldToClip");

        private static ReflectiveWater2DRenderer instance;

        private readonly List<ReflectiveWater2D> surfaces = new();
        private UnityCamera reflectionCamera;
        private RenderTexture reflectionTexture;
        private int textureWidth;
        private int textureHeight;
        private RenderTextureFormat textureFormat;
        private int lastRenderedFrame = -1;
        private bool hasRenderedTexture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        internal static void Register(ReflectiveWater2D surface)
        {
            if (surface == null || !Application.isPlaying)
            {
                return;
            }

            EnsureInstance();
            if (!instance.surfaces.Contains(surface))
            {
                instance.surfaces.Add(surface);
            }
        }

        internal static void Unregister(ReflectiveWater2D surface)
        {
            if (instance == null || surface == null)
            {
                return;
            }

            instance.surfaces.Remove(surface);
            if (instance.surfaces.Count == 0)
            {
                instance.ReleaseReflectionTexture();
            }
        }

        private static void EnsureInstance()
        {
            if (instance != null)
            {
                return;
            }

            GameObject runtimeObject = new(RuntimeObjectName)
            {
                hideFlags = HideFlags.HideInHierarchy
            };
            DontDestroyOnLoad(runtimeObject);
            instance = runtimeObject.AddComponent<ReflectiveWater2DRenderer>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            CreateReflectionCamera();
        }

        private void LateUpdate()
        {
            RemoveMissingSurfaces();
            if (surfaces.Count == 0)
            {
                ReleaseReflectionTexture();
                return;
            }

            UnityCamera sourceCamera = UnityCamera.main;
            if (sourceCamera == null || sourceCamera == reflectionCamera || !sourceCamera.isActiveAndEnabled)
            {
                return;
            }

            bool hasVisibleSurface = false;
            ReflectionQuality2D requiredQuality = ReflectionQuality2D.Low;
            float minimumSourceY = sourceCamera.transform.position.y - sourceCamera.orthographicSize;
            float maximumSourceY = sourceCamera.transform.position.y + sourceCamera.orthographicSize;
            for (int index = 0; index < surfaces.Count; index++)
            {
                ReflectiveWater2D surface = surfaces[index];
                if (!surface.IsVisibleFrom(sourceCamera))
                {
                    continue;
                }

                hasVisibleSurface = true;
                if (surface.Quality > requiredQuality)
                {
                    requiredQuality = surface.Quality;
                }

                surface.EncapsulateReflectionSourceRange(
                    sourceCamera,
                    ref minimumSourceY,
                    ref maximumSourceY);
            }

            if (!hasVisibleSurface)
            {
                hasRenderedTexture = false;
                lastRenderedFrame = -1;
                return;
            }

            QualitySettings settings = GetQualitySettings(requiredQuality);
            EnsureReflectionTexture(sourceCamera, settings);

            bool shouldRender = lastRenderedFrame < 0
                || Time.frameCount - lastRenderedFrame >= settings.frameInterval;
            if (shouldRender)
            {
                SynchronizeCamera(sourceCamera, minimumSourceY, maximumSourceY);
                reflectionCamera.Render();
                PublishRenderedTexture();
                hasRenderedTexture = true;
                lastRenderedFrame = Time.frameCount;
            }

            for (int index = 0; index < surfaces.Count; index++)
            {
                surfaces[index].UpdateMaterial(hasRenderedTexture);
            }
        }

        private void OnDestroy()
        {
            ReleaseReflectionTexture();

            if (reflectionCamera != null)
            {
                Destroy(reflectionCamera.gameObject);
                reflectionCamera = null;
            }

            if (instance == this)
            {
                instance = null;
            }
        }

        private void CreateReflectionCamera()
        {
            GameObject cameraObject = new("Reflection Camera")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            cameraObject.transform.SetParent(transform, false);

            reflectionCamera = cameraObject.AddComponent<UnityCamera>();
            reflectionCamera.enabled = false;
            reflectionCamera.cameraType = CameraType.Reflection;

            UniversalAdditionalCameraData cameraData = reflectionCamera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = false;
            cameraData.renderShadows = false;
            cameraData.requiresColorOption = CameraOverrideOption.Off;
            cameraData.requiresDepthOption = CameraOverrideOption.Off;
            cameraData.antialiasing = AntialiasingMode.None;
            cameraData.volumeLayerMask = 0;
            cameraData.allowXRRendering = false;
        }

        private void SynchronizeCamera(
            UnityCamera sourceCamera,
            float minimumSourceY,
            float maximumSourceY)
        {
            Transform sourceTransform = sourceCamera.transform;
            Transform reflectionTransform = reflectionCamera.transform;
            Vector3 capturePosition = sourceTransform.position;
            float captureOrthographicSize = sourceCamera.orthographicSize;
            if (sourceCamera.orthographic)
            {
                capturePosition.y = (minimumSourceY + maximumSourceY) * 0.5f;
                captureOrthographicSize = Mathf.Max(
                    sourceCamera.orthographicSize,
                    (maximumSourceY - minimumSourceY) * 0.5f);
            }

            reflectionTransform.SetPositionAndRotation(capturePosition, sourceTransform.rotation);

            reflectionCamera.orthographic = sourceCamera.orthographic;
            reflectionCamera.orthographicSize = captureOrthographicSize;
            reflectionCamera.fieldOfView = sourceCamera.fieldOfView;
            reflectionCamera.nearClipPlane = sourceCamera.nearClipPlane;
            reflectionCamera.farClipPlane = sourceCamera.farClipPlane;
            // A transparent clear is essential: otherwise the camera background becomes
            // an opaque rectangle when the reflection is composited into the water.
            reflectionCamera.clearFlags = CameraClearFlags.SolidColor;
            reflectionCamera.backgroundColor = Color.clear;
            reflectionCamera.allowHDR = sourceCamera.allowHDR;
            reflectionCamera.allowMSAA = false;
            reflectionCamera.useOcclusionCulling = false;
            reflectionCamera.rect = new Rect(0f, 0f, 1f, 1f);
            reflectionCamera.targetTexture = reflectionTexture;

            int waterLayer = LayerMask.NameToLayer("Water");
            int waterMask = waterLayer >= 0 ? 1 << waterLayer : 0;
            reflectionCamera.cullingMask = sourceCamera.cullingMask & ~waterMask;
        }

        private void EnsureReflectionTexture(UnityCamera sourceCamera, QualitySettings settings)
        {
            int desiredWidth = Mathf.Max(
                MinimumTextureDimension,
                Mathf.RoundToInt(sourceCamera.pixelWidth * settings.resolutionScale));
            int desiredHeight = Mathf.Max(
                MinimumTextureDimension,
                Mathf.RoundToInt(sourceCamera.pixelHeight * settings.resolutionScale));

            int largestDimension = Mathf.Max(desiredWidth, desiredHeight);
            if (largestDimension > settings.maximumDimension)
            {
                float downscale = settings.maximumDimension / (float)largestDimension;
                desiredWidth = Mathf.Max(MinimumTextureDimension, Mathf.RoundToInt(desiredWidth * downscale));
                desiredHeight = Mathf.Max(MinimumTextureDimension, Mathf.RoundToInt(desiredHeight * downscale));
            }

            if (reflectionTexture != null
                && textureWidth == desiredWidth
                && textureHeight == desiredHeight
                && textureFormat == settings.textureFormat)
            {
                return;
            }

            ReleaseReflectionTexture();

            textureWidth = desiredWidth;
            textureHeight = desiredHeight;
            textureFormat = settings.textureFormat;
            RenderTextureDescriptor descriptor = new(
                textureWidth,
                textureHeight,
                textureFormat,
                0)
            {
                depthStencilFormat = SystemInfo.GetGraphicsFormat(DefaultFormat.DepthStencil),
                msaaSamples = 1,
                useMipMap = false,
                autoGenerateMips = false,
                sRGB = UnityEngine.QualitySettings.activeColorSpace == ColorSpace.Linear
            };

            reflectionTexture = new RenderTexture(descriptor)
            {
                name = $"ReflectiveWater2D_{textureWidth}x{textureHeight}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            reflectionTexture.Create();
            ClearReflectionTexture();
            hasRenderedTexture = false;
            lastRenderedFrame = -1;
        }

        private void PublishRenderedTexture()
        {
            // Use Unity's logical (OpenGL-style) projection for lookup coordinates.
            // Unity normalizes non-MSAA RenderTextures to the same bottom-left UV
            // convention, while GL.GetGPUProjectionMatrix(..., true) contains the
            // platform render-target flip and therefore double-flips sampling on D3D.
            Matrix4x4 worldToClip = reflectionCamera.projectionMatrix
                * reflectionCamera.worldToCameraMatrix;

            Shader.SetGlobalTexture(ReflectionTextureId, reflectionTexture);
            Shader.SetGlobalVector(
                ReflectionTextureMetricsId,
                new Vector4(
                    1f / reflectionTexture.width,
                    1f / reflectionTexture.height,
                    reflectionTexture.width,
                    reflectionTexture.height));
            Shader.SetGlobalMatrix(ReflectionWorldToClipId, worldToClip);
        }

        private void ClearReflectionTexture()
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = reflectionTexture;
            GL.Clear(true, true, Color.clear);
            RenderTexture.active = previous;
        }

        private void ReleaseReflectionTexture()
        {
            if (reflectionTexture == null)
            {
                return;
            }

            if (reflectionCamera != null)
            {
                reflectionCamera.targetTexture = null;
            }

            reflectionTexture.Release();
            Destroy(reflectionTexture);
            reflectionTexture = null;
            textureWidth = 0;
            textureHeight = 0;
            hasRenderedTexture = false;
            lastRenderedFrame = -1;
        }

        private void RemoveMissingSurfaces()
        {
            for (int index = surfaces.Count - 1; index >= 0; index--)
            {
                if (surfaces[index] == null)
                {
                    surfaces.RemoveAt(index);
                }
            }
        }

        private static QualitySettings GetQualitySettings(ReflectionQuality2D quality)
        {
            return quality switch
            {
                ReflectionQuality2D.Low => new QualitySettings(0.25f, 3, 512, RenderTextureFormat.ARGB32),
                ReflectionQuality2D.High => new QualitySettings(0.75f, 1, 2048, RenderTextureFormat.ARGBHalf),
                _ => new QualitySettings(0.5f, 2, 1024, RenderTextureFormat.ARGBHalf)
            };
        }

        private readonly struct QualitySettings
        {
            internal readonly float resolutionScale;
            internal readonly int frameInterval;
            internal readonly int maximumDimension;
            internal readonly RenderTextureFormat textureFormat;

            internal QualitySettings(
                float resolutionScale,
                int frameInterval,
                int maximumDimension,
                RenderTextureFormat textureFormat)
            {
                this.resolutionScale = resolutionScale;
                this.frameInterval = frameInterval;
                this.maximumDimension = maximumDimension;
                this.textureFormat = textureFormat;
            }
        }
    }
}
