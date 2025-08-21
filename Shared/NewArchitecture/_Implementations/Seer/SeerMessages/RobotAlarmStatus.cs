using System.Collections.Generic;
using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class RobotAlarmStatus : ApiResponse
        {
            [JsonProperty("fatals")]
            public List<Alarm>? Fatals { get; set; }

            [JsonProperty("errors")]
            public List<Alarm>? Errors { get; set; }

            [JsonProperty("warnings")]
            public List<Alarm>? Warnings { get; set; }

            [JsonProperty("notices")]
            public List<Alarm>? Notices { get; set; }
        }

        public class Alarm
        {
            [JsonProperty("desc")]
            public string? Desc { get; set; }

            [JsonProperty("times")]
            public long Times { get; set; }

            [JsonProperty("50000", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50000 { get; set; }

            [JsonProperty("50001", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50001 { get; set; }

            [JsonProperty("50002", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50002 { get; set; }

            [JsonProperty("50100", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50100 { get; set; }

            [JsonProperty("50101", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50101 { get; set; }

            [JsonProperty("50102", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50102 { get; set; }

            [JsonProperty("50103", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50103 { get; set; }

            [JsonProperty("50104", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50104 { get; set; }

            [JsonProperty("50105", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50105 { get; set; }

            [JsonProperty("50106", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50106 { get; set; }

            [JsonProperty("50200", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50200 { get; set; }

            [JsonProperty("50201", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50201 { get; set; }

            [JsonProperty("50202", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50202 { get; set; }

            [JsonProperty("50203", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50203 { get; set; }

            [JsonProperty("50204", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50204 { get; set; }

            [JsonProperty("50300", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50300 { get; set; }

            [JsonProperty("50301", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50301 { get; set; }

            [JsonProperty("50304", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50304 { get; set; }

            [JsonProperty("50305", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50305 { get; set; }

            [JsonProperty("50400", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50400 { get; set; }

            [JsonProperty("50401", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50401 { get; set; }

            [JsonProperty("50402", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50402 { get; set; }

            [JsonProperty("50405", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount50405 { get; set; }

            [JsonProperty("52000", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52000 { get; set; }

            [JsonProperty("52001", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52001 { get; set; }

            [JsonProperty("52002", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52002 { get; set; }

            [JsonProperty("52003", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52003 { get; set; }

            [JsonProperty("52010", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52010 { get; set; }

            [JsonProperty("52015", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52015 { get; set; }

            [JsonProperty("52019", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52019 { get; set; }

            [JsonProperty("52020", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52020 { get; set; }

            [JsonProperty("52030", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52030 { get; set; }

            [JsonProperty("52031", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52031 { get; set; }

            [JsonProperty("52034", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52034 { get; set; }

            [JsonProperty("52039", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52039 { get; set; }

            [JsonProperty("52050", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52050 { get; set; }

            [JsonProperty("52051", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52051 { get; set; }

            [JsonProperty("52096", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52096 { get; set; }

            [JsonProperty("52097", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52097 { get; set; }

            [JsonProperty("52098", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52098 { get; set; }

            [JsonProperty("52099", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52099 { get; set; }

            [JsonProperty("52100", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52100 { get; set; }

            [JsonProperty("52101", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52101 { get; set; }

            [JsonProperty("52102", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52102 { get; set; }

            [JsonProperty("52103", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52103 { get; set; }

            [JsonProperty("52104", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52104 { get; set; }

            [JsonProperty("52105", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52105 { get; set; }

            [JsonProperty("52106", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52106 { get; set; }

            [JsonProperty("52107", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52107 { get; set; }

            [JsonProperty("52108", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52108 { get; set; }

            [JsonProperty("52109", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52109 { get; set; }

            [JsonProperty("52110", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52110 { get; set; }

            [JsonProperty("52111", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52111 { get; set; }

            [JsonProperty("52112", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52112 { get; set; }

            [JsonProperty("52113", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52113 { get; set; }

            [JsonProperty("52114", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52114 { get; set; }

            [JsonProperty("52115", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52115 { get; set; }

            [JsonProperty("52116", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52116 { get; set; }

            [JsonProperty("52117", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52117 { get; set; }

            [JsonProperty("52118", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52118 { get; set; }

            [JsonProperty("52119", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52119 { get; set; }

            [JsonProperty("52120", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52120 { get; set; }

            [JsonProperty("52122", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52122 { get; set; }

            [JsonProperty("52123", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52123 { get; set; }

            [JsonProperty("52124", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52124 { get; set; }

            [JsonProperty("52125", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52125 { get; set; }

            [JsonProperty("52127", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52127 { get; set; }

            [JsonProperty("52128", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52128 { get; set; }

            [JsonProperty("52129", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52129 { get; set; }

            [JsonProperty("52130", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52130 { get; set; }

            [JsonProperty("52131", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52131 { get; set; }

            [JsonProperty("52132", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52132 { get; set; }

            [JsonProperty("52133", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52133 { get; set; }

            [JsonProperty("52134", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52134 { get; set; }

            [JsonProperty("52135", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52135 { get; set; }

            [JsonProperty("52136", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52136 { get; set; }

            [JsonProperty("52137", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52137 { get; set; }

            [JsonProperty("52138", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52138 { get; set; }

            [JsonProperty("52139", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52139 { get; set; }

            [JsonProperty("52145", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52145 { get; set; }

            [JsonProperty("52155", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52155 { get; set; }

            [JsonProperty("52156", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52156 { get; set; }

            [JsonProperty("52160", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52160 { get; set; }

            [JsonProperty("52161", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52161 { get; set; }

            [JsonProperty("52162", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52162 { get; set; }

            [JsonProperty("52163", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52163 { get; set; }

            [JsonProperty("52164", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52164 { get; set; }

            [JsonProperty("52165", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52165 { get; set; }

            [JsonProperty("52166", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52166 { get; set; }

            [JsonProperty("52167", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52167 { get; set; }

            [JsonProperty("52168", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52168 { get; set; }

            [JsonProperty("52169", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52169 { get; set; }

            [JsonProperty("52195", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52195 { get; set; }

            [JsonProperty("52200", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52200 { get; set; }

            [JsonProperty("52201", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52201 { get; set; }

            [JsonProperty("52202", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52202 { get; set; }

            [JsonProperty("52203", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52203 { get; set; }

            [JsonProperty("52204", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52204 { get; set; }

            [JsonProperty("52250", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52250 { get; set; }

            [JsonProperty("52251", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52251 { get; set; }

            [JsonProperty("52253", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52253 { get; set; }

            [JsonProperty("52300", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52300 { get; set; }

            [JsonProperty("52301", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52301 { get; set; }

            [JsonProperty("52302", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52302 { get; set; }

            [JsonProperty("52309", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52309 { get; set; }

            [JsonProperty("52400", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52400 { get; set; }

            [JsonProperty("52500", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52500 { get; set; }

            [JsonProperty("52501", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52501 { get; set; }

            [JsonProperty("52502", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52502 { get; set; }

            [JsonProperty("52503", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52503 { get; set; }

            [JsonProperty("52600", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52600 { get; set; }

            [JsonProperty("52700", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52700 { get; set; }

            [JsonProperty("52701", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52701 { get; set; }

            [JsonProperty("52702", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52702 { get; set; }

            [JsonProperty("52703", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52703 { get; set; }

            [JsonProperty("52704", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52704 { get; set; }

            [JsonProperty("52705", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52705 { get; set; }

            [JsonProperty("52706", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52706 { get; set; }

            [JsonProperty("52708", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52708 { get; set; }

            [JsonProperty("52710", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52710 { get; set; }

            [JsonProperty("52713", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52713 { get; set; }

            [JsonProperty("52714", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52714 { get; set; }

            [JsonProperty("52715", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52715 { get; set; }

            [JsonProperty("52716", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52716 { get; set; }

            [JsonProperty("52717", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52717 { get; set; }

            [JsonProperty("52718", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52718 { get; set; }

            [JsonProperty("52730", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52730 { get; set; }

            [JsonProperty("52731", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52731 { get; set; }

            [JsonProperty("52800", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52800 { get; set; }

            [JsonProperty("52801", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52801 { get; set; }

            [JsonProperty("52802", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52802 { get; set; }

            [JsonProperty("52900", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52900 { get; set; }

            [JsonProperty("52950", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52950 { get; set; }

            [JsonProperty("52951", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52951 { get; set; }

            [JsonProperty("52952", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52952 { get; set; }

            [JsonProperty("52953", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52953 { get; set; }

            [JsonProperty("52954", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52954 { get; set; }

            [JsonProperty("52955", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52955 { get; set; }

            [JsonProperty("52956", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52956 { get; set; }

            [JsonProperty("52957", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52957 { get; set; }

            [JsonProperty("52958", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52958 { get; set; }

            [JsonProperty("52959", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52959 { get; set; }

            [JsonProperty("52960", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52960 { get; set; }

            [JsonProperty("52961", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52961 { get; set; }

            [JsonProperty("52962", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52962 { get; set; }

            [JsonProperty("52963", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52963 { get; set; }

            [JsonProperty("52997", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52997 { get; set; }

            [JsonProperty("52998", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52998 { get; set; }

            [JsonProperty("52999", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount52999 { get; set; }

            [JsonProperty("53000", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount53000 { get; set; }

            [JsonProperty("53100", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount53100 { get; set; }

            [JsonProperty("53101", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount53101 { get; set; }

            [JsonProperty("53102", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount53102 { get; set; }

            [JsonProperty("53103", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount53103 { get; set; }

            [JsonProperty("53104", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount53104 { get; set; }

            [JsonProperty("53105", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount53105 { get; set; }

            [JsonProperty("53163", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount53163 { get; set; }

            [JsonProperty("54000", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54000 { get; set; }

            [JsonProperty("54001", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54001 { get; set; }

            [JsonProperty("54002", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54002 { get; set; }

            [JsonProperty("54003", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54003 { get; set; }

            [JsonProperty("54004", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54004 { get; set; }

            [JsonProperty("54006", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54006 { get; set; }

            [JsonProperty("54007", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54007 { get; set; }

            [JsonProperty("54008", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54008 { get; set; }

            [JsonProperty("54010", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54010 { get; set; }

            [JsonProperty("54011", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54011 { get; set; }

            [JsonProperty("54012", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54012 { get; set; }

            [JsonProperty("54013", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54013 { get; set; }

            [JsonProperty("54014", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54014 { get; set; }

            [JsonProperty("54016", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54016 { get; set; }

            [JsonProperty("54017", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54017 { get; set; }

            [JsonProperty("54018", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54018 { get; set; }

            [JsonProperty("54019", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54019 { get; set; }

            [JsonProperty("54020", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54020 { get; set; }

            [JsonProperty("54021", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54021 { get; set; }

            [JsonProperty("54022", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54022 { get; set; }

            [JsonProperty("54023", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54023 { get; set; }

            [JsonProperty("54025", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54025 { get; set; }

            [JsonProperty("54026", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54026 { get; set; }

            [JsonProperty("54027", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54027 { get; set; }

            [JsonProperty("54028", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54028 { get; set; }

            [JsonProperty("54031", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54031 { get; set; }

            [JsonProperty("54051", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54051 { get; set; }

            [JsonProperty("54052", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54052 { get; set; }

            [JsonProperty("54053", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54053 { get; set; }

            [JsonProperty("54065", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54065 { get; set; }

            [JsonProperty("54066", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54066 { get; set; }

            [JsonProperty("54067", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54067 { get; set; }

            [JsonProperty("54070", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54070 { get; set; }

            [JsonProperty("54071", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54071 { get; set; }

            [JsonProperty("54080", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54080 { get; set; }

            [JsonProperty("54100", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54100 { get; set; }

            [JsonProperty("54211", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54211 { get; set; }

            [JsonProperty("54231", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54231 { get; set; }

            [JsonProperty("54232", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54232 { get; set; }

            [JsonProperty("54300", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54300 { get; set; }

            [JsonProperty("54302", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54302 { get; set; }

            [JsonProperty("54304", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54304 { get; set; }

            [JsonProperty("54305", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54305 { get; set; }

            [JsonProperty("54901", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54901 { get; set; }

            [JsonProperty("54902", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54902 { get; set; }

            [JsonProperty("54903", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54903 { get; set; }

            [JsonProperty("54904", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54904 { get; set; }

            [JsonProperty("54905", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54905 { get; set; }

            [JsonProperty("54906", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54906 { get; set; }

            [JsonProperty("54907", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount54907 { get; set; }

            [JsonProperty("55000", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55000 { get; set; }

            [JsonProperty("55001", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55001 { get; set; }

            [JsonProperty("55502", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55502 { get; set; }

            [JsonProperty("55503", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55503 { get; set; }

            [JsonProperty("55504", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55504 { get; set; }

            [JsonProperty("55506", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55506 { get; set; }

            [JsonProperty("55507", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55507 { get; set; }

            [JsonProperty("55508", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55508 { get; set; }

            [JsonProperty("55509", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55509 { get; set; }

            [JsonProperty("55510", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55510 { get; set; }

            [JsonProperty("55511", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55511 { get; set; }

            [JsonProperty("55600", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55600 { get; set; }

            [JsonProperty("55601", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55601 { get; set; }

            [JsonProperty("55710", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount55710 { get; set; }

            [JsonProperty("56000", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount56000 { get; set; }

            [JsonProperty("57009", NullValueHandling = NullValueHandling.Ignore)]
            public long? AlarmCount57009 { get; set; }
        }
    }
}