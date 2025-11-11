using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class TaskChainList : ApiResponse
        {
            [JsonProperty("tasklists")]
            public List<string>? Tasklists { get; set; }
        }
    }
}