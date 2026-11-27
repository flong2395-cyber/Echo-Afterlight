using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public sealed class ForestArcherAnimationRelay : MonoBehaviour
    {
        [SerializeField] private ForestArcherAI owner;
        public void AnimationEvent_FireProjectile() => owner?.AnimationEvent_FireProjectile();
    }
}
