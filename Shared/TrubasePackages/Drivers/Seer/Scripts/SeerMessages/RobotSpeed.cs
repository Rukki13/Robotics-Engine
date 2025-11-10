using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class RobotSpeed : ApiResponse
        {
            [JsonProperty("vx")]
            public double Vx { get; set; }

            [JsonProperty("vy")]
            public double Vy { get; set; }

            [JsonProperty("w")]
            public double W { get; set; }

            [JsonProperty("steer")]
            public double Steer { get; set; }

            [JsonProperty("spin")]
            public double Spin { get; set; }

            [JsonProperty("r_vx")]
            public double RVx { get; set; }

            [JsonProperty("r_vy")]
            public double RVy { get; set; }

            [JsonProperty("r_w")]
            public double RW { get; set; }

            [JsonProperty("r_steer")]
            public double RSteer { get; set; }

            [JsonProperty("r_spin")]
            public double RSpin { get; set; }

            [JsonProperty("steer_angles")]
            public List<double>? SteerAngles { get; set; }

            [JsonProperty("r_steer_angles")]
            public List<double>? RSteerAngles { get; set; }

            [JsonProperty("is_stop")]
            public bool IsStop { get; set; }

            public override string ToString()
            {
                StringBuilder sb = new StringBuilder();

                sb.Append(base.ToString());

                sb.AppendLine($"Vx: {Vx}");
                sb.AppendLine($"Vy: {Vy}");
                sb.AppendLine($"W: {W}");
                sb.AppendLine($"Steer: {Steer}");
                sb.AppendLine($"Spin: {Spin}");
                sb.AppendLine($"RVx: {RVx}");
                sb.AppendLine($"RVy: {RVy}");
                sb.AppendLine($"RW: {RW}");
                sb.AppendLine($"RSteer: {RSteer}");
                sb.AppendLine($"RSpin: {RSpin}"); 
                if (SteerAngles != null)
                {
                    sb.AppendLine($"SteerAngles: {string.Join(" ", SteerAngles)}");
                }
                if (RSteerAngles != null)
                {
                    sb.AppendLine($"RSteerAngles: {string.Join(" ", RSteerAngles)}");
                }
                sb.AppendLine($"IsStop: {IsStop}");

                return sb.ToString();
            }
        }
    }
}
