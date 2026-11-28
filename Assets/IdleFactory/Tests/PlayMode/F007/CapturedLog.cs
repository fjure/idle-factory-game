using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IdleFactory.Tests.PlayMode.F007
{
    /// <summary>
    /// Takes over the Unity log handler for the length of a using block and keeps the errors, so that a test can assert on an expected, coded error (the F006-lattice
    /// guard of T610 review F2) instead of failing on it. Other entries go on to the handler it replaced. Errors do not reach the editor log, so the runner's fatal-log
    /// patterns never see them.
    /// </summary>
    internal sealed class CapturedLog : ILogHandler, IDisposable
    {
        private readonly ILogHandler original;

        public CapturedLog()
        {
            original = Debug.unityLogger.logHandler;
            Debug.unityLogger.logHandler = this;
        }

        public List<string> Errors { get; } = new List<string>();

        public void LogFormat(LogType logType, Object context, string format, params object[] args)
        {
            if (logType == LogType.Error || logType == LogType.Assert)
            {
                Errors.Add(args == null || args.Length == 0 ? format : string.Format(format, args));
                return;
            }

            original.LogFormat(logType, context, format, args);
        }

        public void LogException(Exception exception, Object context) => original.LogException(exception, context);

        public void Dispose() => Debug.unityLogger.logHandler = original;
    }
}
