using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace SeerApi.SeerMessages
{
    public class SeerMap : ApiResponse
    {
        [JsonProperty("mapDirectory", NullValueHandling = NullValueHandling.Ignore)]
        public string? MapDirectory { get; set; }

        [JsonProperty("header", NullValueHandling = NullValueHandling.Ignore)]
        public Header? Header { get; set; }

        [JsonProperty("normalPosList", NullValueHandling = NullValueHandling.Ignore)]
        public List<Pos>? NormalPosList { get; set; }

        [JsonProperty("rssiPosList", NullValueHandling = NullValueHandling.Ignore)]
        public List<RssiPos>? RssiPosList { get; set; }

        [JsonProperty("normalLineList", NullValueHandling = NullValueHandling.Ignore)]
        public List<Line>? NormalLineList { get; set; }

        [JsonProperty("advancedPointList", NullValueHandling = NullValueHandling.Ignore)]
        public List<AdvancedPoint>? AdvancedPointList { get; set; }

        [JsonProperty("advancedLineList", NullValueHandling = NullValueHandling.Ignore)]
        public List<AdvancedLine>? AdvancedLineList { get; set; }

        [JsonProperty("advancedCurveList", NullValueHandling = NullValueHandling.Ignore)]
        public List<AdvancedCurve>? AdvancedCurveList { get; set; }

        [JsonProperty("advancedAreaList", NullValueHandling = NullValueHandling.Ignore)]
        public List<AdvancedArea>? AdvancedAreaList { get; set; }
    }

    public class AdvancedCurve
    {
        [JsonProperty("className", NullValueHandling = NullValueHandling.Ignore)]
        public ClassName ClassName { get; set; }

        [JsonProperty("instanceName", NullValueHandling = NullValueHandling.Ignore)]
        public string? InstanceName { get; set; }

        [JsonProperty("startPos", NullValueHandling = NullValueHandling.Ignore)]
        public PosWithInstanceName? StartPos { get; set; }

        [JsonProperty("endPos", NullValueHandling = NullValueHandling.Ignore)]
        public PosWithInstanceName? EndPos { get; set; }

        [JsonProperty("controlPos1", NullValueHandling = NullValueHandling.Ignore)]
        public Pos? ControlPos1 { get; set; }

        [JsonProperty("controlPos2", NullValueHandling = NullValueHandling.Ignore)]
        public Pos? ControlPos2 { get; set; }

        [JsonProperty("property", NullValueHandling = NullValueHandling.Ignore)]
        public List<MapProperty>? Property { get; set; }
    }

    public class MapProperty
    {
        [JsonProperty("key", NullValueHandling = NullValueHandling.Ignore)]
        public Key? PropertyKey { get; set; }

        [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
        public TypeEnum Type { get; set; }

        [JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
        public string? Value { get; set; }

        [JsonProperty("int32Value", NullValueHandling = NullValueHandling.Ignore)]
        public long? Int32Value { get; set; }

        [JsonProperty("doubleValue", NullValueHandling = NullValueHandling.Ignore)]
        public double? DoubleValue { get; set; }

        [JsonProperty("Key", NullValueHandling = NullValueHandling.Ignore)]
        public Key? Key { get; set; }

        [JsonProperty("boolValue", NullValueHandling = NullValueHandling.Ignore)]
        public bool? BoolValue { get; set; }

        [JsonProperty("stringValue", NullValueHandling = NullValueHandling.Ignore)]
        public string? StringValue { get; set; }
    }

    public class AdvancedArea
    {
        [JsonProperty("className", NullValueHandling = NullValueHandling.Ignore)]
        public string? ClassName { get; set; }

        [JsonProperty("instanceName", NullValueHandling = NullValueHandling.Ignore)]
        public string? InstanceName { get; set; }

        [JsonProperty("posGroup", NullValueHandling = NullValueHandling.Ignore)]
        public List<Pos>? PosGroup { get; set; }

        [JsonProperty("dir", NullValueHandling = NullValueHandling.Ignore)]
        public double Dir { get; set; }

        [JsonProperty("attribute", NullValueHandling = NullValueHandling.Ignore)]
        public Attribute? Attribute { get; set; }
    }

    public class Attribute
    {
        [JsonProperty("colorPen", NullValueHandling = NullValueHandling.Ignore)]
        public long ColorPen { get; set; }

        [JsonProperty("colorBrush", NullValueHandling = NullValueHandling.Ignore)]
        public long ColorBrush { get; set; }
    }

    public class PosWithInstanceName
    {
        [JsonProperty("instanceName", NullValueHandling = NullValueHandling.Ignore)]
        public string? InstanceName { get; set; }

        [JsonProperty("pos", NullValueHandling = NullValueHandling.Ignore)]
        public Pos? Pos { get; set; }
    }

    public class Pos
    {
        [JsonProperty("x", NullValueHandling = NullValueHandling.Ignore)]
        public double X { get; set; }

        [JsonProperty("y", NullValueHandling = NullValueHandling.Ignore)]
        public double Y { get; set; }
    }

    public class RssiPos
    {
        [JsonProperty("x", NullValueHandling = NullValueHandling.Ignore)]
        public double X { get; set; }

        [JsonProperty("y", NullValueHandling = NullValueHandling.Ignore)]
        public double Y { get; set; }
    }

    public class AdvancedLine
    {
        [JsonProperty("className", NullValueHandling = NullValueHandling.Ignore)]
        public ClassName ClassName { get; set; }

        [JsonProperty("instanceName", NullValueHandling = NullValueHandling.Ignore)]
        public string? InstanceName { get; set; }

        [JsonProperty("line", NullValueHandling = NullValueHandling.Ignore)]
        public Line? Line { get; set; }

        [JsonProperty("property", NullValueHandling = NullValueHandling.Ignore)]
        public List<MapProperty>? Property { get; set; }
    }

    public class Line
    {
        [JsonProperty("startPos", NullValueHandling = NullValueHandling.Ignore)]
        public Pos? StartPos { get; set; }

        [JsonProperty("endPos", NullValueHandling = NullValueHandling.Ignore)]
        public Pos? EndPos { get; set; }
    }

    public class AdvancedPoint
    {
        [JsonProperty("className", NullValueHandling = NullValueHandling.Ignore)]
        public string? ClassName { get; set; }

        [JsonProperty("instanceName", NullValueHandling = NullValueHandling.Ignore)]
        public string? InstanceName { get; set; }

        [JsonProperty("pos", NullValueHandling = NullValueHandling.Ignore)]
        public Pos? Pos { get; set; }

        [JsonProperty("dir", NullValueHandling = NullValueHandling.Ignore)]
        public double? Dir { get; set; }

        [JsonProperty("property", NullValueHandling = NullValueHandling.Ignore)]
        public List<MapProperty>? Property { get; set; }

        [JsonProperty("ignoreDir", NullValueHandling = NullValueHandling.Ignore)]
        public bool IgnoreDir { get; set; }
    }

    public class Header
    {
        [JsonProperty("mapType", NullValueHandling = NullValueHandling.Ignore)]
        public string? MapType { get; set; }

        [JsonProperty("mapName", NullValueHandling = NullValueHandling.Ignore)]
        public string? MapName { get; set; }

        [JsonProperty("minPos", NullValueHandling = NullValueHandling.Ignore)]
        public Pos? MinPos { get; set; }

        [JsonProperty("maxPos", NullValueHandling = NullValueHandling.Ignore)]
        public Pos? MaxPos { get; set; }

        [JsonProperty("resolution", NullValueHandling = NullValueHandling.Ignore)]
        public double Resolution { get; set; }

        [JsonProperty("version", NullValueHandling = NullValueHandling.Ignore)]
        public string? Version { get; set; }
    }

    public enum Key { Direction, DirectionPosX, DirectionPosY, Movestyle, Maxspeed, ObsDecDist, ObsDecSpeed, ObsExpansion, ObsStopDist, Spin };

    public enum TypeEnum { Double, Int32, Bool, String, Int };

    public enum ClassName { FeatureLine, ArcPath, BezierPath, StraightPath, ForbiddenLine, DegenerateBezier };

    internal class ClassNameConverter : JsonConverter
    {
        public override bool CanConvert(Type t) => t == typeof(ClassName) || t == typeof(ClassName?);

        public override object? ReadJson(JsonReader reader, Type t, object? existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;
            string? value = serializer.Deserialize<string>(reader);
            return value switch
            {
                "ArcPath" => ClassName.ArcPath,
                "BezierPath" => ClassName.BezierPath,
                "StraightPath" => ClassName.StraightPath,
                "ForbiddenLine" => ClassName.ForbiddenLine,
                "FeatureLine" => (object)ClassName.FeatureLine,
                _ => throw new Exception("Cannot unmarshal type ClassName"),
            };
        }

        public override void WriteJson(JsonWriter writer, object? untypedValue, JsonSerializer serializer)
        {
            if (untypedValue == null)
            {
                serializer.Serialize(writer, null);
                return;
            }
            ClassName value = (ClassName)untypedValue;
            switch (value)
            {
                case ClassName.ArcPath:
                    serializer.Serialize(writer, "ArcPath");
                    return;
                case ClassName.BezierPath:
                    serializer.Serialize(writer, "BezierPath");
                    return;
                case ClassName.StraightPath:
                    serializer.Serialize(writer, "StraightPath");
                    return;
                case ClassName.ForbiddenLine:
                    serializer.Serialize(writer, "ForbiddenLine");
                    return;
                case ClassName.FeatureLine:
                    serializer.Serialize(writer, "FeatureLine");
                    return;
            }
            throw new Exception("Cannot marshal type ClassName");
        }

        public static readonly ClassNameConverter Singleton = new ClassNameConverter();
    }

    internal class KeyConverter : JsonConverter
    {
        public override bool CanConvert(Type t) => t == typeof(Key) || t == typeof(Key?);

        public override object? ReadJson(JsonReader reader, Type t, object? existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;
            string? value = serializer.Deserialize<string>(reader);
            return value switch
            {
                "direction" => Key.Direction,
                "maxspeed" => Key.Maxspeed,
                "movestyle" => Key.Movestyle,
                "obsDecDist" => Key.ObsDecDist,
                "obsDecSpeed" => Key.ObsDecSpeed,
                "obsExpansion" => Key.ObsExpansion,
                "obsStopDist" => (object)Key.ObsStopDist,
                "directionPosX" => Key.DirectionPosX,
                "directionPosY" => Key.DirectionPosY,
                _ => throw new Exception("Cannot unmarshal type Key"),
            };
        }

        public override void WriteJson(JsonWriter writer, object? untypedValue, JsonSerializer serializer)
        {
            if (untypedValue == null)
            {
                serializer.Serialize(writer, null);
                return;
            }
            Key value = (Key)untypedValue;
            switch (value)
            {
                case Key.Direction:
                    serializer.Serialize(writer, "direction");
                    return;
                case Key.Maxspeed:
                    serializer.Serialize(writer, "maxspeed");
                    return;
                case Key.Movestyle:
                    serializer.Serialize(writer, "movestyle");
                    return;
                case Key.ObsDecDist:
                    serializer.Serialize(writer, "obsDecDist");
                    return;
                case Key.ObsDecSpeed:
                    serializer.Serialize(writer, "obsDecSpeed");
                    return;
                case Key.ObsExpansion:
                    serializer.Serialize(writer, "obsExpansion");
                    return;
                case Key.ObsStopDist:
                    serializer.Serialize(writer, "obsStopDist");
                    return;
                case Key.DirectionPosX:
                    serializer.Serialize(writer, "directionPosX");
                    return;
                case Key.DirectionPosY:
                    serializer.Serialize(writer, "directionPosY");
                    return;
            }
            throw new Exception("Cannot marshal type Key");
        }

        public static readonly KeyConverter Singleton = new KeyConverter();
    }

    internal class TypeEnumConverter : JsonConverter
    {
        public override bool CanConvert(Type t) => t == typeof(TypeEnum) || t == typeof(TypeEnum?);

        public override object? ReadJson(JsonReader reader, Type t, object? existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;
            string? value = serializer.Deserialize<string>(reader);
            return value switch
            {
                "double" => TypeEnum.Double,
                "int" => TypeEnum.Int32,
                "int32" => TypeEnum.Int32,
                "bool" => TypeEnum.Bool,
                "string" => (object)TypeEnum.String,
                _ => throw new Exception("Cannot unmarshal type TypeEnum"),
            };
        }

        public override void WriteJson(JsonWriter writer, object? untypedValue, JsonSerializer serializer)
        {
            if (untypedValue == null)
            {
                serializer.Serialize(writer, null);
                return;
            }
            TypeEnum value = (TypeEnum)untypedValue;
            switch (value)
            {
                case TypeEnum.Double:
                    serializer.Serialize(writer, "double");
                    return;
                case TypeEnum.Int32:
                    serializer.Serialize(writer, "int");
                    return;
                case TypeEnum.Bool:
                    serializer.Serialize(writer, "bool");
                    break;
                case TypeEnum.String:
                    serializer.Serialize(writer, "string");
                    break;
            }
            throw new Exception("Cannot marshal type TypeEnum");
        }

        public static readonly TypeEnumConverter Singleton = new TypeEnumConverter();
    }
}
