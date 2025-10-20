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

            // This is so that Newtonsoft.Json does not serialize the members of this class, only deserialize. The function
            // names have to be exactly this, so that Newtonsoft.Json can find them.
            //
            // The reason for this is so that the AGV's answer can be easily sent back to the AGV, without these three members.
            // (This might only be relevant for SeerMap, though)
            public bool ShouldSerializeRetCode()
            {
                return false;
            }

            public bool ShouldSerializeCreateOn()
            {
                return false;
            }

            public bool ShouldSerializeErrMsg()
            {
                return false;
            }
        }
    }
}
