using UnityEngine;

namespace EchoAfterlight.World
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class ElectricSurfaceDamageTrigger : MonoBehaviour
    {
        private ElectricSurface surface;

        private void Awake()
        {
            surface = GetComponentInParent<ElectricSurface>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            surface?.HandleDamageContact(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            surface?.HandleDamageContact(other);
        }
    }
}
