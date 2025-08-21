using System;
using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class RobotLocation : ApiResponse
        {
            [JsonProperty("x")]
            public double X { get; set; }

            [JsonProperty("y")]
            public double Y { get; set; }

            [JsonProperty("angle")]
            public double Angle { get; set; }

            [JsonProperty("confidence")]
            public double Confidence { get; set; }

            [JsonProperty("current_station")]
            public string? CurrentStation { get; set; }

            [JsonProperty("last_station")]
            public string? LastStation { get; set; }
        }
    }
}