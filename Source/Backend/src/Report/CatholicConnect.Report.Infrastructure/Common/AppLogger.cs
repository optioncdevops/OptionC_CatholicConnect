namespace CatholicConnect.Report.Infrastructure.Common
{
    /// <summary>
    /// Writes log messages whose text is a template from a message catalog (for example the {Name}LogMessages classes)
    /// without calling the ILogger extension methods directly (analyzer rule CA1848). Each call site is turned into a
    /// cached LoggerMessage delegate, so there is no parsing of the template after the first call.
    /// Call it as <c>AppLogger.LogWarning(logger, exception, ParishLogMessages.NotFound, parishId)</c>; the number of
    /// arguments must equal the number of placeholders in the template. Pass null as the exception when there is none.
    /// </summary>
    public static class AppLogger
    {
        /// <summary>
        /// Writes a trace-level message with no placeholder values.
        /// </summary>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        public static void LogTrace(ILogger logger, Exception? exception, string message)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetNoArg(LogLevel.Trace, message)(logger, exception);
        }

        /// <summary>
        /// Writes a debug-level message with no placeholder values.
        /// </summary>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        public static void LogDebug(ILogger logger, Exception? exception, string message)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetNoArg(LogLevel.Debug, message)(logger, exception);
        }

        /// <summary>
        /// Writes a information-level message with no placeholder values.
        /// </summary>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        public static void LogInformation(ILogger logger, Exception? exception, string message)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetNoArg(LogLevel.Information, message)(logger, exception);
        }

        /// <summary>
        /// Writes a warning-level message with no placeholder values.
        /// </summary>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        public static void LogWarning(ILogger logger, Exception? exception, string message)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetNoArg(LogLevel.Warning, message)(logger, exception);
        }

        /// <summary>
        /// Writes a error-level message with no placeholder values.
        /// </summary>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        public static void LogError(ILogger logger, Exception? exception, string message)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetNoArg(LogLevel.Error, message)(logger, exception);
        }

        /// <summary>
        /// Writes a critical-level message with no placeholder values.
        /// </summary>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        public static void LogCritical(ILogger logger, Exception? exception, string message)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetNoArg(LogLevel.Critical, message)(logger, exception);
        }

        /// <summary>
        /// Writes a trace-level message with 1 placeholder value.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        public static void LogTrace<T1>(ILogger logger, Exception? exception, string message, T1 arg1)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetOneArg<T1>(LogLevel.Trace, message)(logger, arg1, exception);
        }

        /// <summary>
        /// Writes a debug-level message with 1 placeholder value.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        public static void LogDebug<T1>(ILogger logger, Exception? exception, string message, T1 arg1)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetOneArg<T1>(LogLevel.Debug, message)(logger, arg1, exception);
        }

        /// <summary>
        /// Writes a information-level message with 1 placeholder value.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        public static void LogInformation<T1>(ILogger logger, Exception? exception, string message, T1 arg1)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetOneArg<T1>(LogLevel.Information, message)(logger, arg1, exception);
        }

        /// <summary>
        /// Writes a warning-level message with 1 placeholder value.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        public static void LogWarning<T1>(ILogger logger, Exception? exception, string message, T1 arg1)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetOneArg<T1>(LogLevel.Warning, message)(logger, arg1, exception);
        }

        /// <summary>
        /// Writes a error-level message with 1 placeholder value.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        public static void LogError<T1>(ILogger logger, Exception? exception, string message, T1 arg1)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetOneArg<T1>(LogLevel.Error, message)(logger, arg1, exception);
        }

        /// <summary>
        /// Writes a critical-level message with 1 placeholder value.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        public static void LogCritical<T1>(ILogger logger, Exception? exception, string message, T1 arg1)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetOneArg<T1>(LogLevel.Critical, message)(logger, arg1, exception);
        }

        /// <summary>
        /// Writes a trace-level message with 2 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        public static void LogTrace<T1, T2>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetTwoArg<T1, T2>(LogLevel.Trace, message)(logger, arg1, arg2, exception);
        }

        /// <summary>
        /// Writes a debug-level message with 2 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        public static void LogDebug<T1, T2>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetTwoArg<T1, T2>(LogLevel.Debug, message)(logger, arg1, arg2, exception);
        }

        /// <summary>
        /// Writes a information-level message with 2 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        public static void LogInformation<T1, T2>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetTwoArg<T1, T2>(LogLevel.Information, message)(logger, arg1, arg2, exception);
        }

        /// <summary>
        /// Writes a warning-level message with 2 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        public static void LogWarning<T1, T2>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetTwoArg<T1, T2>(LogLevel.Warning, message)(logger, arg1, arg2, exception);
        }

        /// <summary>
        /// Writes a error-level message with 2 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        public static void LogError<T1, T2>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetTwoArg<T1, T2>(LogLevel.Error, message)(logger, arg1, arg2, exception);
        }

        /// <summary>
        /// Writes a critical-level message with 2 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        public static void LogCritical<T1, T2>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetTwoArg<T1, T2>(LogLevel.Critical, message)(logger, arg1, arg2, exception);
        }

        /// <summary>
        /// Writes a trace-level message with 3 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        public static void LogTrace<T1, T2, T3>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetThreeArg<T1, T2, T3>(LogLevel.Trace, message)(logger, arg1, arg2, arg3, exception);
        }

        /// <summary>
        /// Writes a debug-level message with 3 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        public static void LogDebug<T1, T2, T3>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetThreeArg<T1, T2, T3>(LogLevel.Debug, message)(logger, arg1, arg2, arg3, exception);
        }

        /// <summary>
        /// Writes a information-level message with 3 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        public static void LogInformation<T1, T2, T3>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetThreeArg<T1, T2, T3>(LogLevel.Information, message)(logger, arg1, arg2, arg3, exception);
        }

        /// <summary>
        /// Writes a warning-level message with 3 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        public static void LogWarning<T1, T2, T3>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetThreeArg<T1, T2, T3>(LogLevel.Warning, message)(logger, arg1, arg2, arg3, exception);
        }

        /// <summary>
        /// Writes a error-level message with 3 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        public static void LogError<T1, T2, T3>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetThreeArg<T1, T2, T3>(LogLevel.Error, message)(logger, arg1, arg2, arg3, exception);
        }

        /// <summary>
        /// Writes a critical-level message with 3 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        public static void LogCritical<T1, T2, T3>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetThreeArg<T1, T2, T3>(LogLevel.Critical, message)(logger, arg1, arg2, arg3, exception);
        }

        /// <summary>
        /// Writes a trace-level message with 4 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        public static void LogTrace<T1, T2, T3, T4>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFourArg<T1, T2, T3, T4>(LogLevel.Trace, message)(logger, arg1, arg2, arg3, arg4, exception);
        }

        /// <summary>
        /// Writes a debug-level message with 4 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        public static void LogDebug<T1, T2, T3, T4>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFourArg<T1, T2, T3, T4>(LogLevel.Debug, message)(logger, arg1, arg2, arg3, arg4, exception);
        }

        /// <summary>
        /// Writes a information-level message with 4 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        public static void LogInformation<T1, T2, T3, T4>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFourArg<T1, T2, T3, T4>(LogLevel.Information, message)(logger, arg1, arg2, arg3, arg4, exception);
        }

        /// <summary>
        /// Writes a warning-level message with 4 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        public static void LogWarning<T1, T2, T3, T4>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFourArg<T1, T2, T3, T4>(LogLevel.Warning, message)(logger, arg1, arg2, arg3, arg4, exception);
        }

        /// <summary>
        /// Writes a error-level message with 4 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        public static void LogError<T1, T2, T3, T4>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFourArg<T1, T2, T3, T4>(LogLevel.Error, message)(logger, arg1, arg2, arg3, arg4, exception);
        }

        /// <summary>
        /// Writes a critical-level message with 4 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        public static void LogCritical<T1, T2, T3, T4>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFourArg<T1, T2, T3, T4>(LogLevel.Critical, message)(logger, arg1, arg2, arg3, arg4, exception);
        }

        /// <summary>
        /// Writes a trace-level message with 5 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        public static void LogTrace<T1, T2, T3, T4, T5>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFiveArg<T1, T2, T3, T4, T5>(LogLevel.Trace, message)(logger, arg1, arg2, arg3, arg4, arg5, exception);
        }

        /// <summary>
        /// Writes a debug-level message with 5 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        public static void LogDebug<T1, T2, T3, T4, T5>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFiveArg<T1, T2, T3, T4, T5>(LogLevel.Debug, message)(logger, arg1, arg2, arg3, arg4, arg5, exception);
        }

        /// <summary>
        /// Writes a information-level message with 5 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        public static void LogInformation<T1, T2, T3, T4, T5>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFiveArg<T1, T2, T3, T4, T5>(LogLevel.Information, message)(logger, arg1, arg2, arg3, arg4, arg5, exception);
        }

        /// <summary>
        /// Writes a warning-level message with 5 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        public static void LogWarning<T1, T2, T3, T4, T5>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFiveArg<T1, T2, T3, T4, T5>(LogLevel.Warning, message)(logger, arg1, arg2, arg3, arg4, arg5, exception);
        }

        /// <summary>
        /// Writes a error-level message with 5 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        public static void LogError<T1, T2, T3, T4, T5>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFiveArg<T1, T2, T3, T4, T5>(LogLevel.Error, message)(logger, arg1, arg2, arg3, arg4, arg5, exception);
        }

        /// <summary>
        /// Writes a critical-level message with 5 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        public static void LogCritical<T1, T2, T3, T4, T5>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetFiveArg<T1, T2, T3, T4, T5>(LogLevel.Critical, message)(logger, arg1, arg2, arg3, arg4, arg5, exception);
        }

        /// <summary>
        /// Writes a trace-level message with 6 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <typeparam name="T6">Type of the sixth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        /// <param name="arg6">Value of the sixth placeholder of the template.</param>
        public static void LogTrace<T1, T2, T3, T4, T5, T6>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetSixArg<T1, T2, T3, T4, T5, T6>(LogLevel.Trace, message)(logger, arg1, arg2, arg3, arg4, arg5, arg6, exception);
        }

        /// <summary>
        /// Writes a debug-level message with 6 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <typeparam name="T6">Type of the sixth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        /// <param name="arg6">Value of the sixth placeholder of the template.</param>
        public static void LogDebug<T1, T2, T3, T4, T5, T6>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetSixArg<T1, T2, T3, T4, T5, T6>(LogLevel.Debug, message)(logger, arg1, arg2, arg3, arg4, arg5, arg6, exception);
        }

        /// <summary>
        /// Writes a information-level message with 6 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <typeparam name="T6">Type of the sixth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        /// <param name="arg6">Value of the sixth placeholder of the template.</param>
        public static void LogInformation<T1, T2, T3, T4, T5, T6>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetSixArg<T1, T2, T3, T4, T5, T6>(LogLevel.Information, message)(logger, arg1, arg2, arg3, arg4, arg5, arg6, exception);
        }

        /// <summary>
        /// Writes a warning-level message with 6 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <typeparam name="T6">Type of the sixth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        /// <param name="arg6">Value of the sixth placeholder of the template.</param>
        public static void LogWarning<T1, T2, T3, T4, T5, T6>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetSixArg<T1, T2, T3, T4, T5, T6>(LogLevel.Warning, message)(logger, arg1, arg2, arg3, arg4, arg5, arg6, exception);
        }

        /// <summary>
        /// Writes a error-level message with 6 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <typeparam name="T6">Type of the sixth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        /// <param name="arg6">Value of the sixth placeholder of the template.</param>
        public static void LogError<T1, T2, T3, T4, T5, T6>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetSixArg<T1, T2, T3, T4, T5, T6>(LogLevel.Error, message)(logger, arg1, arg2, arg3, arg4, arg5, arg6, exception);
        }

        /// <summary>
        /// Writes a critical-level message with 6 placeholder values.
        /// </summary>
        /// <typeparam name="T1">Type of the first placeholder value.</typeparam>
        /// <typeparam name="T2">Type of the second placeholder value.</typeparam>
        /// <typeparam name="T3">Type of the third placeholder value.</typeparam>
        /// <typeparam name="T4">Type of the fourth placeholder value.</typeparam>
        /// <typeparam name="T5">Type of the fifth placeholder value.</typeparam>
        /// <typeparam name="T6">Type of the sixth placeholder value.</typeparam>
        /// <param name="logger">Logger that receives the message.</param>
        /// <param name="exception">Exception to attach, or null.</param>
        /// <param name="message">Message template from a message catalog.</param>
        /// <param name="arg1">Value of the first placeholder of the template.</param>
        /// <param name="arg2">Value of the second placeholder of the template.</param>
        /// <param name="arg3">Value of the third placeholder of the template.</param>
        /// <param name="arg4">Value of the fourth placeholder of the template.</param>
        /// <param name="arg5">Value of the fifth placeholder of the template.</param>
        /// <param name="arg6">Value of the sixth placeholder of the template.</param>
        public static void LogCritical<T1, T2, T3, T4, T5, T6>(ILogger logger, Exception? exception, string message, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6)
        {
            ArgumentNullException.ThrowIfNull(logger);

            GetSixArg<T1, T2, T3, T4, T5, T6>(LogLevel.Critical, message)(logger, arg1, arg2, arg3, arg4, arg5, arg6, exception);
        }

        private static Action<ILogger, Exception?> GetNoArg(LogLevel level, string message)
        {
            return NoArgCache._items.GetOrAdd((level, message), key => LoggerMessage.Define(key.Level, new EventId(0, key.Message), key.Message));
        }

        private static Action<ILogger, T1, Exception?> GetOneArg<T1>(LogLevel level, string message)
        {
            return Cache1<T1>._items.GetOrAdd((level, message), key => LoggerMessage.Define<T1>(key.Level, new EventId(0, key.Message), key.Message));
        }

        private static Action<ILogger, T1, T2, Exception?> GetTwoArg<T1, T2>(LogLevel level, string message)
        {
            return Cache2<T1, T2>._items.GetOrAdd((level, message), key => LoggerMessage.Define<T1, T2>(key.Level, new EventId(0, key.Message), key.Message));
        }

        private static Action<ILogger, T1, T2, T3, Exception?> GetThreeArg<T1, T2, T3>(LogLevel level, string message)
        {
            return Cache3<T1, T2, T3>._items.GetOrAdd((level, message), key => LoggerMessage.Define<T1, T2, T3>(key.Level, new EventId(0, key.Message), key.Message));
        }

        private static Action<ILogger, T1, T2, T3, T4, Exception?> GetFourArg<T1, T2, T3, T4>(LogLevel level, string message)
        {
            return Cache4<T1, T2, T3, T4>._items.GetOrAdd((level, message), key => LoggerMessage.Define<T1, T2, T3, T4>(key.Level, new EventId(0, key.Message), key.Message));
        }

        private static Action<ILogger, T1, T2, T3, T4, T5, Exception?> GetFiveArg<T1, T2, T3, T4, T5>(LogLevel level, string message)
        {
            return Cache5<T1, T2, T3, T4, T5>._items.GetOrAdd((level, message), key => LoggerMessage.Define<T1, T2, T3, T4, T5>(key.Level, new EventId(0, key.Message), key.Message));
        }

        private static Action<ILogger, T1, T2, T3, T4, T5, T6, Exception?> GetSixArg<T1, T2, T3, T4, T5, T6>(LogLevel level, string message)
        {
            return Cache6<T1, T2, T3, T4, T5, T6>._items.GetOrAdd((level, message), key => LoggerMessage.Define<T1, T2, T3, T4, T5, T6>(key.Level, new EventId(0, key.Message), key.Message));
        }

        private static class NoArgCache
        {
            internal static readonly ConcurrentDictionary<(LogLevel Level, string Message), Action<ILogger, Exception?>> _items = new();
        }

        private static class Cache1<T1>
        {
            internal static readonly ConcurrentDictionary<(LogLevel Level, string Message), Action<ILogger, T1, Exception?>> _items = new();
        }

        private static class Cache2<T1, T2>
        {
            internal static readonly ConcurrentDictionary<(LogLevel Level, string Message), Action<ILogger, T1, T2, Exception?>> _items = new();
        }

        private static class Cache3<T1, T2, T3>
        {
            internal static readonly ConcurrentDictionary<(LogLevel Level, string Message), Action<ILogger, T1, T2, T3, Exception?>> _items = new();
        }

        private static class Cache4<T1, T2, T3, T4>
        {
            internal static readonly ConcurrentDictionary<(LogLevel Level, string Message), Action<ILogger, T1, T2, T3, T4, Exception?>> _items = new();
        }

        private static class Cache5<T1, T2, T3, T4, T5>
        {
            internal static readonly ConcurrentDictionary<(LogLevel Level, string Message), Action<ILogger, T1, T2, T3, T4, T5, Exception?>> _items = new();
        }

        private static class Cache6<T1, T2, T3, T4, T5, T6>
        {
            internal static readonly ConcurrentDictionary<(LogLevel Level, string Message), Action<ILogger, T1, T2, T3, T4, T5, T6, Exception?>> _items = new();
        }
    }
}
