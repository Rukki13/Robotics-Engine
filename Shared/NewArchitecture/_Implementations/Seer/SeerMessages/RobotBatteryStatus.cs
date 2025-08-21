using Newtonsoft.Json;

namespace SeerApi
{

    namespace SeerMessages
    {
        public class RobotBatteryStatus : ApiResponse
        {
            [JsonProperty("auto_charge")]
            public bool AutoCharge { get; set; }

            [JsonProperty("battery_cycle")]
            public long BatteryCycle { get; set; }

            [JsonProperty("battery_level")]
            public double BatteryLevel { get; set; }

            [JsonProperty("battery_temp")]
            public long BatteryTemp { get; set; }

            [JsonProperty("battery_user_data")]
            public string? BatteryUserData { get; set; }

            [JsonProperty("charging")]
            public bool Charging { get; set; }

            [JsonProperty("current")]
            public long Current { get; set; }

            [JsonProperty("manual_charge")]
            public bool ManualCharge { get; set; }

            [JsonProperty("max_charge_current")]
            public long MaxChargeCurrent { get; set; }

            [JsonProperty("max_charge_voltage")]
            public long MaxChargeVoltage { get; set; }

            [JsonProperty("voltage")]
            public double Voltage { get; set; }
        }
    }
}