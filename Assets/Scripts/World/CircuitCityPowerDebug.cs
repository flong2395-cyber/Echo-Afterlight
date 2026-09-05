using EchoAfterlight.Core;
using UnityEngine;

namespace EchoAfterlight.World
{
    [DisallowMultipleComponent]
    public sealed class CircuitCityPowerDebug : MonoBehaviour
    {
        [ContextMenu("Power ON")]
        public void PowerOn()
        {
            CircuitCityPowerState.SetCircuitCityPowerShutdown(false);
        }

        [ContextMenu("Power OFF")]
        public void PowerOff()
        {
            CircuitCityPowerState.SetCircuitCityPowerShutdown(true);
        }
    }
}
