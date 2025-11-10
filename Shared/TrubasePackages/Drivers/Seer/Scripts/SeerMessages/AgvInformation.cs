using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class AgvInformation : ApiResponse
        {
            [JsonProperty("id")]
            public string? Id { get; set; }

            [JsonProperty("vehicle_id")]
            public string? VehicleId { get; set; }

            [JsonProperty("robot_note")]
            public string? RobotNote { get; set; }

            [JsonProperty("version")]
            public string? Version { get; set; }

            [JsonProperty("model")]
            public string? Model { get; set; }

            [JsonProperty("dsp_version")]
            public string? DspVersion { get; set; }

            [JsonProperty("gyro_version")]
            public string? GyroVersion { get; set; }

            [JsonProperty("map_version")]
            public string? MapVersion { get; set; }

            [JsonProperty("model_version")]
            public string? ModelVersion { get; set; }

            [JsonProperty("netprotocol_version")]
            public string? NetprotocolVersion { get; set; }

            [JsonProperty("modbus_version")]
            public string? ModbusVersion { get; set; }

            [JsonProperty("current_map")]
            public string? CurrentMap { get; set; }

            [JsonProperty("current_map_md5")]
            public string? CurrentMapMd5 { get; set; }

            [JsonProperty("model_md5")]
            public string? ModelMd5 { get; set; }

            [JsonProperty("ssid")]
            public string? Ssid { get; set; }

            [JsonProperty("rssi")]
            public double Rssi { get; set; }

            [JsonProperty("ap_addr")]
            public string? ApAddr { get; set; }

            [JsonProperty("current_ip")]
            public string? CurrentIp { get; set; }

            [JsonProperty("MAC")]
            public string? Mac { get; set; }

            [JsonProperty("echoid_type")]
            public string? EchoidType { get; set; }

            [JsonProperty("echoid")]
            public string? Echoid { get; set; }

            [JsonProperty("features")]
            public List<FML>? Features { get; set; }

            public class FML
            {
                [JsonProperty("active")]
                public bool active;
                [JsonProperty("expiry_date")]
                public string? expiry_date;
                [JsonProperty("name")]
                public string? name;

                public override string ToString()
                {
                    return $"[{name} ; active: {active} ; expiry date: {expiry_date}]";
                }
            }

            public override string ToString()
            {
                StringBuilder sb = new StringBuilder();

                sb.Append(base.ToString());

                sb.AppendLine($"Id: {Id}");
                sb.AppendLine($"VehicleId: {VehicleId}");
                sb.AppendLine($"RobotNote: {RobotNote}");
                sb.AppendLine($"Version: {Version}");
                sb.AppendLine($"Model: {Model}");
                sb.AppendLine($"DspVersion: {DspVersion}");
                sb.AppendLine($"GyroVersion: {GyroVersion}");
                sb.AppendLine($"MapVersion: {MapVersion}");
                sb.AppendLine($"ModelVersion: {ModelVersion}");
                sb.AppendLine($"NetprotocolVersion: {NetprotocolVersion}");
                sb.AppendLine($"ModbusVersion: {ModbusVersion}");
                sb.AppendLine($"CurrentMap: {CurrentMap}");
                sb.AppendLine($"CurrentMapMd5: {CurrentMapMd5}");
                sb.AppendLine($"ModelMd5: {ModelMd5}");
                sb.AppendLine($"Ssid: {Ssid}");
                sb.AppendLine($"Rssi: {Rssi}");
                sb.AppendLine($"ApAddr: {ApAddr}");
                sb.AppendLine($"CurrentIp: {CurrentIp}");
                sb.AppendLine($"Mac: {Mac}");
                sb.AppendLine($"EchoidType: {EchoidType}");
                sb.AppendLine($"Echoid: {Echoid}");
                if (Features != null)
                {
                    sb.AppendLine($"Features: {string.Join(" ", Features)}");
                }

                return sb.ToString();
            }
        }
    }
}
