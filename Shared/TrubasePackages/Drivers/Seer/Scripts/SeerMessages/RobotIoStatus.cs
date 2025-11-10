using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class RobotIoStatus : ApiResponse
        {
            [JsonProperty("DI")]
            public List<IoStatus>? Di { get; set; }

            [JsonProperty("DO")]
            public List<IoStatus>? Do { get; set; }
        }
        public class IoStatus
        {
            [JsonProperty("id")]
            public long Id { get; set; }

            [JsonProperty("source")]
            public Source Source { get; set; }

            [JsonProperty("status")]
            public bool Status { get; set; }

            [JsonProperty("valid", NullValueHandling = NullValueHandling.Ignore)]
            public bool? Valid { get; set; }
        }

        public enum Source { Modbus, Normal, Virtual };

        internal class SourceConverter : JsonConverter
        {
            public override bool CanConvert(Type t) => t == typeof(Source) || t == typeof(Source?);

            public override object? ReadJson(JsonReader reader, Type t, object? existingValue, JsonSerializer serializer)
            {
                if (reader.TokenType == JsonToken.Null) return null;
                string? value = serializer.Deserialize<string>(reader);
                return value switch
                {
                    "modbus" => Source.Modbus,
                    "normal" => Source.Normal,
                    "virtual" => (object)Source.Virtual,
                    _ => throw new Exception("Cannot unmarshal type Source"),
                };
            }

            public override void WriteJson(JsonWriter writer, object? untypedValue, JsonSerializer serializer)
            {
                if (untypedValue == null)
                {
                    serializer.Serialize(writer, null);
                    return;
                }
                Source value = (Source)untypedValue;
                switch (value)
                {
                    case Source.Modbus:
                        serializer.Serialize(writer, "modbus");
                        return;
                    case Source.Normal:
                        serializer.Serialize(writer, "normal");
                        return;
                    case Source.Virtual:
                        serializer.Serialize(writer, "virtual");
                        return;
                }
                throw new Exception("Cannot marshal type Source");
            }

            public static readonly SourceConverter Singleton = new SourceConverter();
        }
    }
}