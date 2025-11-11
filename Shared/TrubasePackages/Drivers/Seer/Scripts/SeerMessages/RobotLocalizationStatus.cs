using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public enum RelocStatus
        {
            Failed = 0, Success = 1, Relocing = 2, Completed = 3
        }

        public class RobotLocalizationStatus : ApiResponse
        {
            [JsonProperty("reloc_status")]
            public RelocStatus RelocStatus { get; set; }
        }
    }
}