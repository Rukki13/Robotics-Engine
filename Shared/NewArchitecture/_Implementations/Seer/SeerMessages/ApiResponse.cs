using System;
using System.Text;
using Newtonsoft.Json;

namespace SeerApi
{
    namespace SeerMessages
    {
        /// <summary>
        /// These fields are part of (almost) all responses of the API. If RetCode is 0, the API command 
        /// was executed without error. Otherwise, there will be an error message in the corresponding field.
        /// 
        /// See https://seer-group.feishu.cn/wiki/MZF1wtpYDidjFJkBfykcHUr3n4d
        /// </summary>
        public class ApiResponse
        {
            [JsonProperty("ret_code")]
            public long RetCode { get; set; }

            [JsonProperty("create_on")]
            public DateTimeOffset CreateOn { get; set; }

            [JsonProperty("err_msg")]
            public string? ErrMsg { get; set; }

            public override string ToString()
            {
                StringBuilder sb = new StringBuilder();

                sb.AppendLine($"RetCode: {RetCode}");
                sb.AppendLine($"CreateOn: {CreateOn}");
                if (ErrMsg != null)
                {
                    sb.AppendLine($"ErrMsg: {ErrMsg}");
                }

                return sb.ToString();
            }
        }
    }
}
