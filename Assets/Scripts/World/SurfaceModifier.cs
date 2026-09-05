using UnityEngine;

namespace EchoAfterlight.World
{
    public enum SurfaceType
    {
        Normal,
        Slippery
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class SurfaceModifier : MonoBehaviour
    {
        [SerializeField] private SurfaceType surfaceType = SurfaceType.Slippery;

        public SurfaceType Type => surfaceType;

        public static SurfaceType GetSurfaceType(Collider2D surfaceCollider)
        {
            if (surfaceCollider == null)
            {
                return SurfaceType.Normal;
            }

            SurfaceModifier modifier = surfaceCollider.GetComponent<SurfaceModifier>();
            if (modifier == null)
            {
                modifier = surfaceCollider.GetComponentInParent<SurfaceModifier>();
            }

            return modifier != null ? modifier.Type : SurfaceType.Normal;
        }
    }
}
