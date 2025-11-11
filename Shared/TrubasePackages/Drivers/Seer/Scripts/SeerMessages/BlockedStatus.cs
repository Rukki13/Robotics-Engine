using System;
using Newtonsoft.Json;

namespace SeerApi
{
    namespace SeerMessages
    {
        public enum ReasonBlock
        {
            Ultrasonic = 0, 
            Laser = 1, 
            Fallingdown = 2, 
            Collision = 3, 
            Infrared = 4, 
            Lock = 5, 
            DynamicObstacle = 6, 
            VirtualLaser = 7, 
            Camera3D = 8, 
            RangeSensor = 9, 
            DiUltrasonic = 10
        }

        public class BlockedStatus : ApiResponse
        {
            [JsonProperty("blocked")]
            public bool Blocked { get; set; }

            [JsonProperty("block_reason")]
            public ReasonBlock BlockReason { get; set; }

            [JsonProperty("block_x")]
            public double BlockX { get; set; }

            [JsonProperty("block_y")]
            public double BlockY { get; set; }

            [JsonProperty("block_id")]
            public double BlockId { get; set; }

            [JsonProperty("slowed")]
            public bool Slowed { get; set; }

            [JsonProperty("slow_reason")]
            public double SlowReason { get; set; }

            [JsonProperty("slow_x")]
            public double SlowX { get; set; }

            [JsonProperty("slow_y")]
            public double SlowY { get; set; }

            [JsonProperty("slow_id")]
            public double SlowId { get; set; }
        }
    }
}