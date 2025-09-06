using Newtonsoft.Json;

namespace SeerApi
{
    namespace SeerMessages {
        public class RobotForkStatus : ApiResponse
        {
            [JsonProperty("fork_auto_flag")]
            public bool ForkAutoFlag { get; set; }

            [JsonProperty("fork_height")]
            public double ForkHeight { get; set; }

            [JsonProperty("fork_height_in_place")]
            public bool ForkHeightInPlace { get; set; }

            [JsonProperty("fork_pressure_actual")]
            public double ForkPressureActual { get; set; }

            [JsonProperty("forward_in_place")]
            public bool ForwardInPlace { get; set; }

            [JsonProperty("forward_val")]
            public double ForwardVal { get; set; }
        }
    }
}
