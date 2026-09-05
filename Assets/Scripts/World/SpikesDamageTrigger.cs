using UnityEngine;

namespace EchoAfterlight.World
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class SpikesDamageTrigger : MonoBehaviour
    {
        private Spikes spikes;

        private void Awake()
        {
            spikes = GetComponentInParent<Spikes>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            spikes?.HandleDamageContact(other);
        }
    }
}
