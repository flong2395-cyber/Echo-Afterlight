namespace EchoAfterlight.Core
{
    public interface ICheckpointRestoreStatus
    {
        bool IsInitialLoadComplete { get; }
        bool HasRestoredCheckpoint { get; }
    }
}
