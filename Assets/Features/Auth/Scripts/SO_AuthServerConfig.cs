using UnityEngine;
namespace TruOS.Features.Auth
{
    [CreateAssetMenu(menuName = "TruOS/Auth Server Config", fileName = "AuthServerConfig")]
    public class SO_AuthServerConfig : ScriptableObject
    {
        [Tooltip("Base URL of the REST auth server, e.g. https://auth.example.com")]
        public string BaseUrl = "http://127.0.0.1:5080";
        public int TimeoutSeconds = 15;
        [Tooltip("When true, the app uses RestAuthService; otherwise the local stub.")]
        public bool UseRestBackend = false;
    }
}
