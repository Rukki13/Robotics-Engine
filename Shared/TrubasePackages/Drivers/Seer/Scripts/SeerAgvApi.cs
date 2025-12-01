using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using SeerApi.SeerMessages;
using ApiType = SeerApi.SeerAgvConnection.ApiType;

namespace SeerApi
{
    public class SeerAgvApi
    {
        public readonly IPAddress agvIp;

        private readonly SeerAgvConnection _connection;
        private CancellationTokenSource? _connectionCancel = null;
        private bool _connected = false;

        private static readonly System.Random _taskIdGenerator = new();

        public SeerAgvApi(IPAddress agvIp)
        {
            this.agvIp = agvIp;
            _connection = new SeerAgvConnection(agvIp);
        }

        public SeerAgvApi(string agvIp) : this(IPAddress.Parse(agvIp)) { }

        public void Connect()
        {
            if (!_connected)
            {
                _connectionCancel ??= new CancellationTokenSource();
                _connection.Connect();
                _connected = true;
            }
        }

        public void Disconnect()
        {
            if (_connected)
            {
                _connectionCancel?.Cancel();
                _connectionCancel?.Dispose();
                _connectionCancel = null;

                _connection.Disconnect();
                _connected = false;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public AgvInformation GetAgvInformation()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(1000, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    AgvInformation apiResponse = JsonConvert.DeserializeObject<AgvInformation>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public AvailableMapData GetAvailableMaps()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0514, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    AvailableMapData apiResponse = JsonConvert.DeserializeObject<AvailableMapData>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public BlockedStatus GetBlockedStatus()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x03EE, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    BlockedStatus apiResponse = JsonConvert.DeserializeObject<BlockedStatus>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public RobotLocation GetAgvLocation()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x03EC, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    RobotLocation apiResponse = JsonConvert.DeserializeObject<RobotLocation>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public RobotSpeed GetAgvSpeed()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x03ED, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    RobotSpeed apiResponse = JsonConvert.DeserializeObject<RobotSpeed>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public TaskChainList GetTaskChainList()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0C2B, ApiType.Navigation, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    TaskChainList apiResponse = JsonConvert.DeserializeObject<TaskChainList>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="taskName"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public TaskChainInfo GetTaskChainInfo(string taskName)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            StringBuilder sb = new();
            sb.Append("{");
            sb.Append($"\"task_list_name\": \"{taskName}\",");
            sb.Append($"\"with_robot_status\": false");
            sb.Append("}");

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0C1D, ApiType.Navigation, sb.ToString(), GetToken()).Result;

            if (response != null)
            {
                try
                {
                    TaskChainInfo apiResponse = JsonConvert.DeserializeObject<TaskChainInfo>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public RobotMapLoadingStatus GetRobotMapLoadingStatus()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x03FE, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    RobotMapLoadingStatus apiResponse = JsonConvert.DeserializeObject<RobotMapLoadingStatus>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public RobotAlarmStatus GetRobotAlarmStatus()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x041A, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    RobotAlarmStatus apiResponse = JsonConvert.DeserializeObject<RobotAlarmStatus>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public RobotBatteryStatus GetRobotBatteryStatus()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x03EF, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    RobotBatteryStatus apiResponse = JsonConvert.DeserializeObject<RobotBatteryStatus>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public RobotEstopStatus GetRobotEstopStatus()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x03F4, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    RobotEstopStatus apiResponse = JsonConvert.DeserializeObject<RobotEstopStatus>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public RobotIoStatus GetRobotIoStatus()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x03F5, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    RobotIoStatus apiResponse = JsonConvert.DeserializeObject<RobotIoStatus>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public RobotNavigationStatus GetRobotNavigationStatus()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            StringBuilder sb = new();
            sb.Append("{");
            sb.Append($"\"simple\": false");
            sb.Append("}");

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x03FC, ApiType.Status, sb.ToString(), GetToken()).Result;

            if (response != null)
            {
                try
                {
                    RobotNavigationStatus apiResponse = JsonConvert.DeserializeObject<RobotNavigationStatus>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public RobotLocalizationStatus GetRobotLocalizationStatus()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x03FD, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    RobotLocalizationStatus apiResponse = JsonConvert.DeserializeObject<RobotLocalizationStatus>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// Why is it called "Package"? No idea!
        /// </summary>
        /// <param name="taskIds"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public RobotTaskStatusPackage GetRobotTaskStatusPackage(string[] taskIds)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            List<string> strings = new();
            foreach (string taskId in taskIds)
            {
                strings.Add($"\"{taskId}\"");
            }

            StringBuilder sb = new();
            sb.Append("{");
            sb.Append($"\"task_ids\": [{string.Join(",", strings)}]");
            sb.Append("}");

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x456, ApiType.Status, sb.ToString(), GetToken()).Result;

            if (response != null)
            {
                try
                {
                    RobotTaskStatusPackage apiResponse = JsonConvert.DeserializeObject<RobotTaskStatusPackage>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public RobotForkStatus GetRobotForkStatus()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0404, ApiType.Status, GetToken()).Result;

            if (response != null)
            {
                try
                {
                    RobotForkStatus apiResponse = JsonConvert.DeserializeObject<RobotForkStatus>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// Unit is in m, accurate to 0.001. Coordinate system is world coordinates.
        /// CAREFUL: The <see cref="SeerMap"/> class is based on potentially incomplete documentation and examples.
        /// If there is something missing that you expect to be there, use the <see cref="GetMapJson"/> function to get the unprocessed json string.
        /// 
        /// <para></para>
        /// https://seer-group.feishu.cn/wiki/HzsJwoKR2iXN41kFfRccfk1hnld
        /// </summary>
        /// <param name="mapName"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public SeerMap GetMap(string mapName)
        {
            string? response = GetMapJson(mapName);

            if (response != null)
            {
                return DeserializeMap(response);
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// <see cref="GetMap(string)"/>
        /// </summary>
        /// <param name="mapName"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public string? GetMapJson(string mapName)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0FAB, ApiType.Config, $"{{\"map_name\": \"{mapName}\"}}", GetToken()).Result;

            if (response != null)
            {
                return response.data;
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// <see cref="GetMap(string)"/>
        /// </summary>
        /// <param name="mapJson"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public SeerMap DeserializeMap(string mapJson)
        {
            try
            {
                SeerMap apiResponse = JsonConvert.DeserializeObject<SeerMap>(mapJson);
                CheckApiResponse(apiResponse);
                return apiResponse;
            }
            catch (JsonReaderException jEx)
            {
                throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{mapJson}\".");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="map"></param>
        /// <param name="switchAfterLoading"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse UploadMapToAgv(SeerMap map, bool switchAfterLoading)
        {
            return UploadMapToAgv(JsonConvert.SerializeObject(map), switchAfterLoading);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="mapJson"></param>
        /// <param name="switchAfterLoading"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse UploadMapToAgv(string mapJson, bool switchAfterLoading)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response;
            if (switchAfterLoading)
            {
                response = _connection.SendTcpApiMessage(0x07E9, ApiType.Control, mapJson, GetToken()).Result;
            }
            else
            {
                response = _connection.SendTcpApiMessage(0x0FAA, ApiType.Config, mapJson, GetToken()).Result;
            }

            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="mapName"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse DeleteMapOnAgv(string mapName)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0FAC, ApiType.Config, $"{{\"map_name\": \"{mapName}\"}}", GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="parameters"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse PathNavigation(PathNavigationParameters parameters)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0BEB, ApiType.Navigation, JsonConvert.SerializeObject(parameters), GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse PauseNavigation()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0BB9, ApiType.Navigation, GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse ResumeNavigation()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0BBA, ApiType.Navigation, GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse CancelNavigation()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0BBB, ApiType.Navigation, GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="newMapName"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse SwitchMap(string newMapName)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            StringBuilder sb = new();
            sb.Append("{");
            sb.Append($"\"map_name\": \"{newMapName}\"");
            sb.Append("}");

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x07E6, ApiType.Control, sb.ToString(), GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// m/s, rad/s, ms
        /// </summary>
        /// <param name="linear"></param>
        /// <param name="angular"></param>
        /// <param name="duration"></param>
        /// <exception cref="SeerException"></exception>
        public ApiResponse OpenLoopMotion(double linear, double angular, int duration)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            StringBuilder sb = new();
            sb.Append("{");
            sb.Append($"\"vx\": {linear.ToString(CultureInfo.InvariantCulture)},");
            sb.Append($"\"w\": {angular.ToString(CultureInfo.InvariantCulture)},");
            sb.Append($"\"duration\": {duration.ToString(CultureInfo.InvariantCulture)}");
            sb.Append("}");

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x07DA, ApiType.Control, sb.ToString(), GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="taskName"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse ExecuteTaskChain(string taskName)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            StringBuilder sb = new();
            sb.Append("{");
            sb.Append($"\"name\": \"{taskName}\"");
            sb.Append("}");

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0C22, ApiType.Navigation, sb.ToString(), GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse Relocate()
        {
            return RelocateCall(true, 0.0, 0.0);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <param name="angle"></param>
        /// <param name="length"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse Relocate(double x, double y, double angle = 0, double length = 0)
        {
            return RelocateCall(false, x, y, angle, length);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="isAuto"></param>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <param name="angle"></param>
        /// <param name="length"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        private ApiResponse RelocateCall(bool isAuto, double x, double y, double angle = 0, double length = 0)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            StringBuilder sb = new();
            sb.Append("{");
            sb.Append($"\"isAuto\": {isAuto}");
            sb.Append($"\"x\": {x}");
            sb.Append($"\"y\": {y}");
            if (angle != 0)
            {
                sb.Append($"\"angle\": {angle}");
            }
            if (length != 0)
            {
                sb.Append($"\"length\": {length}");
            }
            sb.Append($"\"home\": false");
            sb.Append("}");

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x07D2, ApiType.Control, sb.ToString(), GetToken()).Result;

            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse CancelRelocation()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x07D4, ApiType.Control, GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse ClearAllAgvErrors()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x0FA9, ApiType.Config, GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse StopForkMotion()
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x1799, ApiType.Other, GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="ioStates"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse SetDigitalOuts((int id, bool state)[] ioStates)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            List<string> subJsons = new();
            foreach ((int id, bool state) in ioStates)
            {
                subJsons.Add($"{{\"id\":{id},\"status\":{state}}}");
            }

            StringBuilder sb = new();
            sb.Append("{");
            sb.Append("[");
            sb.Append(string.Join(",", subJsons));
            sb.Append("]");
            sb.Append("}");

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x1772, ApiType.Other, sb.ToString(), GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <param name="state"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse SetDigitalOut(int id, bool state)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            StringBuilder sb = new();
            sb.Append("{");
            sb.Append($"{{\"id\":{id},\"status\":{state}}}");
            sb.Append("}");

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x1771, ApiType.Other, sb.ToString(), GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;
                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        /// <summary>
        /// Height in m.
        /// </summary>
        /// <param name="height"></param>
        /// <returns></returns>
        /// <exception cref="SeerException"></exception>
        public ApiResponse SetForkHeight(double height)
        {
            if (!_connected)
            {
                throw new SeerException("Not connected to AGV");
            }

            StringBuilder sb = new();
            sb.Append("{");
            sb.Append($"{{\"height\":{height:F6}}}");
            sb.Append("}");

            TcpApiMessage? response = _connection.SendTcpApiMessage(0x1798, ApiType.Other, sb.ToString(), GetToken()).Result;
            if (response != null)
            {
                try
                {
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(response.data);
                    CheckApiResponse(apiResponse);
                    return apiResponse;

                }
                catch (JsonReaderException jEx)
                {
                    throw new SeerException($"Error while parsing json: {jEx}. String that could not be parsed: \"{response.data}\".");
                }
            }
            else
            {
                throw new SeerException($"Unexpected Seer error.");
            }
        }

        private CancellationToken GetToken()
        {
            if (_connectionCancel != null)
            {
                return _connectionCancel.Token;
            }
            else
            {
                return CancellationToken.None;
            }
        }

        internal static string GetTaskId()
        {
            // TODO: Make sure that taskIds are unique both in the sense that they are not reused, and are
            // also not the id of a task that is saved on the robot. Also, I am not sure how long or short
            // task ids can be. I am just going off examples here.
            return _taskIdGenerator.Next(10000000, 999999999).ToString();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="resp"></param>
        /// <param name="callerName"></param>
        /// <exception cref="SeerException"></exception>
        private void CheckApiResponse(ApiResponse resp, [System.Runtime.CompilerServices.CallerMemberName] string callerName = "")
        {
            if (resp.RetCode != 0)
            {
                throw new SeerException(resp, callerName);
            }
        }

        internal class SeerException : Exception
        {
            internal SeerException(ApiResponse apiResponse, string callerName = "") :
                base($"Seer API error. Retcode: {apiResponse.RetCode} Message: {apiResponse.ErrMsg} " +
                    $"{(!string.IsNullOrEmpty(callerName) ? $"Error occurred in: {callerName}" : string.Empty)}")
            { }

            internal SeerException(string message) : base($"Seer error. {message}")
            { }
        }
    }
}
