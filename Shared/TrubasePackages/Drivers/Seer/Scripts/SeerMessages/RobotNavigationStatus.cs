using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public enum NavigationTaskStatus
        {
            None = 0,
            Waiting = 1,
            Running = 2,
            Suspended = 3,
            Completed = 4,
            Failed = 5,
            Canceled = 6
        }

        public enum NavigationTaskType
        {
            NoNavigation = 0,
            FreeNavigationToACoordinate = 1,
            FreeNavigationToAStation = 2,
            PathNavigationToAStation = 3,
            TranslationalOrRotation = 7,
            Other = 100
        }

        public class RobotNavigationStatus : ApiResponse
        {
            [JsonProperty("task_status")]
            public NavigationTaskStatus TaskStatus { get; set; }

            [JsonProperty("task_type")]
            public NavigationTaskType TaskType { get; set; }

            [JsonProperty("target_id")]
            public string? TargetId { get; set; }

            [JsonProperty("finished_path")]
            public List<string>? FinishedPath { get; set; }

            [JsonProperty("unfinished_path")]
            public List<string>? UnfinishedPath { get; set; }

            [JsonProperty("target_point")]
            public List<double>? TargetPoint { get; set; }

            [JsonProperty("containers")]
            public List<Container>? Containers { get; set; }

            [JsonProperty("move_status_info")]
            public string? MoveStatusInfo { get; set; }

            public override string ToString()
            {
                StringBuilder sb = new StringBuilder();

                sb.AppendLine($"TaskStatus: {TaskStatus}");
                sb.AppendLine($"TaskType: {TaskType}");
                sb.AppendLine($"TargetId: {TargetId}");
                sb.AppendLine($"FinishedPath: {string.Join(", ", FinishedPath)}");
                sb.AppendLine($"UnfinishedPath: {string.Join(", ", UnfinishedPath)}");
                sb.AppendLine($"TargetPoint: {string.Join(", ", TargetPoint)}");
                sb.AppendLine($"Containers Count: {Containers.Count}");
                sb.AppendLine($"MoveStatusInfo: {MoveStatusInfo}");

                return sb.ToString();
            }
        }

        public class Container
        {
            [JsonProperty("container_name")]
            public string? ContainerName { get; set; }

            [JsonProperty("desc")]
            public string? Desc { get; set; }

            [JsonProperty("goods_id")]
            public string? GoodsId { get; set; }

            [JsonProperty("has_goods")]
            public bool HasGoods { get; set; }
        }
    }
}