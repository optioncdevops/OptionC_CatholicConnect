namespace CatholicConnect.Report.API.Common
{
    /// <summary>
    /// Configures Serilog for a host: console, a daily rolling file (serilogs/{name}_.log) and, when the audit database
    /// is reachable, SQL Server tables {name}_audit_log, {name}_error_logs, {name}_warning_logs and {name}_debug_logs.
    /// </summary>
    public static class SerilogExtension
    {
        private const string ConsoleTemplate = "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}";
        private const int ConnectTimeoutSeconds = 3;
        private const int NameColumnLength = 256;

        /// <summary>
        /// Replaces the default logging with Serilog.
        /// </summary>
        /// <param name="hostBuilder">Host builder being configured.</param>
        /// <param name="contentRootPath">Content root; log files go to its serilogs folder.</param>
        /// <param name="connectionString">AuditLogDB connection string; null or blank disables the database sinks.</param>
        /// <param name="logName">Host name used for the file and table names (see Constant.LogName).</param>
        public static void AddSerilogConfiguration(this IHostBuilder hostBuilder, string contentRootPath, string? connectionString, string logName)
        {
            ArgumentNullException.ThrowIfNull(hostBuilder);
            ArgumentException.ThrowIfNullOrWhiteSpace(contentRootPath);
            ArgumentException.ThrowIfNullOrWhiteSpace(logName);

            var loggerConfig = new LoggerConfiguration()
                .Enrich.FromLogContext()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                .MinimumLevel.Override("System", LogEventLevel.Warning)
                .WriteTo.Console(outputTemplate: ConsoleTemplate)
                .WriteTo.File(
                    path: Path.Combine(contentRootPath, "serilogs", $"{logName}_.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 30,
                    shared: true);

            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                if (CanConnect(connectionString, out string reason))
                {
                    loggerConfig = AddSqlServerSinks(loggerConfig, connectionString, logName);
                }
                else
                {
                    Console.WriteLine($"[Serilog] WARNING: audit database not reachable ({reason}); '{logName}' logs go to the console and file only.");
                }
            }

            Log.Logger = loggerConfig.CreateLogger();
            hostBuilder.UseSerilog();
        }

        private static bool CanConnect(string connectionString, out string reason)
        {
            try
            {
                var builder = new SqlConnectionStringBuilder(connectionString) { ConnectTimeout = ConnectTimeoutSeconds };
                using var connection = new SqlConnection(builder.ConnectionString);
                connection.Open();
                reason = string.Empty;
                return true;
            }
            catch (Exception exception) when (exception is SqlException or ArgumentException or InvalidOperationException)
            {
                reason = exception.GetType().Name;
                return false;
            }
        }

        private static LoggerConfiguration AddSqlServerSinks(LoggerConfiguration loggerConfig, string connectionString, string logName)
        {
            var auditColumns = BuildColumns(
                new SqlColumn { ColumnName = "user_id", PropertyName = LogProperty.UserId, DataType = SqlDbType.NVarChar, DataLength = NameColumnLength },
                new SqlColumn { ColumnName = "controller_name", PropertyName = LogProperty.ControllerName, DataType = SqlDbType.NVarChar, DataLength = NameColumnLength },
                new SqlColumn { ColumnName = "action_name", PropertyName = LogProperty.ActionName, DataType = SqlDbType.NVarChar, DataLength = NameColumnLength },
                new SqlColumn { ColumnName = "change_data", PropertyName = LogProperty.ChangeData, DataType = SqlDbType.NVarChar, DataLength = -1 });

            var levelColumns = BuildColumns(
                new SqlColumn { ColumnName = "user_id", PropertyName = LogProperty.UserId, DataType = SqlDbType.NVarChar, DataLength = NameColumnLength },
                new SqlColumn { ColumnName = "action_name", PropertyName = LogProperty.ActionName, DataType = SqlDbType.NVarChar, DataLength = NameColumnLength });

            return loggerConfig
                .WriteTo.Logger(configuration => configuration
                    .Filter.ByIncludingOnly(Matching.WithProperty(LogProperty.ChangeData))
                    .WriteTo.MSSqlServer(connectionString, TableOptions($"{logName}_audit_log"), columnOptions: auditColumns))
                .WriteTo.Logger(configuration => configuration
                    .Filter.ByIncludingOnly(logEvent => logEvent.Level == LogEventLevel.Error)
                    .WriteTo.MSSqlServer(connectionString, TableOptions($"{logName}_error_logs"), columnOptions: levelColumns))
                .WriteTo.Logger(configuration => configuration
                    .Filter.ByIncludingOnly(logEvent => logEvent.Level == LogEventLevel.Warning)
                    .WriteTo.MSSqlServer(connectionString, TableOptions($"{logName}_warning_logs"), columnOptions: levelColumns))
                .WriteTo.Logger(configuration => configuration
                    .Filter.ByIncludingOnly(logEvent => logEvent.Level == LogEventLevel.Debug)
                    .WriteTo.MSSqlServer(connectionString, TableOptions($"{logName}_debug_logs"), columnOptions: levelColumns));
        }

        private static MSSqlServerSinkOptions TableOptions(string tableName)
        {
            return new MSSqlServerSinkOptions { TableName = tableName, AutoCreateSqlTable = true };
        }

        // The standard columns keep the names of the other audit tables (message, level, timestamp, exception); the template
        // and the property bag are not stored, only the properties listed as additional columns.
        private static ColumnOptions BuildColumns(params SqlColumn[] additionalColumns)
        {
            var columns = new ColumnOptions();
            columns.Store.Remove(StandardColumn.MessageTemplate);
            columns.Store.Remove(StandardColumn.Properties);
            columns.Id.ColumnName = "id";
            columns.Message.ColumnName = "message";
            columns.Level.ColumnName = "level";
            columns.TimeStamp.ColumnName = "timestamp";
            columns.Exception.ColumnName = "exception";
            columns.AdditionalColumns = new Collection<SqlColumn>(additionalColumns);
            return columns;
        }
    }
}
