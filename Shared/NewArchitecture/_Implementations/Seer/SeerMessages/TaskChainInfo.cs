using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class TaskChainInfo : ApiResponse
        {
            [JsonProperty("tasklist_status")]
            public TasklistStatus? TasklistStatus { get; set; }
        }

        public class TasklistStatus
        {
            [JsonProperty("taskListName")]
            public string? TaskListName { get; set; }

            [JsonProperty("taskListStatus")]
            public long TaskListStatus { get; set; }

            [JsonProperty("loop")]
            public bool Loop { get; set; }

            [JsonProperty("actionGroupId")]
            public long ActionGroupId { get; set; }

            [JsonProperty("actionIds")]
            public List<long>? ActionIds { get; set; }
        }
    }
}