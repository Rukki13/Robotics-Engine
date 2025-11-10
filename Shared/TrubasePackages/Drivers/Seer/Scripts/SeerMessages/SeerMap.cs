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
        public string? ClassName { get; set; }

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
        public string? PropertyKey { get; set; }

        [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
        public string Type { get; set; }

        [JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
        public string? Value { get; set; }

        [JsonProperty("int32Value", NullValueHandling = NullValueHandling.Ignore)]
        public long? Int32Value { get; set; }

        [JsonProperty("doubleValue", NullValueHandling = NullValueHandling.Ignore)]
        public double? DoubleValue { get; set; }

        [JsonProperty("Key", NullValueHandling = NullValueHandling.Ignore)]
        public string? Key { get; set; }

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

        [JsonProperty("property", NullValueHandling = NullValueHandling.Ignore)]
        public List<MapProperty>? Property { get; set; }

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
        public string? ClassName { get; set; }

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
        public bool? IgnoreDir { get; set; }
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
}
