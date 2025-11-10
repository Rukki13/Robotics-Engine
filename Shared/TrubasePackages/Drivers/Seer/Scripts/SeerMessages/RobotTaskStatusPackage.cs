using System.Collections.Generic;
using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class RobotTaskStatusPackage : ApiResponse
        {
            [JsonProperty("task_status_package")]
            public TaskStatusPackage? TaskStatusPackage { get; set; }
        }
        public class TaskStatusPackage
        {
            [JsonProperty("closest_target")]
            public string? ClosestTarget { get; set; }

            [JsonProperty("distance")]
            public double Distance { get; set; }

            [JsonProperty("info")]
            public string? Info { get; set; }

            [JsonProperty("percentage")]
            public double Percentage { get; set; }

            [JsonProperty("source_name")]
            public string? SourceName { get; set; }

            [JsonProperty("target_name")]
            public string? TargetName { get; set; }

            [JsonProperty("task_status_list")]
            public List<TaskStatusList>? TaskStatusList { get; set; }
        }

        public enum TaskStatus
        {
            StatusNone = 0,
            Waiting = 1,
            Running = 2,
            Suspended = 3,
            Completed = 4,
            Failed = 5,
            Canceled = 6,
            OverTime = 7,
            NotFound = 404
        }

        public class TaskStatusList
        {
            [JsonProperty("status")]
            public TaskStatus Status { get; set; }

            [JsonProperty("task_id")]
            public string? TaskId { get; set; }

            [JsonProperty("type")]
            public long Type { get; set; }
        }
    }
}