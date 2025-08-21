using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class RobotMapLoadingStatus : ApiResponse
        {
            [JsonProperty("loadmap_status")]
            public long LoadmapStatus { get; set; }
        }
    }
}