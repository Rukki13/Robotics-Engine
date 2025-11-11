using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class AvailableMapData : ApiResponse
        {
            [JsonProperty("current_map")]
            public string? CurrentMap { get; set; }

            [JsonProperty("current_map_md5")]
            public string? CurrentMapMd5 { get; set; }

            [JsonProperty("map_files_info")]
            public List<MapFilesInfo>? MapFilesInfo { get; set; }

            [JsonProperty("maps")]
            public List<string>? Maps { get; set; }
        }
        public class MapFilesInfo
        {
            [JsonProperty("modified")]
            public DateTimeOffset Modified { get; set; }

            [JsonProperty("name")]
            public string? Name { get; set; }

            [JsonProperty("size")]
            public double Size { get; set; }
        }
    }
}