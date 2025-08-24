using Workstation.ServiceModel.Ua;

namespace TruOpcuaNet21
{

    namespace Authentication
    {
        public static class AuthenticationSettingsFactory
        {
            public static AuthenticationSettings GetAnonymousConnection()
            {
                return new AnonymousConnection();
            }

            public static AuthenticationSettings GetPasswordConnection(string user, string pw)
            {
                return new PasswordConnection(user, pw);
            }

            public static AuthenticationSettings GetSslConnection(SecurityPolicy securityPolicy, string certificatePath, string keyPath, string pw)
            {
                return new SslConnection(securityPolicy, certificatePath, keyPath, pw);
            }

            public static string SecurityPolicyEnumToString(SecurityPolicy securityPolicy)
            {
                switch (securityPolicy)
                {
                    case SecurityPolicy.None:
                        return SecurityPolicyUris.None;
                    case SecurityPolicy.Basic128Rsa15:
                        return SecurityPolicyUris.Basic128Rsa15;
                    case SecurityPolicy.Basic256:
                        return SecurityPolicyUris.Basic256;
                    case SecurityPolicy.Https:
                        return SecurityPolicyUris.Https;
                    case SecurityPolicy.Basic256Sha256:
                        return SecurityPolicyUris.Basic256Sha256;
                    case SecurityPolicy.Aes128_Sha256_RsaOaep:
                        return SecurityPolicyUris.Aes128_Sha256_RsaOaep;
                    case SecurityPolicy.Aes256_Sha256_RsaPss:
                        return SecurityPolicyUris.Aes256_Sha256_RsaPss;
                    default:
                        throw new System.ArgumentException($"Unknown policy: {securityPolicy}", nameof(securityPolicy));
                }
            }
        }
    }
}
