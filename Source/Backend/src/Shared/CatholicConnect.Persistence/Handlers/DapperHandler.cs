namespace CatholicConnect.Persistence.Handlers
{
    /// <summary>
    /// Dapper implementation of IDapperHandler. Every call opens its own SqlConnection (SQL Server) on the connection string named by ConnectionName (ConnectionStrings:ConnString; a derived handler such as EDDapperHandler names another)
    /// and disposes it when the call ends.
    /// </summary>
    /// <param name="configuration">Application configuration holding the connection string.</param>
    public class DapperHandler(IConfiguration configuration): IDapperHandler
    {
        private const int CommandTimeoutSeconds = 300;

        static DapperHandler()
        {
            // SQL Server columns are normally PascalCase and match the properties directly; this also lets a snake_case alias (created_by) map to CreatedBy.
            DefaultTypeMap.MatchNamesWithUnderscores = true;
        }

        /// <summary>
        /// Gets the name of the connection string (ConnectionStrings section) every call of this handler opens: ConnString. A handler for a second
        /// database of the same host derives from this class and returns its own name (EDDapperHandler: EDConnString).
        /// </summary>
        protected virtual string ConnectionName => Constant.DBConnectionName.ConnString;

        /// <summary>
        /// Runs a query and returns every row mapped to T.
        /// </summary>
        /// <remarks>
        /// Opens its own connection on the connection string named by ConnectionName (ConnString), runs the command with a 300-second timeout and disposes
        /// the connection when the call ends. The rows are buffered into the result before the connection is closed.
        /// </remarks>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The mapped rows (empty when there are none).</returns>
        /// <exception cref="InvalidOperationException">The connection string named by ConnectionName is not configured.</exception>
        public async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = CreateConnection();
            return await connection.QueryAsync<T>(sql, parameters, commandType: commandType, commandTimeout: CommandTimeoutSeconds);
        }

        /// <summary>
        /// Runs a query and returns the first row mapped to T, or default when there is none.
        /// </summary>
        /// <remarks>
        /// Opens its own connection on the connection string named by ConnectionName (ConnString), runs the command with a 300-second timeout and disposes
        /// the connection when the call ends. Further rows, if any, are ignored.
        /// </remarks>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The first row, or default.</returns>
        /// <exception cref="InvalidOperationException">The connection string named by ConnectionName is not configured.</exception>
        public async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = CreateConnection();
            return await connection.QueryFirstOrDefaultAsync<T>(sql, parameters, commandType: commandType, commandTimeout: CommandTimeoutSeconds);
        }

        /// <summary>
        /// Runs a query that must return exactly one row and returns it mapped to T.
        /// </summary>
        /// <remarks>
        /// Opens its own connection on the connection string named by ConnectionName (ConnString), runs the command with a 300-second timeout and disposes
        /// the connection when the call ends. Use it only where the data guarantees one row; otherwise use QueryFirstOrDefaultAsync.
        /// </remarks>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The single row.</returns>
        /// <exception cref="InvalidOperationException">The connection string named by ConnectionName is not configured, or the query returned no row or more than one row.</exception>
        public async Task<T> QuerySingleAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = CreateConnection();
            return await connection.QuerySingleAsync<T>(sql, parameters, commandType: commandType, commandTimeout: CommandTimeoutSeconds);
        }

        /// <summary>
        /// Runs a query and returns the first column of the first row, or default when there is no row.
        /// </summary>
        /// <remarks>
        /// Opens its own connection on the connection string named by ConnectionName (ConnString), runs the command with a 300-second timeout and disposes
        /// the connection when the call ends. Typical use is a count, an exists check or the id returned by an INSERT ... OUTPUT INSERTED.Id or by SELECT SCOPE_IDENTITY().
        /// </remarks>
        /// <typeparam name="T">Value type.</typeparam>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The scalar value, or default.</returns>
        /// <exception cref="InvalidOperationException">The connection string named by ConnectionName is not configured.</exception>
        public async Task<T?> ExecuteScalarAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = CreateConnection();
            return await connection.ExecuteScalarAsync<T>(sql, parameters, commandType: commandType, commandTimeout: CommandTimeoutSeconds);
        }

        /// <summary>
        /// Runs an INSERT, UPDATE, DELETE or DDL statement.
        /// </summary>
        /// <remarks>
        /// Opens its own connection on the connection string named by ConnectionName (ConnString), runs the command with a 300-second timeout and disposes
        /// the connection when the call ends. The statement is not wrapped in a transaction of its own.
        /// </remarks>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The number of rows affected.</returns>
        /// <exception cref="InvalidOperationException">The connection string named by ConnectionName is not configured.</exception>
        public async Task<int> ExecuteAsync(string sql, object? parameters = null, CommandType commandType = CommandType.Text)
        {
            using IDbConnection connection = CreateConnection();
            return await connection.ExecuteAsync(sql, parameters, commandType: commandType, commandTimeout: CommandTimeoutSeconds);
        }

        /// <summary>
        /// Runs a query that returns several result sets and lets the caller read them while the connection is open.
        /// </summary>
        /// <remarks>
        /// Opens its own connection on the connection string named by ConnectionName (ConnString), runs the command with a 300-second timeout, passes the
        /// grid to the callback and disposes the grid and the connection when the callback returns. The grid must not be used
        /// after the callback finishes, so the callback reads every result set it needs.
        /// </remarks>
        /// <typeparam name="TResult">Type produced by the read callback.</typeparam>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="read">Reads the result sets (grid.ReadAsync&lt;T&gt;()) and builds the result.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The value returned by the callback.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="read"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The connection string named by ConnectionName is not configured.</exception>
        public async Task<TResult> QueryMultipleAsync<TResult>(string sql, object? parameters, Func<SqlMapper.GridReader, Task<TResult>> read, CommandType commandType = CommandType.Text)
        {
            ArgumentNullException.ThrowIfNull(read);

            // Dapper caches the first result set of a grid under the same key as a single-type read of the same SQL, result type and parameter type, but builds that entry
            // WITHOUT example parameters: it would then bind the parameters of a later QueryFirstOrDefaultAsync / QueryAsync of that key by reflection over the
            // DynamicParameters object itself (its ParameterNames and RemoveUnused properties) and the procedure fails with error 201 ("expects parameter @ActionId"). A
            // DynamicParameters is therefore passed to the grid as a private subclass, which gives the grid its own cache keys.
            object? gridParameters = parameters;
            if (parameters is DynamicParameters)
            {
                var copy = new GridParameters();
                copy.AddDynamicParams(parameters);
                gridParameters = copy;
            }

            using IDbConnection connection = CreateConnection();
            using var grid = await connection.QueryMultipleAsync(sql, gridParameters, commandType: commandType, commandTimeout: CommandTimeoutSeconds);
            return await read(grid);
        }

        /// <summary>
        /// DynamicParameters used only for QueryMultipleAsync, so that the Dapper cache keys of a grid never equal those of a single-type read (see QueryMultipleAsync).
        /// </summary>
        private sealed class GridParameters: DynamicParameters
        {
        }

        private SqlConnection CreateConnection()
        {
            string connectionString = configuration.GetConnectionString(ConnectionName)
                ?? throw new InvalidOperationException(ExceptionMessages.ConnectionStringMissing.Replace("{0}", ConnectionName, StringComparison.Ordinal));
            return new SqlConnection(connectionString);
        }
    }
}
