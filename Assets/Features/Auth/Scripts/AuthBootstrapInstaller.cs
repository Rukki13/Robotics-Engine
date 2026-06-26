using UnityEngine;
namespace TruOS.Features.Auth
{
    /// <summary>Selects the auth backend at startup: REST when configured, else the local stub.</summary>
    public class AuthBootstrapInstaller : MonoBehaviour
    {
        [SerializeField] private SO_AuthServerConfig _config;
        private void Awake()
        {
            if (_config != null && _config.UseRestBackend && !string.IsNullOrEmpty(_config.BaseUrl))
                Auth.Service = new RestAuthService(_config);
            // else: leave Auth.Service as the default LocalAuthService stub
        }
    }
}
