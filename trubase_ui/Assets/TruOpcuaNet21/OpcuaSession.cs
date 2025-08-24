using System;
using System.Threading;
using System.Threading.Tasks;
using TruOpcuaNet21.Authentication;
using Workstation.ServiceModel.Ua;
using Workstation.ServiceModel.Ua.Channels;

namespace TruOpcuaNet21
{
    public class OpcuaSession
    {
        private readonly static NLog.Logger logger = NLog.LogManager.GetCurrentClassLogger();

        private readonly ClientSessionChannel channel;
        private readonly ApplicationDescription clientDescription;
        private bool sessionOpen = false;
        private bool channelGood = false;

        public bool FaultOccurred { get; private set; } = false;

        public OpcuaSession(string endpointUrl, AuthenticationSettings authenticationSettings)
        {
            clientDescription = MakeDescription();
            channel = MakeChannel(endpointUrl, authenticationSettings);
        }

        private ClientSessionChannel MakeChannel(string endpointUrl, AuthenticationSettings authenticationSettings)
        {
            IUserIdentity? identity = null;
            ICertificateStore? certificateStore = null;
            string securityPolicy = SecurityPolicyUris.None;

            if (authenticationSettings is AnonymousConnection)
            {
                identity = new AnonymousIdentity(); // no user identity
                channelGood = true;
            }
            else if (authenticationSettings is PasswordConnection pc)
            {
                identity = new UserNameIdentity(pc.user, pc.password); // username / password
                channelGood = true;
            }
            else if (authenticationSettings is SslConnection sslc)
            {
                if (!sslc.FilesGood)
                {
                    channelGood = false;
                    FaultOccurred = true;
                }
                else
                {
                    certificateStore = sslc.certificateStore;
                    (Org.BouncyCastle.X509.X509Certificate? Certificate, Org.BouncyCastle.Crypto.Parameters.RsaKeyParameters? Key)
                        = certificateStore.GetLocalCertificateAsync(clientDescription, null, CancellationToken.None).Result;

                    if (Certificate != null && Key != null)
                    {
                        identity = new X509Identity(Certificate, Key);
                    }

                    securityPolicy = AuthenticationSettingsFactory.SecurityPolicyEnumToString(sslc.securityPolicy);
                    channelGood = true;
                }
            }

            ClientSessionChannel newChannel = new ClientSessionChannel(
                clientDescription,
                certificateStore,
                identity,
                endpointUrl,
                securityPolicy); // no encryption

            newChannel.Opened += (sender, args) => { sessionOpen = true; logger.Info("OPC UA session started."); };
            newChannel.Faulted += (sender, args) => { FaultOccurred = true; sessionOpen = false; logger.Error("OPC UA session faulted."); };
            newChannel.Closed += (sender, args) => { sessionOpen = false; logger.Info("OPC UA session closed."); };

            return newChannel;
        }

        private static ApplicationDescription MakeDescription()
        {
            return new ApplicationDescription
            {
                ApplicationName = "TruPhysics.UaClient",
                ApplicationUri = $"urn:{System.Net.Dns.GetHostName()}:TruPhysics.UaClient",
                ApplicationType = ApplicationType.Client
            };
        }

        ~OpcuaSession()
        {
            CloseSession();
        }

        public void ResetFault()
        {
            logger.Debug("Reset fault flag.");
            FaultOccurred = false;
        }

        public async Task<T> ReadNode<T>(string nodeId, CancellationToken token = default) where T : struct
        {
            try
            {
                ReadRequest readRequest = new ReadRequest()
                {
                    NodesToRead = new ReadValueId?[] {
                    new ReadValueId {
                        NodeId = NodeId.Parse(nodeId),
                        AttributeId = AttributeIds.Value
                    }
                }
                };

                ReadResponse readResult = await channel.ReadAsync(readRequest, token);
                if (token.IsCancellationRequested)
                {
                    return default;
                }

                DataValue?[]? results = readResult.Results;
                if (results != null)
                {
                    DataValue? result = results[0];
                    if (result != null)
                    {
                        object? dataValue = result.GetValue();
                        if (dataValue != null)
                        {
                            logger.Trace("Read {nodeId}: {dataValue}", nodeId, dataValue.ToString());
                            return (T)dataValue;
                        }
                    }
                }
                logger.Error("Could not read {nodeId}", nodeId);
                FaultOccurred = true;
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                {
                    logger.Error(ex, "Problem while reading {nodeId}: {ex.Message}", nodeId, ex.Message);
                }
                FaultOccurred = true;
            }

            return default;
        }

        public async Task WriteNode<T>(string nodeId, T newValue, CancellationToken token = default)
        {
            try
            {
                logger.Trace($"OPCUA write: set {nodeId} to {newValue} begin");

                WriteRequest writeRequest = new WriteRequest()
                {
                    NodesToWrite = new WriteValue?[] {
                        new WriteValue {
                            NodeId = NodeId.Parse(nodeId),
                            AttributeId = AttributeIds.Value,
                            Value = new DataValue(new Variant(newValue))
                        }
                    }
                };

                WriteResponse writeResult = await channel.WriteAsync(writeRequest, token);
                if (token.IsCancellationRequested)
                {
                    return;
                }

                if (writeResult.Results != null)
                {
                    if (writeResult.Results.Length != 1)
                    {
                        logger.Error("Unexpected number of write results when writing {newValue}", newValue);
                        FaultOccurred = true;
                        return;
                    }

                    string errorString = string.Empty;
                    StatusCode result = writeResult.Results[0];

                    if (StatusCode.IsBad(result))
                    {
                        errorString += "IsBad";
                    }
                    if (StatusCode.IsUncertain(result))
                    {
                        errorString += "IsUncertain";
                    }
                    if (StatusCode.IsStructureChanged(result))
                    {
                        errorString += "IsStructureChanged";
                    }
                    if (StatusCode.IsSemanticsChanged(result))
                    {
                        errorString += "IsSemanticsChanged";
                    }
                    if (StatusCode.IsOverflow(result))
                    {
                        errorString += "IsOverflow";
                    }

                    if (errorString != string.Empty)
                    {
                        logger.Error("Could not write {nodeId}. Write result is {errorString}", nodeId, errorString);
                        FaultOccurred = true;
                    }
                }
                else
                {
                    logger.Error("No write results");
                    FaultOccurred = true;
                }

                logger.Trace($"OPCUA write: set {nodeId} to {newValue} finished");
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                {
                    logger.Error(ex, "Problem while writing {nodeId}: {ex.Message}", nodeId, ex.Message);
                }
                FaultOccurred = true;
            }

            return;
        }

        public bool StartSession()
        {
            if (!channelGood)
            {
                logger.Error($"Could not start OPCUA session");
                return false;
            }

            try
            {
                if (!sessionOpen)
                {
                    ResetFault();
                    channel.OpenAsync().Wait();

                    logger.Info("Opened session with endpoint '{channel.RemoteEndpoint.EndpointUrl}'.", channel.RemoteEndpoint.EndpointUrl);
                    logger.Info("SecurityPolicy: '{channel.RemoteEndpoint.SecurityPolicyUri}'.", channel.RemoteEndpoint.SecurityPolicyUri);
                    logger.Info("SecurityMode: '{channel.RemoteEndpoint.SecurityMode}'.", channel.RemoteEndpoint.SecurityMode);
                    logger.Info("UserIdentityToken: '{channel.UserIdentity}'.", channel.UserIdentity);
                }

                return true;
            }
            catch (Exception ex)
            {
                logger.Error("Problem while starting OPC UA session: {ex.Message}", ex.Message);
                channel.AbortAsync().Wait();
                logger.Error("OPC UA session aborted.");

                return false;
            }
        }

        public void CloseSession()
        {
            try
            {
                if (sessionOpen)
                {
                    logger.Info("Closing OPC UA session.");
                    channel.CloseAsync().Wait();
                }
            }
            catch (Exception ex)
            {
                logger.Error("Problem while closing OPC UA session: {ex.Message}", ex.Message);
                channel.AbortAsync().Wait();
                logger.Error("OPC UA session aborted.");
            }
        }
    }
}
