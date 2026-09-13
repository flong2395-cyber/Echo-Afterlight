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
}
