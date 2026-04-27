using TruOS.Shared.Features.Utilities.Text;
using UnityEngine;

namespace TruOS.Shared.Utilities.Logging
{
    /// <summary>
    /// Provides methods for logging messages with automatic, colored class name prefixes
    /// and level-based filtering. Embed this serializable class in your MonoBehaviour.
    /// Auto-initializes on first use - no manual initialization required.
    /// </summary>
    [System.Serializable]
    public class MyLogger<T>
    {
        public static LoggerSettings LoggerSettings => LoggerSettings.I;

        // --- Inspector Settings ---
        [UnityEngine.Tooltip("Controls the verbosity of logs from this instance.")]
        public LogLevel level = LogLevel.INFO_ERRORS_WARNINGS;

        [UnityEngine.Tooltip("The color used for standard Log() messages. Warnings/Errors use global settings.")]
        [SerializeField] private Color logColor = Color.white;

        // --- Runtime Data (Not serialized) ---
        private System.Type callingType;
        private string formattedPrefix;
        private bool isInitialized = false;

        /// <summary>
        /// Ensures the logger is initialized. Called automatically on first use.
        /// </summary>
        private void EnsureInitialized()
        {
            if (isInitialized) return;
            callingType = typeof(T);
            UpdateFormattedPrefix();
            isInitialized = true;
        }

        /// <summary>
        /// Optional manual initialization. No longer required as the logger auto-initializes on first use.
        /// Kept for backwards compatibility.
        /// </summary>
        public void TryInit() => EnsureInitialized();

        /// <summary>
        /// Sets the color used for standard Log messages and updates the prefix.
        /// Can be called at runtime to change the color.
        /// </summary>
        /// <param name="newColor">The new color for logs.</param>
        public void SetLogColor(Color newColor)
        {
            logColor = newColor;
            EnsureInitialized();
            UpdateFormattedPrefix();
        }

        /// <summary>
        /// Logs a standard message if the current LogLevel allows it (VERBOSE).
        /// Uses the instance-specific log color.
        /// </summary>
        /// <param name="message">The message to log.</param>
        [HideInCallstack]
        public void Log(string message)
        {
            EnsureInitialized();
            if (level > LogLevel.INFO_ERRORS_WARNINGS) return;
            Debug.Log($"{formattedPrefix} {message}");
        }

        /// <summary>
        /// Logs a warning message if the current LogLevel allows it (VERBOSE or WARNINGS_ERRORS).
        /// Uses the WarningColor defined in LoggerSettings.
        /// </summary>
        /// <param name="message">The message to log.</param>
        [HideInCallstack]
        public void LogWarning(string message)
        {
            EnsureInitialized();
            if (level > LogLevel.WARNINGS_ERRORS) return;
            string warningPrefix = RichTextFormatter.BoldColor($"[{callingType.Name}]", LoggerSettings.WarningColor);
            Debug.Log($"{warningPrefix} {message}");
        }

        /// <summary>
        /// Logs an error message if the current LogLevel allows it (VERBOSE, WARNINGS_ERRORS, or ERRORS).
        /// Uses the ErrorColor defined in LoggerSettings.
        /// </summary>
        /// <param name="message">The message to log.</param>
        [HideInCallstack]
        public void LogError(string message)
        {
            EnsureInitialized();
            if (level > LogLevel.ERRORS) return;
            string errorPrefix = RichTextFormatter.BoldColor($"[{callingType.Name}]", LoggerSettings.ErrorColor);
            Debug.LogError($"{errorPrefix} {message}");
        }

        /// <summary>
        /// Updates the cached formatted prefix string based on the current log color.
        /// </summary>
        private void UpdateFormattedPrefix()
        {
            // Convert Color to hex format for rich text
            string colorHex = ColorUtility.ToHtmlStringRGB(logColor);
            formattedPrefix = RichTextFormatter.BoldColor($"[{callingType.Name}]", $"#{colorHex}");
        }

        /// <summary>
        /// Asserts a condition. In development builds, logs an assertion error with the class prefix if the condition is false.
        /// Stripped from release builds.
        /// </summary>
        [HideInCallstack]
        [System.Diagnostics.Conditional("UNITY_ASSERTIONS")]
        public void Assert(bool condition, string message)
        {
            if (condition) return;
            EnsureInitialized();
            string assertPrefix = RichTextFormatter.BoldColor($"[{callingType.Name}]", LoggerSettings.ErrorColor);
            Debug.Assert(false, $"{assertPrefix} {message}");
        }

        /// <summary>
        /// Static version of Assert. Uses the type name directly.
        /// Stripped from release builds.
        /// </summary>
        [HideInCallstack]
        [System.Diagnostics.Conditional("UNITY_ASSERTIONS")]
        public static void StaticAssert(bool condition, string message)
        {
            if (condition) return;
            string assertPrefix = RichTextFormatter.BoldColor($"[{typeof(T).Name}]", LoggerSettings.ErrorColor);
            Debug.Assert(false, $"{assertPrefix} {message}");
        }

        [HideInCallstack]
        public static void StaticLog(string message)
        {
            string formattedPrefix = RichTextFormatter.Bold($"[{typeof(T).Name}]");
            Debug.Log($"{formattedPrefix} {message}");
        }

        [HideInCallstack]
        public static void StaticLogError(string message)
        {
            string errorPrefix = RichTextFormatter.BoldColor($"[{typeof(T).Name}]", LoggerSettings.ErrorColor);
            Debug.LogError($"{errorPrefix} {message}");
        }

        [HideInCallstack]
        public static void StaticLogWarning(string message)
        {
            string errorPrefix = RichTextFormatter.BoldColor($"[{typeof(T).Name}]", LoggerSettings.WarningColor);
            Debug.Log($"{errorPrefix} {message}");
        }

        /// <summary>
        /// Defines the logging verbosity levels.
        /// </summary>
        public enum LogLevel
        {
            /// <summary>Logs all messages (Log, LogWarning, LogError).</summary>
            INFO_ERRORS_WARNINGS,
            /// <summary>Logs only warnings and errors (LogWarning, LogError).</summary>
            WARNINGS_ERRORS,
            /// <summary>Logs only errors (LogError).</summary>
            ERRORS,
            /// <summary>Logs nothing.</summary>
            NONE
        }
    }
}