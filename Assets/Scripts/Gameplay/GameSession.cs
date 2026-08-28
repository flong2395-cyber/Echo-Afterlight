namespace EchoAfterlight.Gameplay
{
    public enum GamePhase
    {
        Boot,
        Exploration,
        Paused
    }

    public sealed class GameSession
    {
        public GamePhase Phase { get; private set; } = GamePhase.Boot;

        public void BeginExploration()
        {
            Phase = GamePhase.Exploration;
        }

        public void Pause()
        {
            Phase = GamePhase.Paused;
        }
    }
}
