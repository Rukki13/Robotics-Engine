using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.X509;
using Workstation.ServiceModel.Ua;


namespace TruOpcuaNet21
{

    namespace Authentication
    {
        internal class SslConnection : AuthenticationSettings
        {
            internal readonly SecurityPolicy securityPolicy;
            internal readonly ICertificateStore certificateStore;

            public SslConnection(SecurityPolicy securityPolicy, string certificatePath, string keyPath, string pw)
            {
                this.securityPolicy = securityPolicy;
                certificateStore = new TruCertificateStore(certificatePath, keyPath, pw);
            }

            internal bool FilesGood => ((TruCertificateStore)certificateStore).filesGood;

            internal class TruCertificateStore : ICertificateStore
            {
                private readonly static NLog.Logger nloglogger = NLog.LogManager.GetCurrentClassLogger();

                private string certificatePath;
                private string keyPath;
                private string pw;
                internal readonly bool filesGood;

                public TruCertificateStore(string certificatePath, string keyPath, string pw)
                {
                    this.certificatePath = certificatePath;
                    this.keyPath = keyPath;
                    this.pw = pw;

                    filesGood = true;
                    if (!System.IO.File.Exists(certificatePath))
                    {
                        nloglogger.Error($"Certificate file not found.");
                        filesGood = false;
                    }

                    if (!System.IO.File.Exists(keyPath))
                    {
                        nloglogger.Error($"SSL key file not found.");
                        filesGood = false;
                    }
                }

                public Task<(X509Certificate? Certificate, RsaKeyParameters? Key)> GetLocalCertificateAsync(ApplicationDescription applicationDescription, ILogger? logger, CancellationToken token)
                {
                    return Task.Run(() =>
                    {
                        X509Certificate? certificate = null;
                        RsaKeyParameters? keyParam = null;

                        if (System.IO.File.Exists(certificatePath))
                        {
                            byte[] certBytes = System.IO.File.ReadAllBytes(certificatePath);
                            certificate = new X509Certificate(certBytes);
                        }

                        if (System.IO.File.Exists(keyPath))
                        {
                            System.IO.StreamReader fileStream = System.IO.File.OpenText(keyPath);
                            Org.BouncyCastle.OpenSsl.PemReader pemReader = new Org.BouncyCastle.OpenSsl.PemReader(fileStream, new PasswordFinder(pw));
                            object kp = pemReader.ReadObject();
                            keyParam = (RsaKeyParameters)kp;
                        }

                        return (certificate, keyParam);
                    }, token);
                }

                public Task<bool> ValidateRemoteCertificateAsync(X509Certificate certificate, ILogger? logger, CancellationToken token)
                {
                    nloglogger.Info($"Got certificate from OPCUA server");
                    logger?.LogInformation("Got certificate from OPCUA server");
                    return Task.FromResult(true);
                }

                private class PasswordFinder : Org.BouncyCastle.OpenSsl.IPasswordFinder
                {
                    private readonly string pw;

                    public PasswordFinder(string pw)
                    {
                        this.pw = pw;
                    }

                    public char[] GetPassword()
                    {
                        return pw.ToCharArray();
                    }
                }
            }
        }
    }
}
