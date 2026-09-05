using System;

namespace EchoAfterlight.Core
{
    public static class CircuitCityPowerState
    {
        private static bool isShutdown;

        public static bool CircuitCityPowerShutdown => isShutdown;
        public static bool IsInitialized { get; private set; }
        public static event Action<bool> Changed;

        public static void Initialize(bool shutdown)
        {
            bool shouldNotify = !IsInitialized || isShutdown != shutdown;
            isShutdown = shutdown;
            IsInitialized = true;
            if (shouldNotify)
            {
                Changed?.Invoke(isShutdown);
            }
        }

        public static void SetCircuitCityPowerShutdown(bool shutdown)
        {
            if (!IsInitialized)
            {
                IsInitialized = true;
            }

            if (isShutdown == shutdown)
            {
                return;
            }

            isShutdown = shutdown;
            Changed?.Invoke(isShutdown);
        }
    }
}
