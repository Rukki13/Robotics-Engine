using System;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using TruOS.Features.CommProtocols.XmlRpc;
using TruOS.Features.Utilities.Connections;
using TruOS.Features.Utilities.Logging;

namespace TruOS.Features.Drivers.Fairino
{
    /// <summary>
    /// Fairino robot communication driver (slim version).
    /// Each communication channel (state, command, RPC) has its own <see cref="ManagedConnection"/>
    /// for independent health tracking, reconnection, and diagnostics.
    /// </summary>
    public class Robot
    {
        private XmlRpcClient _rpcClient;

        const string SDK_VERSION = "C#SDK-TruBase-V1.0 (based on V1.2.4)";

        private string robot_ip = "192.168.58.2";

        const int ROBOT_REALTIME_PORT = 20004;
        const int ROBOT_CMD_PORT = 8080;
        const int BUFFER_SIZE = 1024 * 4;

        private volatile bool _shutdownRequested;
        private Thread _stateThread;
        private Thread _cmdSendThread;
        private Thread _cmdRecvThread;

        private bool is_sendcmd = false;
        private string g_sendbuf = "";
        private string g_recvbuf = "";

        private ROBOT_STATE_PKG robot_state_pkg;

        private Log log = null;
        private StatusTCPClient sock_cli_state;
        private TCPClient sock_cli_cmd;

        /// <summary>Connection for the state streaming channel (port 20004).</summary>
        public ManagedConnection StateConnection => sock_cli_state?.Connection;

        /// <summary>Connection for the instant command channel (port 8080).</summary>
        public ManagedConnection CommandConnection => sock_cli_cmd?.Connection;

        /// <summary>Connection for the XML-RPC channel (port 20003). Stateless HTTP, tracks call health.</summary>
        public ManagedConnection RpcConnection { get; private set; }

        private ManagedConnection.Policy _connectionPolicy;
        private int _rpcTimeoutMs = 30000;

        public Robot()
        {
            _rpcClient = new("http://192.168.58.2:20003/RPC2")
            {
                Timeout = _rpcTimeoutMs
            };

            _connectionPolicy = ManagedConnection.Policy.Default;
            RpcConnection = new ManagedConnection("RPC:20003", new ManagedConnection.Policy
            {
                MaxRetries = -1,
                RetryDelay = 0f,
                HeartbeatTimeout = 0f,
            });
        }

        #region Connection

        public void SetReconnectPolicy(ManagedConnection.Policy policy)
        {
            _connectionPolicy = policy;
        }

        public void SetRpcTimeout(int timeoutMs)
        {
            _rpcTimeoutMs = timeoutMs;
            _rpcClient.Timeout = timeoutMs;
        }

        public int RPC(string ip)
        {
            _shutdownRequested = false;
            string url = $"http://{ip}:20003/RPC2";
            _rpcClient.Url = url;
            robot_ip = ip;

            // Create clients with current policy
            sock_cli_state = new StatusTCPClient(ip, ROBOT_REALTIME_PORT, _connectionPolicy);
            sock_cli_state.SetLog(log);

            sock_cli_cmd = new TCPClient(ip, ROBOT_CMD_PORT, _connectionPolicy);
            sock_cli_cmd.SetLog(log);

            // Wire up reconnection: when ManagedConnection says "reconnect", we do it
            sock_cli_state.Connection.OnConnectRequested += () => sock_cli_state.TryConnect();
            sock_cli_cmd.Connection.OnConnectRequested += () => sock_cli_cmd.TryConnect();

            // Connect state socket
            MyLogger<Robot>.StaticLog($" Connecting state socket to {ip}:{ROBOT_REALTIME_PORT}...");
            sock_cli_state.Connection.RequestConnect();
            MyLogger<Robot>.StaticLog($" State socket result: {sock_cli_state.Connection.CurrentState}");

            if (!sock_cli_state.Connection.IsConnected)
            {
                MyLogger<Robot>.StaticLogError($" State socket FAILED. ManagedConnection state: {sock_cli_state.Connection.CurrentState}, retries: {sock_cli_state.Connection.RetryCount}");
                return (int)RobotError.ERR_SOCKET_COM_FAILED;
            }

            // Connect command socket
            MyLogger<Robot>.StaticLog($" Connecting command socket to {ip}:{ROBOT_CMD_PORT}...");
            sock_cli_cmd.Connection.RequestConnect();
            MyLogger<Robot>.StaticLog($" Command socket result: {sock_cli_cmd.Connection.CurrentState}");

            if (!sock_cli_cmd.Connection.IsConnected)
            {
                MyLogger<Robot>.StaticLogError($" Command socket FAILED. ManagedConnection state: {sock_cli_cmd.Connection.CurrentState}, retries: {sock_cli_cmd.Connection.RetryCount}");
                // State socket connected but command didn't — clean up state socket
                sock_cli_state.Dispose();
                return (int)RobotError.ERR_SOCKET_COM_FAILED;
            }

            // Mark RPC as connected (stateless HTTP, but we track health)
            RpcConnection.NotifyConnected();

            // Start background threads
            _stateThread = new Thread(RobotStateRoutineThread) { IsBackground = true };
            _stateThread.Start();

            _cmdSendThread = new Thread(RobotInstCmdSendRoutineThread) { IsBackground = true };
            _cmdSendThread.Start();

            _cmdRecvThread = new Thread(RobotInstCmdRecvRoutineThread) { IsBackground = true };
            _cmdRecvThread.Start();

            MyLogger<Robot>.StaticLog($" All sockets connected, {3} background threads started.");
            return (int)RobotError.ERR_SUCCESS;
        }

        public int CloseRPC()
        {
            // 1. Signal threads to stop
            _shutdownRequested = true;

            // 2. Close sockets FIRST — this unblocks any threads stuck in Receive()
            log?.LogInfo("CloseRPC: disposing sockets...");
            sock_cli_state?.Dispose();
            sock_cli_cmd?.Dispose();
            RpcConnection.RequestDisconnect();

            // 3. Wait for threads to finish (with timeout to prevent hanging)
            const int joinTimeoutMs = 2000;

            if (_stateThread != null && !_stateThread.Join(joinTimeoutMs))
                log?.LogWarn("CloseRPC: state thread did not exit in time");
            if (_cmdSendThread != null && !_cmdSendThread.Join(joinTimeoutMs))
                log?.LogWarn("CloseRPC: cmd send thread did not exit in time");
            if (_cmdRecvThread != null && !_cmdRecvThread.Join(joinTimeoutMs))
                log?.LogWarn("CloseRPC: cmd recv thread did not exit in time");

            _stateThread = null;
            _cmdSendThread = null;
            _cmdRecvThread = null;
            sock_cli_state = null;
            sock_cli_cmd = null;

            log?.LogInfo("CloseRPC: done");
            log?.LogClose();

            return 0;
        }

        /// <summary>
        /// Returns true if any communication channel is in a failed or disconnected state.
        /// </summary>
        public bool HasConnectionError()
        {
            if (sock_cli_state != null && !sock_cli_state.Connection.IsConnected
                && sock_cli_state.Connection.CurrentState == ManagedConnection.State.Failed)
                return true;

            if (sock_cli_cmd != null && !sock_cli_cmd.Connection.IsConnected
                && sock_cli_cmd.Connection.CurrentState == ManagedConnection.State.Failed)
                return true;

            if (RpcConnection.CurrentState == ManagedConnection.State.Failed)
                return true;

            return false;
        }

        /// <summary>
        /// Returns true if all communication channels are connected.
        /// </summary>
        public bool IsFullyConnected()
        {
            return (sock_cli_state?.Connection.IsConnected ?? false)
                && (sock_cli_cmd?.Connection.IsConnected ?? false)
                && RpcConnection.IsConnected;
        }

        #endregion

        #region Info

        public int GetSDKVersion(ref string version)
        {
            version = SDK_VERSION;
            log?.LogInfo($"GetSDKVersion(ref {version})");
            return 0;
        }

        public int GetControllerIP(ref string ip)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                object[] result = _rpcClient.CallArray("GetControllerIP", "");
                RpcConnection.NotifyHeartbeat();
                int rtn = Convert.ToInt32(result[0]);
                ip = (string)result[1];
                log?.LogInfo($"GetControllerIP(ref {ip}) : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        #endregion

        #region Robot State & Mode

        public int Mode(int mode)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                int rtn = _rpcClient.CallInt("Mode", mode);
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"Mode({mode}) : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        public int RobotEnable(byte state)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                int rtn = _rpcClient.CallInt("RobotEnable", (int)state);
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"RobotEnable({state}) : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        public int ResetAllError()
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                int rtn = _rpcClient.CallInt("ResetAllError");
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"ResetAllError() : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        /// <summary>
        /// Set the global speed override (velocity ratio). <paramref name="vel"/> is a percentage [0-100]
        /// that scales ALL robot motion — the same value as the WebApp/teach-pendant speed slider.
        /// </summary>
        public int SetSpeed(int vel)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                int rtn = _rpcClient.CallInt("SetSpeed", vel);
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"SetSpeed({vel}) : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        /// <summary>
        /// Set the global acceleration scale. <paramref name="acc"/> is a percentage of the robot's
        /// acceleration. This is the global lever the per-command MoveL/MoveJ acc parameter cannot reach.
        /// </summary>
        public int SetOaccScale(double acc)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                int rtn = _rpcClient.CallInt("SetOaccScale", acc);
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"SetOaccScale({acc}) : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        /// <summary>
        /// Set a control-box digital output. <paramref name="id"/> = DO number (0-based),
        /// <paramref name="status"/> 0=off/1=on, <paramref name="smooth"/> 0=off,
        /// <paramref name="block"/> 0=blocking/1=non-blocking.
        /// </summary>
        public int SetDO(int id, byte status, byte smooth = 0, byte block = 0)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                int rtn = _rpcClient.CallInt("SetDO", id, (int)status, (int)smooth, (int)block);
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"SetDO({id},{status},{smooth},{block}) : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        public int GetSafetyCode()
        {
            if (robot_state_pkg.safety_stop0_state == 1 || robot_state_pkg.safety_stop1_state == 1)
                return 99;
            return 0;
        }

        public ROBOT_STATE_PKG GetRobotStatePkg()
        {
            return robot_state_pkg;
        }

        #endregion

        #region Joint & Pose Reading

        public int GetActualJointPosDegree(byte flag, ref JointPos jPos)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;

            if (robot_state_pkg.jt_cur_pos == null)
                return (int)RobotError.ERR_SOCKET_COM_FAILED;

            if (jPos.jPos == null)
                jPos.jPos = new double[6];

            for (int i = 0; i < 6; i++)
                jPos.jPos[i] = robot_state_pkg.jt_cur_pos[i];

            return 0;
        }

        public int GetActualJointPosRadian(byte flag, ref JointPos jPos)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                object[] result = _rpcClient.CallArray("GetActualJointPosRadian", (int)flag);
                RpcConnection.NotifyHeartbeat();
                if (Convert.ToInt32(result[0]) == 0)
                {
                    for (int i = 0; i < 6; i++)
                        jPos.jPos[i] = Convert.ToDouble(result[i + 1]);
                }
                return Convert.ToInt32(result[0]);
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        public int GetActualTCPPose(byte flag, ref DescPose desc_pos)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;

            if (robot_state_pkg.tl_cur_pos == null)
                return (int)RobotError.ERR_SOCKET_COM_FAILED;

            desc_pos.tran.x = robot_state_pkg.tl_cur_pos[0];
            desc_pos.tran.y = robot_state_pkg.tl_cur_pos[1];
            desc_pos.tran.z = robot_state_pkg.tl_cur_pos[2];
            desc_pos.rpy.rx = robot_state_pkg.tl_cur_pos[3];
            desc_pos.rpy.ry = robot_state_pkg.tl_cur_pos[4];
            desc_pos.rpy.rz = robot_state_pkg.tl_cur_pos[5];

            return 0;
        }

        public int GetForwardKin(JointPos joint_pos, ref DescPose desc_pos)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                object[] result = _rpcClient.CallArray("GetForwardKin", joint_pos.jPos);
                RpcConnection.NotifyHeartbeat();
                if (Convert.ToInt32(result[0]) == 0)
                {
                    desc_pos.tran.x = Convert.ToDouble(result[1]);
                    desc_pos.tran.y = Convert.ToDouble(result[2]);
                    desc_pos.tran.z = Convert.ToDouble(result[3]);
                    desc_pos.rpy.rx = Convert.ToDouble(result[4]);
                    desc_pos.rpy.ry = Convert.ToDouble(result[5]);
                    desc_pos.rpy.rz = Convert.ToDouble(result[6]);
                }
                return Convert.ToInt32(result[0]);
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        /// <summary>
        /// Inverse kinematics: joint solution for a Cartesian pose. <paramref name="type"/> 0 = pose is
        /// absolute (base frame); <paramref name="config"/> -1 = solve for the configuration nearest the
        /// current joints (so a MoveL/MoveJ seed stays close to where the arm is now).
        /// </summary>
        public int GetInverseKin(int type, DescPose desc_pos, int config, ref JointPos joint_pos)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                // The controller's GetInverseKin takes 3 params: type (i4), the pose as ONE 6-element
                // array [x,y,z,rx,ry,rz], and config (i4) — NOT 8 flat/array-wrapped values. Verified
                // live against the FR controller (fault -502 "requests 3 items" otherwise).
                double[] pose =
                {
                    desc_pos.tran.x, desc_pos.tran.y, desc_pos.tran.z,
                    desc_pos.rpy.rx, desc_pos.rpy.ry, desc_pos.rpy.rz,
                };

                object[] result = _rpcClient.CallArray("GetInverseKin", new object[] { type, pose, config });
                RpcConnection.NotifyHeartbeat();
                if (Convert.ToInt32(result[0]) == 0)
                {
                    if (joint_pos.jPos == null) joint_pos.jPos = new double[6];
                    for (int i = 0; i < 6; i++)
                        joint_pos.jPos[i] = Convert.ToDouble(result[i + 1]);
                }
                return Convert.ToInt32(result[0]);
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        #endregion

        #region Movement Commands

        public int MoveJ(JointPos joint_pos, DescPose desc_pos, int tool, int user, float vel, float acc, float ovl, ExaxisPos epos, float blendT, byte offset_flag, DescPose offset_pos)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            if (GetSafetyCode() != 0) return GetSafetyCode();

            try
            {
                double[] joint = joint_pos.jPos;
                double[] desc = new double[6] { desc_pos.tran.x, desc_pos.tran.y, desc_pos.tran.z, desc_pos.rpy.rx, desc_pos.rpy.ry, desc_pos.rpy.rz };
                double[] exteraxis = epos.ePos;
                double[] offect = new double[6] { offset_pos.tran.x, offset_pos.tran.y, offset_pos.tran.z, offset_pos.rpy.rx, offset_pos.rpy.ry, offset_pos.rpy.rz };

                int rtn = _rpcClient.CallInt("MoveJ", joint, desc, tool, user, (double)vel, (double)acc, (double)ovl, exteraxis, (double)blendT, (int)offset_flag, offect);
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"MoveJ() : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        public int MoveJ(JointPos joint_pos, int tool, int user, float vel, float acc, float ovl, ExaxisPos epos, float blendT, byte offset_flag, DescPose offset_pos)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            if (GetSafetyCode() != 0) return GetSafetyCode();

            DescPose desc_pos = new DescPose(0, 0, 0, 0, 0, 0);
            int errcode = GetForwardKin(joint_pos, ref desc_pos);
            if (errcode != 0)
            {
                log?.LogError($"MoveJ GetForwardKin failed rtn is {errcode}");
                return errcode;
            }

            return MoveJ(joint_pos, desc_pos, tool, user, vel, acc, ovl, epos, blendT, offset_flag, offset_pos);
        }

        public int MoveL(JointPos joint_pos, DescPose desc_pos, int tool, int user, float vel, float acc, float ovl, float blendR, int blendMode, ExaxisPos epos, int search, int offset_flag, DescPose offset_pos, float oacc = 0, int velAccParamMode = 0)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            if (GetSafetyCode() != 0) return GetSafetyCode();

            try
            {
                object[] moveLParams = new object[33];
                moveLParams[0] = (double)joint_pos.jPos[0];
                moveLParams[1] = (double)joint_pos.jPos[1];
                moveLParams[2] = (double)joint_pos.jPos[2];
                moveLParams[3] = (double)joint_pos.jPos[3];
                moveLParams[4] = (double)joint_pos.jPos[4];
                moveLParams[5] = (double)joint_pos.jPos[5];
                moveLParams[6] = (double)desc_pos.tran.x;
                moveLParams[7] = (double)desc_pos.tran.y;
                moveLParams[8] = (double)desc_pos.tran.z;
                moveLParams[9] = (double)desc_pos.rpy.rx;
                moveLParams[10] = (double)desc_pos.rpy.ry;
                moveLParams[11] = (double)desc_pos.rpy.rz;
                moveLParams[12] = tool;
                moveLParams[13] = user;
                moveLParams[14] = (double)vel;
                moveLParams[15] = (double)acc;
                moveLParams[16] = (double)ovl;
                moveLParams[17] = (double)blendR;
                moveLParams[18] = blendMode;
                moveLParams[19] = (double)epos.ePos[0];
                moveLParams[20] = (double)epos.ePos[1];
                moveLParams[21] = (double)epos.ePos[2];
                moveLParams[22] = (double)epos.ePos[3];
                moveLParams[23] = search;
                moveLParams[24] = offset_flag;
                moveLParams[25] = (double)offset_pos.tran.x;
                moveLParams[26] = (double)offset_pos.tran.y;
                moveLParams[27] = (double)offset_pos.tran.z;
                moveLParams[28] = (double)offset_pos.rpy.rx;
                moveLParams[29] = (double)offset_pos.rpy.ry;
                moveLParams[30] = (double)offset_pos.rpy.rz;
                moveLParams[31] = (double)oacc;
                moveLParams[32] = velAccParamMode;

                int rtn = _rpcClient.CallInt("MoveL", new object[] { moveLParams });
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"MoveL() : {rtn}");

                if ((robot_state_pkg.main_code != 0 || robot_state_pkg.sub_code != 0) && rtn == 0)
                    rtn = 14;

                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        public int StartJOG(int refType, int nb, int dir, float vel, float acc, float max_dis)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            if (GetSafetyCode() != 0) return GetSafetyCode();
            try
            {
                int rtn = _rpcClient.CallInt("StartJOG", refType, nb, dir, (double)vel, (double)acc, (double)max_dis);
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"StartJOG({refType},{nb},{dir},{vel},{acc},{max_dis}) : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        public int StopJOG(byte stopType)
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                int rtn = _rpcClient.CallInt("StopJOG", (int)stopType);
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"StopJOG({stopType}) : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        public int ImmStopJOG()
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                int rtn = _rpcClient.CallInt("ImmStopJOG");
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"ImmStopJOG() : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        public int JogAxis(int refType, int axis, double distance, float vel = 20f, float acc = 100f)
        {
            int dir = distance >= 0 ? 1 : 0;
            float absDist = (float)Math.Abs(distance);
            int err = StartJOG(refType, axis, dir, vel, acc, absDist);
            return err;
        }

        public int MoveTCPOffset(double dx, double dy, double dz, float vel = 20f, float acc = 100f)
        {
            int err = 0;
            if (dx != 0)
            {
                err = JogAxis(2, 1, dx, vel, acc);
                if (err != 0) return err;
            }
            if (dy != 0)
            {
                err = JogAxis(2, 2, dy, vel, acc);
                if (err != 0) return err;
            }
            if (dz != 0)
            {
                err = JogAxis(2, 3, dz, vel, acc);
                if (err != 0) return err;
            }
            return err;
        }

        public int StopMotion()
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;

            // Wait for any pending send to complete
            int waitCount = 0;
            while (is_sendcmd && waitCount < 100)
            {
                Thread.Sleep(10);
                waitCount++;
            }

            g_sendbuf = "/f/bIII44III102III4IIISTOPIII/b/f";
            is_sendcmd = true;
            log?.LogInfo($"StopMotion()");
            return 0;
        }

        #endregion

        #region Program Control

        public int ProgramRun()
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                int rtn = _rpcClient.CallInt("ProgramRun");
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"ProgramRun() : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        public int ProgramPause()
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                int rtn = _rpcClient.CallInt("ProgramPause");
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"ProgramPause() : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        public int ProgramStop()
        {
            if (HasConnectionError()) return (int)RobotError.ERR_SOCKET_COM_FAILED;
            try
            {
                int rtn = _rpcClient.CallInt("ProgramStop");
                RpcConnection.NotifyHeartbeat();
                log?.LogInfo($"ProgramStop() : {rtn}");
                return rtn;
            }
            catch (Exception ex)
            {
                return HandleRpcException(ex);
            }
        }

        #endregion

        #region Logging

        public int LoggerInit(FrLogType logType = FrLogType.DIRECT, FrLogLevel logLevel = FrLogLevel.INFO, string filePath = "", int saveFileNum = 10, int saveDays = 10)
        {
            if (log != null)
            {
                log.LogInfo("log has already inited");
                return 0;
            }
            if (!Directory.Exists(filePath))
                return -6;
            if (saveDays < 1)
                return 4;

            log = new Log(logType, logLevel, filePath, saveFileNum, saveDays);
            log?.LogInfo($"LoggerInit({logType},{logLevel},{filePath},{saveFileNum},{saveDays}) : 0");
            return 0;
        }

        #endregion

        #region Background Threads

        private void RobotStateRoutineThread()
        {
            byte[] state_pkg = new byte[BUFFER_SIZE];
            DateTime lastTick = DateTime.UtcNow;

            try
            {
                while (!_shutdownRequested)
                {
                    // Tick the ManagedConnection timer
                    DateTime now = DateTime.UtcNow;
                    float dt = (float)(now - lastTick).TotalSeconds;
                    lastTick = now;
                    sock_cli_state.Connection.Update(dt);

                    // If not connected, wait for ManagedConnection to schedule reconnection
                    if (!sock_cli_state.Connection.IsConnected)
                    {
                        if (sock_cli_state.Connection.CurrentState == ManagedConnection.State.Failed)
                        {
                            log?.LogError("State socket reconnection exhausted");
                            break;
                        }
                        Thread.Sleep(50);
                        continue;
                    }

                    try
                    {
                        int recvRtn = sock_cli_state.RecvPkg(state_pkg, Marshal.SizeOf(robot_state_pkg));
                        if (recvRtn != 0)
                        {
                            if (recvRtn == -1)
                                continue; // RecvPkg already notified ManagedConnection
                            if (!_shutdownRequested)
                                log?.LogWarn($"State packet error: {recvRtn}");
                            continue;
                        }

                        IntPtr structPtr = Marshal.AllocHGlobal(Marshal.SizeOf(robot_state_pkg));
                        Marshal.Copy(state_pkg, 0, structPtr, Marshal.SizeOf(robot_state_pkg));
                        robot_state_pkg = (ROBOT_STATE_PKG)Marshal.PtrToStructure(structPtr, typeof(ROBOT_STATE_PKG));
                        Marshal.FreeHGlobal(structPtr);
                        Array.Clear(state_pkg, 0, state_pkg.Length);
                    }
                    catch (ObjectDisposedException)
                    {
                        break; // socket closed — either shutdown or Dispose
                    }
                    catch (Exception ex)
                    {
                        if (_shutdownRequested) break;
                        log?.LogError($"State thread exception: {ex.Message}");
                        sock_cli_state.Connection.NotifyDisconnected();
                    }
                }
            }
            catch (Exception ex)
            {
                if (!_shutdownRequested)
                    log?.LogError($"State thread fatal: {ex.Message}");
            }
        }

        private void RobotInstCmdSendRoutineThread()
        {
            DateTime lastTick = DateTime.UtcNow;

            try
            {
                while (!_shutdownRequested)
                {
                    // Tick the ManagedConnection timer
                    DateTime now = DateTime.UtcNow;
                    float dt = (float)(now - lastTick).TotalSeconds;
                    lastTick = now;
                    sock_cli_cmd.Connection.Update(dt);

                    if (!sock_cli_cmd.Connection.IsConnected)
                    {
                        if (sock_cli_cmd.Connection.CurrentState == ManagedConnection.State.Failed)
                        {
                            log?.LogError("Command socket reconnection exhausted");
                            break;
                        }
                        Thread.Sleep(50);
                        continue;
                    }

                    if (is_sendcmd && g_sendbuf.Length > 0)
                    {
                        byte[] sendCmdBytes = System.Text.Encoding.UTF8.GetBytes(g_sendbuf);
                        int sent = sock_cli_cmd.Send(sendCmdBytes);
                        if (sent < 0 && !_shutdownRequested)
                        {
                            log?.LogError("Command send failed");
                            continue;
                        }
                        is_sendcmd = false;
                    }
                    else
                    {
                        Thread.Sleep(10);
                    }
                }
            }
            catch (Exception ex)
            {
                if (!_shutdownRequested)
                    log?.LogError($"Send thread fatal: {ex.Message}");
            }
        }

        private void RobotInstCmdRecvRoutineThread()
        {
            try
            {
                while (!_shutdownRequested)
                {
                    if (!sock_cli_cmd.Connection.IsConnected)
                    {
                        if (sock_cli_cmd.Connection.CurrentState == ManagedConnection.State.Failed)
                            break;
                        Thread.Sleep(50);
                        continue;
                    }

                    byte[] recvBytes = new byte[BUFFER_SIZE];
                    int received = sock_cli_cmd.Receive(recvBytes);
                    if (received < 0)
                        continue; // Dispose or error — TCPClient already handled it
                    g_recvbuf = System.Text.Encoding.UTF8.GetString(recvBytes, 0, received);
                }
            }
            catch (Exception ex)
            {
                if (!_shutdownRequested)
                    log?.LogError($"Recv thread fatal: {ex.Message}");
            }
        }

        #endregion

        #region Internal Helpers

        private int HandleRpcException(Exception ex)
        {
            if (ex is System.Net.WebException || ex is XmlRpcFaultException)
            {
                log?.LogError($"RPC error: {ex.Message}");
                RpcConnection.NotifyDisconnected();
            }
            return (int)RobotError.ERR_RPC_ERROR;
        }

        #endregion
    }
}
