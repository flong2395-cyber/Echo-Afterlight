namespace EchoAfterlight.Core
{
    public interface IEnergyShieldState
    {
        bool IsEnergyShieldActive { get; }
        void NotifyEnergyShieldBlockedHit();
    }
}
