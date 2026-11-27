using UnityEngine;

namespace EchoAfterlight.Gameplay
{
    public sealed class BasicEnemyMeleeAnimationRelay : MonoBehaviour
    {
        [SerializeField] private BasicEnemyMeleeAI owner;

        public void AnimationEvent_OpenSwordHitbox()
        {
            owner?.AnimationEvent_OpenSwordHitbox();
        }

        public void AnimationEvent_CloseSwordHitbox()
        {
            owner?.AnimationEvent_CloseSwordHitbox();
        }

        public void AnimationEvent_CompleteSwordAttack()
        {
            owner?.AnimationEvent_CompleteSwordAttack();
        }

        public void AnimationEvent_CompleteSpecialIdle()
        {
            owner?.AnimationEvent_CompleteSpecialIdle();
        }

        // A harmless end marker keeps generated sprite clips at an exact frame-count duration.
        public void AnimationEvent_ClipEnd()
        {
        }
    }
}
