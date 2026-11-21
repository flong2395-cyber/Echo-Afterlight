using UnityEngine;
using UnityCamera = UnityEngine.Camera;

namespace EchoAfterlight.Visuals.Water
{
    public enum ReflectionQuality2D { Low, Medium, High }
    public enum ReflectionDebugView2D { Off, RawRenderTexture, ProjectedRegion }

    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class ReflectiveWater2D : MonoBehaviour
    {
        private const float MinimumDimension = 0.1f;

        private static readonly int ReflectionAvailableId = Shader.PropertyToID("_ReflectionAvailable");
        private static readonly int ReflectionPlaneWorldYId = Shader.PropertyToID("_ReflectionPlaneWorldY");
        private static readonly int ReflectionDebugViewId = Shader.PropertyToID("_ReflectionDebugView");
        private static readonly int WaterTintId = Shader.PropertyToID("_WaterTint");
        private static readonly int ReflectionTintId = Shader.PropertyToID("_ReflectionTint");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
        private static readonly int ReflectionIntensityId = Shader.PropertyToID("_ReflectionIntensity");
        private static readonly int WaveAmplitudeId = Shader.PropertyToID("_WaveAmplitude");
        private static readonly int WaveScaleId = Shader.PropertyToID("_WaveScale");
        private static readonly int WaveSpeedId = Shader.PropertyToID("_WaveSpeed");
        private static readonly int SecondaryWaveStrengthId = Shader.PropertyToID("_SecondaryWaveStrength");
        private static readonly int SecondaryWaveScaleId = Shader.PropertyToID("_SecondaryWaveScale");
        private static readonly int SecondaryWaveSpeedId = Shader.PropertyToID("_SecondaryWaveSpeed");
        private static readonly int ReflectionDistortionId = Shader.PropertyToID("_ReflectionDistortion");
        private static readonly int DistortionDepthId = Shader.PropertyToID("_DistortionDepth");
        private static readonly int VisibleDepthId = Shader.PropertyToID("_VisibleDepth");
        private static readonly int SurfaceShimmerStrengthId = Shader.PropertyToID("_SurfaceShimmerStrength");
        private static readonly int SurfaceShimmerSpeedId = Shader.PropertyToID("_SurfaceShimmerSpeed");
        private static readonly int DepthFadeId = Shader.PropertyToID("_DepthFade");
        private static readonly int SurfaceSoftnessId = Shader.PropertyToID("_SurfaceSoftness");
        private static readonly int BlurStrengthId = Shader.PropertyToID("_BlurStrength");

        [Header("Geometry")]
        [Tooltip("Horizontal size in this object's local units.")]
        [SerializeField, Min(MinimumDimension)] private float width = 24f;
        [Tooltip("Depth below the surface. Changing it keeps the surface level fixed.")]
        [SerializeField, Min(MinimumDimension)] private float visibleHeight = 4f;
        [Tooltip("Moves the visual area sideways without moving this GameObject.")]
        [SerializeField] private float horizontalOffset;
        [Tooltip("Explicit local height of the calm reflection plane and water level.")]
        [SerializeField] private float surfaceLevelOffset;
        [SerializeField] private SpriteRenderer reflectionDisplay;

        [Header("Reflection")]
        [SerializeField] private ReflectionQuality2D quality = ReflectionQuality2D.Medium;
        [SerializeField, InspectorName("Reflection Strength"), Range(0f, 1f)] private float reflectionIntensity = 0.68f;
        [SerializeField] private Color reflectionTint = new(0.88f, 0.78f, 1f, 1f);
        [SerializeField, Range(0f, 2f)] private float blurStrength = 0.7f;

        [Header("Diagnostics")]
        [SerializeField] private ReflectionDebugView2D debugView;

        [Header("Water Appearance")]
        [SerializeField] private Color waterTint = new(0.08f, 0.14f, 0.22f, 1f);
        [SerializeField, InspectorName("Water Opacity"), Range(0f, 1f)] private float opacity = 0.82f;
        [SerializeField, Min(0.05f)] private float depthFade = 1.35f;
        [Tooltip("World-space softness of the animated surface edge.")]
        [SerializeField, Range(0.001f, 0.2f)] private float surfaceSoftness = 0.025f;

        [Header("Calm Waves")]
        [Tooltip("World-space height of the animated silhouette. It does not change colliders.")]
        [SerializeField, InspectorName("Wave Height"), Range(0f, 0.3f)] private float waveAmplitude = 0.08f;
        [SerializeField, InspectorName("Primary Frequency"), Range(0.1f, 12f)] private float waveScale = 1.35f;
        [SerializeField, InspectorName("Primary Speed"), Range(-2f, 2f)] private float waveSpeed = 0.32f;
        [SerializeField, InspectorName("Secondary Strength"), Range(0f, 1f)] private float secondaryWaveStrength = 0.38f;
        [SerializeField, InspectorName("Secondary Frequency"), Range(0.1f, 12f)] private float secondaryWaveScale = 2.15f;
        [SerializeField, InspectorName("Secondary Speed"), Range(-2f, 2f)] private float secondaryWaveSpeed = -0.21f;
        [SerializeField, Range(0f, 0.03f)] private float reflectionDistortion = 0.009f;
        [Tooltip("World-space depth over which reflection distortion fades away.")]
        [SerializeField, Min(0.05f)] private float distortionDepth = 0.9f;
        [SerializeField, Range(0f, 0.25f)] private float surfaceShimmerStrength = 0.05f;
        [SerializeField, Range(-2f, 2f)] private float surfaceShimmerSpeed = 0.1f;

        private MaterialPropertyBlock propertyBlock;
        private Matrix4x4 lastEditorLocalToWorld;
        private bool geometryRefreshPending = true;

#if UNITY_EDITOR
        public static event System.Action<ReflectiveWater2D> EditorGeometryRefreshRequested;
#endif

        internal ReflectionQuality2D Quality => quality;
        internal Renderer DisplayRenderer => reflectionDisplay;
        internal float ReflectionPlaneWorldY => transform.TransformPoint(new Vector3(horizontalOffset, surfaceLevelOffset, 0f)).y;
        internal float SurfaceWaveHeightWorld => LocalVerticalDistanceToWorld(waveAmplitude);

        public float Width => width;
        public float VisibleHeight => visibleHeight;
        public float HorizontalOffset => horizontalOffset;
        public float SurfaceLevelOffset => surfaceLevelOffset;
        public SpriteRenderer ReflectionDisplay => reflectionDisplay;

        private void Reset()
        {
            reflectionDisplay = GetComponentInChildren<SpriteRenderer>(true);
            RequestGeometryRefresh();
        }

        private void Awake()
        {
            if (reflectionDisplay == null)
                reflectionDisplay = GetComponentInChildren<SpriteRenderer>(true);

            propertyBlock = new MaterialPropertyBlock();
            geometryRefreshPending = true;
            ApplyWaterLayer();
        }

        private void OnEnable()
        {
            RequestGeometryRefresh();
            if (!Application.isPlaying)
            {
                UpdateMaterial(false);
                lastEditorLocalToWorld = transform.localToWorldMatrix;
            }
            ReflectiveWater2DRenderer.Register(this);
        }

        private void Start()
        {
            if (Application.isPlaying)
                ApplyPendingGeometry();
        }

        private void Update()
        {
            if (Application.isPlaying)
            {
                if (geometryRefreshPending)
                    ApplyPendingGeometry();
                return;
            }

            if (transform.localToWorldMatrix == lastEditorLocalToWorld)
                return;

            lastEditorLocalToWorld = transform.localToWorldMatrix;
            UpdateMaterial(false);
        }

        private void OnDisable()
        {
            ReflectiveWater2DRenderer.Unregister(this);
            ClearReflectionTexture();
        }

        private void OnValidate()
        {
            width = Mathf.Max(MinimumDimension, width);
            visibleHeight = Mathf.Max(MinimumDimension, visibleHeight);
            depthFade = Mathf.Max(0.05f, depthFade);
            distortionDepth = Mathf.Max(0.05f, distortionDepth);
            RequestGeometryRefresh();
        }

        internal bool IsVisibleFrom(UnityCamera sourceCamera)
        {
            if (!isActiveAndEnabled || reflectionDisplay == null || !reflectionDisplay.enabled)
                return false;

            Bounds bounds = reflectionDisplay.bounds;
            Vector3 minimum = sourceCamera.WorldToViewportPoint(bounds.min);
            Vector3 maximum = sourceCamera.WorldToViewportPoint(bounds.max);
            if (minimum.z < 0f && maximum.z < 0f)
                return false;

            float minX = Mathf.Min(minimum.x, maximum.x);
            float maxX = Mathf.Max(minimum.x, maximum.x);
            float minY = Mathf.Min(minimum.y, maximum.y);
            float maxY = Mathf.Max(minimum.y, maximum.y);
            return maxX >= 0f && minX <= 1f && maxY >= 0f && minY <= 1f;
        }

        internal void EncapsulateReflectionSourceRange(UnityCamera sourceCamera, ref float minimumSourceY, ref float maximumSourceY)
        {
            if (reflectionDisplay == null || !sourceCamera.orthographic)
                return;

            Bounds bounds = reflectionDisplay.bounds;
            float cameraMinimumY = sourceCamera.transform.position.y - sourceCamera.orthographicSize;
            float cameraMaximumY = sourceCamera.transform.position.y + sourceCamera.orthographicSize;
            float planeY = ReflectionPlaneWorldY;
            float visibleWaterMinimumY = Mathf.Max(bounds.min.y, cameraMinimumY);
            float visibleWaterMaximumY = Mathf.Min(Mathf.Min(planeY + SurfaceWaveHeightWorld, cameraMaximumY), bounds.max.y);
            if (visibleWaterMinimumY > visibleWaterMaximumY)
                return;

            minimumSourceY = Mathf.Min(minimumSourceY, 2f * planeY - visibleWaterMaximumY);
            maximumSourceY = Mathf.Max(maximumSourceY, 2f * planeY - visibleWaterMinimumY);
        }

        internal void UpdateMaterial(bool reflectionAvailable)
        {
            if (reflectionDisplay == null)
                return;

            propertyBlock ??= new MaterialPropertyBlock();
            reflectionDisplay.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(ReflectionAvailableId, reflectionAvailable ? 1f : 0f);
            propertyBlock.SetFloat(ReflectionPlaneWorldYId, ReflectionPlaneWorldY);
            propertyBlock.SetFloat(ReflectionDebugViewId, (float)debugView);
            propertyBlock.SetColor(WaterTintId, waterTint);
            propertyBlock.SetColor(ReflectionTintId, reflectionTint);
            propertyBlock.SetFloat(OpacityId, opacity);
            propertyBlock.SetFloat(ReflectionIntensityId, reflectionIntensity);
            propertyBlock.SetFloat(WaveAmplitudeId, SurfaceWaveHeightWorld);
            propertyBlock.SetFloat(WaveScaleId, waveScale);
            propertyBlock.SetFloat(WaveSpeedId, waveSpeed);
            propertyBlock.SetFloat(SecondaryWaveStrengthId, secondaryWaveStrength);
            propertyBlock.SetFloat(SecondaryWaveScaleId, secondaryWaveScale);
            propertyBlock.SetFloat(SecondaryWaveSpeedId, secondaryWaveSpeed);
            propertyBlock.SetFloat(ReflectionDistortionId, reflectionDistortion);
            propertyBlock.SetFloat(DistortionDepthId, LocalVerticalDistanceToWorld(distortionDepth));
            propertyBlock.SetFloat(VisibleDepthId, LocalVerticalDistanceToWorld(visibleHeight));
            propertyBlock.SetFloat(SurfaceShimmerStrengthId, surfaceShimmerStrength);
            propertyBlock.SetFloat(SurfaceShimmerSpeedId, surfaceShimmerSpeed);
            propertyBlock.SetFloat(DepthFadeId, depthFade);
            propertyBlock.SetFloat(SurfaceSoftnessId, LocalVerticalDistanceToWorld(surfaceSoftness));
            propertyBlock.SetFloat(BlurStrengthId, blurStrength);
            reflectionDisplay.SetPropertyBlock(propertyBlock);
        }

        private void ClearReflectionTexture()
        {
            if (reflectionDisplay != null)
                reflectionDisplay.SetPropertyBlock(null);
        }

        public bool ApplyPendingGeometry()
        {
            if (reflectionDisplay == null)
            {
                geometryRefreshPending = false;
                return false;
            }

            // Transparent headroom lets the fragment shader draw crests while the calm
            // reflection plane and the bottom stay at their exact authored positions.
            float crestPadding = waveAmplitude + surfaceSoftness;
            float visualHeight = visibleHeight + crestPadding;
            Transform displayTransform = reflectionDisplay.transform;
            Vector3 desiredPosition = new(horizontalOffset, surfaceLevelOffset + (crestPadding - visibleHeight) * 0.5f, 0f);
            Vector2 desiredSize = new(width, visualHeight);
            bool changed = displayTransform.localPosition != desiredPosition
                || displayTransform.localRotation != Quaternion.identity
                || displayTransform.localScale != Vector3.one
                || reflectionDisplay.drawMode != SpriteDrawMode.Sliced
                || reflectionDisplay.size != desiredSize;

            if (changed)
            {
                displayTransform.localPosition = desiredPosition;
                displayTransform.localRotation = Quaternion.identity;
                displayTransform.localScale = Vector3.one;
                reflectionDisplay.drawMode = SpriteDrawMode.Sliced;
                reflectionDisplay.size = desiredSize;
            }

            geometryRefreshPending = false;
            if (!Application.isPlaying)
            {
                lastEditorLocalToWorld = transform.localToWorldMatrix;
                UpdateMaterial(false);
            }

            return changed;
        }

        private void RequestGeometryRefresh()
        {
            geometryRefreshPending = true;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                EditorGeometryRefreshRequested?.Invoke(this);
#endif
        }

        private float LocalVerticalDistanceToWorld(float localDistance)
        {
            return Mathf.Abs(transform.TransformVector(Vector3.up * localDistance).y);
        }

        private void ApplyWaterLayer()
        {
            int waterLayer = LayerMask.NameToLayer("Water");
            if (waterLayer < 0)
            {
                Debug.LogWarning("ReflectiveWater2D requires a Unity layer named 'Water' to prevent recursive reflection rendering.", this);
                return;
            }

            gameObject.layer = waterLayer;
            if (reflectionDisplay != null)
                reflectionDisplay.gameObject.layer = waterLayer;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.45f, 0.75f, 1f, 0.9f);
            Vector3 left = transform.TransformPoint(new Vector3(horizontalOffset - width * 0.5f, surfaceLevelOffset, 0f));
            Vector3 right = transform.TransformPoint(new Vector3(horizontalOffset + width * 0.5f, surfaceLevelOffset, 0f));
            Gizmos.DrawLine(left, right);
        }

#if UNITY_EDITOR
        public void SetEditorGeometry(float newWidth, float newVisibleHeight, float newHorizontalOffset, float newSurfaceLevelOffset)
        {
            width = Mathf.Max(MinimumDimension, newWidth);
            visibleHeight = Mathf.Max(MinimumDimension, newVisibleHeight);
            horizontalOffset = newHorizontalOffset;
            surfaceLevelOffset = newSurfaceLevelOffset;
            RequestGeometryRefresh();
        }
#endif
    }
}
