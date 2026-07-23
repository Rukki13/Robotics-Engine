using UnityEngine;

namespace TruOS.Features.Hardware.RoboticArms
{
    /// <summary>
    /// Initializes the <see cref="DobotDriver"/> at startup — the Dobot equivalent of
    /// FairinoDriverBootstrap. Swap this in for FairinoDriverBootstrap on the CityClean
    /// arm GameObject.
    /// </summary>
    public class DobotDriverBootstrap : MonoBehaviour
    {
        [SerializeField] private DobotDriver _driver;

        private void Awake()
        {
            if (_driver == null) { Debug.LogError("[DobotBootstrap] _driver not set."); return; }
            _driver.Initialize();
        }
    }
}
