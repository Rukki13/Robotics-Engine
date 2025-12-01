using System;
using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class PathNavigationParameters
        {
            private const string OperationInPlaceString = "SELF_POSITION";

            public PathNavigationParameters(string sourceId,
                                            string id,
                                            double? angle = null,
                                            Method? method = null,
                                            double? maxSpeed = null,
                                            double? maxWspeed = null,
                                            double? maxAcc = null,
                                            double? maxWacc = null,
                                            long? duration = null,
                                            long? orientation = null,
                                            bool? spin = null,
                                            long? delay = null,
                                            long? startRotDir = null,
                                            long? endRotDir = null,
                                            double? reachList = null,
                                            double? reachAngle = null,
                                            string? skillName = null)
            {
                SourceId = sourceId;
                Id = id;
                TaskId = SeerAgvApi.GetTaskId();
                Angle = angle;
                Method = method;
                MaxSpeed = maxSpeed;
                MaxWspeed = maxWspeed;
                MaxAcc = maxAcc;
                MaxWacc = maxWacc;
                Duration = duration;
                Orientation = orientation;
                Spin = spin;
                Delay = delay;
                StartRotDir = startRotDir;
                EndRotDir = endRotDir;
                ReachList = reachList;
                ReachAngle = reachAngle;
                SkillName = skillName;
            }

            public PathNavigationParameters(double? angle = null,
                                            Method? method = null,
                                            double? maxSpeed = null,
                                            double? maxWspeed = null,
                                            double? maxAcc = null,
                                            double? maxWacc = null,
                                            long? duration = null,
                                            long? orientation = null,
                                            bool? spin = null,
                                            long? delay = null,
                                            long? startRotDir = null,
                                            long? endRotDir = null,
                                            double? reachList = null,
                                            double? reachAngle = null,
                                            string? skillName = null) : this(OperationInPlaceString,
                                                                             OperationInPlaceString,
                                                                             angle,
                                                                             method,
                                                                             maxSpeed,
                                                                             maxWspeed,
                                                                             maxAcc,
                                                                             maxWacc,
                                                                             duration,
                                                                             orientation,
                                                                             spin,
                                                                             delay,
                                                                             startRotDir,
                                                                             endRotDir,
                                                                             reachList,
                                                                             reachAngle,
                                                                             skillName)
                                            { }

            [JsonProperty("source_id", NullValueHandling = NullValueHandling.Ignore)]
            public string? SourceId { get; set; }

            [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
            public string? Id { get; set; }

            [JsonProperty("task_id", NullValueHandling = NullValueHandling.Ignore)]
            public string? TaskId { get; set; }

            [JsonProperty("angle", NullValueHandling = NullValueHandling.Ignore)]
            public double? Angle { get; set; }

            [JsonProperty("method", NullValueHandling = NullValueHandling.Ignore)]
            public Method? Method { get; set; }

            [JsonProperty("max_speed", NullValueHandling = NullValueHandling.Ignore)]
            public double? MaxSpeed { get; set; }

            [JsonProperty("max_wspeed", NullValueHandling = NullValueHandling.Ignore)]
            public double? MaxWspeed { get; set; }

            [JsonProperty("max_acc", NullValueHandling = NullValueHandling.Ignore)]
            public double? MaxAcc { get; set; }

            [JsonProperty("max_wacc", NullValueHandling = NullValueHandling.Ignore)]
            public double? MaxWacc { get; set; }

            [JsonProperty("duration", NullValueHandling = NullValueHandling.Ignore)]
            public long? Duration { get; set; }

            [JsonProperty("orientation", NullValueHandling = NullValueHandling.Ignore)]
            public long? Orientation { get; set; }

            [JsonProperty("spin", NullValueHandling = NullValueHandling.Ignore)]
            public bool? Spin { get; set; }

            [JsonProperty("delay", NullValueHandling = NullValueHandling.Ignore)]
            public long? Delay { get; set; }

            [JsonProperty("start_rot_dir", NullValueHandling = NullValueHandling.Ignore)]
            public long? StartRotDir { get; set; }

            [JsonProperty("end_rot_dir", NullValueHandling = NullValueHandling.Ignore)]
            public long? EndRotDir { get; set; }

            [JsonProperty("reach_list", NullValueHandling = NullValueHandling.Ignore)]
            public double? ReachList { get; set; }

            [JsonProperty("reach_angle", NullValueHandling = NullValueHandling.Ignore)]
            public double? ReachAngle { get; set; }

            [JsonProperty("skill_name", NullValueHandling = NullValueHandling.Ignore)]
            public string? SkillName { get; set; }

            [JsonProperty("operation", NullValueHandling = NullValueHandling.Ignore)]
            public Operation? Operation { get; set; }

            [JsonProperty("start_height", NullValueHandling = NullValueHandling.Ignore)]
            public double? StartHeight { get; set; }

            [JsonProperty("end_height", NullValueHandling = NullValueHandling.Ignore)]
            public double? EndHeight { get; set; }

            [JsonProperty("recognize", NullValueHandling = NullValueHandling.Ignore)]
            public bool? Recognize { get; set; }

            [JsonProperty("recfile", NullValueHandling = NullValueHandling.Ignore)]
            public string? Recfile { get; set; }
        }

        public enum Operation { ForkForward, ForkHeight, ForkLoad, ForkUnload, Wait };
        public enum Method { Backward, AsDefinedInPath, Forward };
        public enum RotDir : long { Clockwise = -1, NearestDirection = 0, Counterclockwise = 1 };

        internal class MethodConverter : JsonConverter
        {
            public override bool CanConvert(Type t) => t == typeof(Method) || t == typeof(Method?);

            public override object? ReadJson(JsonReader reader, Type t, object? existingValue, JsonSerializer serializer)
            {
                if (reader.TokenType == JsonToken.Null) return null;
                string? value = serializer.Deserialize<string>(reader);
                return value switch
                {
                    "" => Method.AsDefinedInPath,
                    "backward" => Method.Backward,
                    "forward" => (object)Method.Forward,
                    _ => throw new Exception("Cannot unmarshal type Method"),
                };
            }

            public override void WriteJson(JsonWriter writer, object? untypedValue, JsonSerializer serializer)
            {
                if (untypedValue == null)
                {
                    serializer.Serialize(writer, null);
                    return;
                }
                Method value = (Method)untypedValue;
                switch (value)
                {
                    case Method.AsDefinedInPath:
                        serializer.Serialize(writer, "");
                        return;
                    case Method.Backward:
                        serializer.Serialize(writer, "backward");
                        return;
                    case Method.Forward:
                        serializer.Serialize(writer, "forward");
                        return;
                }
                throw new Exception("Cannot marshal type Method");
            }

            public static readonly MethodConverter Singleton = new MethodConverter();
        }

        internal class OperationConverter : JsonConverter
        {
            public override bool CanConvert(Type t) => t == typeof(Operation) || t == typeof(Operation?);

            public override object? ReadJson(JsonReader reader, Type t, object? existingValue, JsonSerializer serializer)
            {
                if (reader.TokenType == JsonToken.Null) return null;
                var value = serializer.Deserialize<string>(reader);
                return value switch
                {
                    "ForkForward" => Operation.ForkForward,
                    "ForkHeight" => Operation.ForkHeight,
                    "ForkLoad" => Operation.ForkLoad,
                    "ForkUnload" => Operation.ForkUnload,
                    "Wait" => (object)Operation.Wait,
                    _ => throw new Exception("Cannot unmarshal type Operation"),
                };
            }

            public override void WriteJson(JsonWriter writer, object? untypedValue, JsonSerializer serializer)
            {
                if (untypedValue == null)
                {
                    serializer.Serialize(writer, null);
                    return;
                }
                var value = (Operation)untypedValue;
                switch (value)
                {
                    case Operation.ForkForward:
                        serializer.Serialize(writer, "ForkForward");
                        return;
                    case Operation.ForkHeight:
                        serializer.Serialize(writer, "ForkHeight");
                        return;
                    case Operation.ForkLoad:
                        serializer.Serialize(writer, "ForkLoad");
                        return;
                    case Operation.ForkUnload:
                        serializer.Serialize(writer, "ForkUnload");
                        return;
                    case Operation.Wait:
                        serializer.Serialize(writer, "Wait");
                        return;
                }
                throw new Exception("Cannot marshal type Operation");
            }

            public static readonly OperationConverter Singleton = new OperationConverter();
        }
    }
}
