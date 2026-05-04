using UnityEngine;

namespace TruOS.Shared.Features.Hardware.Fairino
{
    public class FairinoDriverBootstrap : MonoBehaviour
    {
        [SerializeField] private FairinoFR20Driver _driver;

        void Awake()
        {
            _driver.Initialize();
        }
    }
}