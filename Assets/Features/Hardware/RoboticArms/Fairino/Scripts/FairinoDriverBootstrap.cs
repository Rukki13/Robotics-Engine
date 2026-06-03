using UnityEngine;

namespace TruOS.Features.Features.Hardware.Fairino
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