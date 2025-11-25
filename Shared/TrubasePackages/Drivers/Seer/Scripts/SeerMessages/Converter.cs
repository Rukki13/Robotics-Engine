using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace SeerApi.SeerMessages
{
    internal static class Converter
    {
        public static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
            DateParseHandling = DateParseHandling.None,
            Converters =
            {
                //ClassNameConverter.Singleton,
                //KeyConverter.Singleton,
                //TypeEnumConverter.Singleton,
                SourceConverter.Singleton,
                MethodConverter.Singleton,
                OperationConverter.Singleton,
                new IsoDateTimeConverter { DateTimeStyles = DateTimeStyles.AssumeUniversal }
            },
        };
    }
}
