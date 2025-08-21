using System;
using System.Collections.Generic;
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
        }
    }
}