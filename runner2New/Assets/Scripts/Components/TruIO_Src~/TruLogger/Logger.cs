using System;

namespace TruLogger
{
    public static class Logger
    {
        public static Action<string> traceLoggers = null;
        public static Action<string> debugLoggers = null;
        public static Action<string> infoLoggers = null;
        public static Action<string> warningLoggers = null;
        public static Action<string> errorLoggers = null;

        public static void Trace(string trace)
        {
            traceLoggers?.Invoke(trace);
        }

        public static void Debug(string debug)
        {
            debugLoggers?.Invoke(debug);
        }

        public static void Info(string info)
        {
            infoLoggers?.Invoke(info);
        }

        public static void Warning(string warning)
        {
            warningLoggers?.Invoke(warning);
        }

        public static void Error(string error)
        {
            errorLoggers?.Invoke(error);
        }
    }
}
