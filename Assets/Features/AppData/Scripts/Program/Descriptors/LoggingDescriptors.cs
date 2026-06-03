using TruOS.Features;
using TruOS.Features.Program;
using TruOS.Features.Utilities.Logging;
using TruOS.Shared;
using UnityEngine;

namespace TruOS.Features.AppData
{
    public class LoggingDescriptors : RobotBehaviour
    {
        [SerializeField] private MyLogger<ProgramController> _logger = new();

        [ExportFunction("Log Message")]
        public void LogMessage([ExportParameter("Message")] string message)
        {
            _logger.Log(message);
        }

        [ExportFunction("Log Warning")]
        public void LogWarning([ExportParameter("Message")] string message)
        {
            _logger.LogWarning(message);
        }

        [ExportFunction("Log Error")]
        public void LogError([ExportParameter("Message")] string message)
        {
            _logger.LogError(message);
        }
    }
}