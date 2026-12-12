namespace EchoAfterlight.Gameplay
{
    // Execution, safety checks and cooldowns remain in the archer FSM.
    internal static class ForestArcherTactics
    {
        internal static bool PreferBackJump(float distance, float minimumRange, float margin,
            float attackPreference, bool armed, bool canJump, bool canAttack)
        {
            if (!canJump) return false;
            if (distance < minimumRange) return true;
            if (!armed || margin <= 0f || distance >= minimumRange + margin) return false;
            float retreatUtility = 1f - (distance - minimumRange) / margin;
            float attackUtility = canAttack ? System.Math.Max(0f, System.Math.Min(1f, attackPreference)) : 0f;
            return retreatUtility > attackUtility;
        }
    }
}
