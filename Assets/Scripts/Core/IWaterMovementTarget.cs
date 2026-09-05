namespace EchoAfterlight.Core
{
    public interface IWaterMovementTarget
    {
        void EnterWater(object source);
        void ExitWater(object source);
    }
}
