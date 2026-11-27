using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public sealed class ForestAssassinAnimationRelay : MonoBehaviour
    {
        [SerializeField] private ForestAssassinAI owner;

        public void AnimationEvent_OpenAttackHitbox() => owner?.AnimationEvent_OpenAttackHitbox();
        public void AnimationEvent_CloseAttackHitbox() => owner?.AnimationEvent_CloseAttackHitbox();
        public void AnimationEvent_CompleteAttack() => owner?.AnimationEvent_CompleteAttack();
        public void AnimationEvent_ClipEnd() { }
    }
}
