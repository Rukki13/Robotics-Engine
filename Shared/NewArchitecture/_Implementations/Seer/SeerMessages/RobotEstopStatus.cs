using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class RobotEstopStatus : ApiResponse
        {
            [JsonProperty("driver_emc")]
            public bool DriverEmc { get; set; }

            [JsonProperty("electric")]
            public bool Electric { get; set; }

            [JsonProperty("emergency")]
            public bool Emergency { get; set; }

            [JsonProperty("soft_emc")]
            public bool SoftEmc { get; set; }
        }
    }
}