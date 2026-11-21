namespace EchoAfterlight.Core
{
    public interface IMovementSpeedMultiplierProvider
    {
        float MovementSpeedMultiplier { get; }
    }

    public interface IAttackDamageMultiplierProvider
    {
        float AttackDamageMultiplier { get; }
    }

    public interface IIncomingDamageMultiplierProvider
    {
        float IncomingDamageMultiplier { get; }
    }

    public interface ISpecialAbilityCooldownMultiplierProvider
    {
        float SpecialAbilityCooldownMultiplier { get; }
    }

    public interface IDamageImmunityProvider
    {
        bool IsDamageImmune { get; }
    }

    public interface IIncomingDamageAbsorber
    {
        bool TryAbsorbIncomingDamage(int damage);
    }
}
