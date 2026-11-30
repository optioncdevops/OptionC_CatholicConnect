namespace CatholicConnect.Report.Infrastructure.Common.Data
{
    /// <summary>
    /// Runs raw SQL text through Dapper on the ConnString database, for queries on SQL Server: SQL text from QueryText, or a stored procedure from StoredProcedure with CommandType.StoredProcedure.
    /// The SQL texts live in the QueryText class, the stored procedure names in StoredProcedure and the parameter names in Params (all in the service's Infrastructure project); always pass values as named
    /// parameters (@name), never concatenate them into the text.
    /// </summary>
    public interface IDapperHandler
    {
        /// <summary>
        /// Runs a query and returns every row mapped to T.
        /// </summary>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The mapped rows (empty when there are none).</returns>
        Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text);

        /// <summary>
        /// Runs a query and returns the first row mapped to T, or default when there is none.
        /// </summary>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The first row, or default.</returns>
        Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text);

        /// <summary>
        /// Runs a query that must return exactly one row and returns it mapped to T.
        /// </summary>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The single row; throws InvalidOperationException when there are none or several.</returns>
        Task<T> QuerySingleAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text);

        /// <summary>
        /// Runs a query and returns the first column of the first row, or default when there is no row.
        /// </summary>
        /// <typeparam name="T">Value type.</typeparam>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The scalar value, or default.</returns>
        Task<T?> ExecuteScalarAsync<T>(string sql, object? parameters = null, CommandType commandType = CommandType.Text);

        /// <summary>
        /// Runs an INSERT, UPDATE, DELETE or DDL statement.
        /// </summary>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The number of rows affected.</returns>
        Task<int> ExecuteAsync(string sql, object? parameters = null, CommandType commandType = CommandType.Text);

        /// <summary>
        /// Runs a query that returns several result sets and lets the caller read them while the connection is open.
        /// </summary>
        /// <typeparam name="TResult">Type produced by the read callback.</typeparam>
        /// <param name="sql">SQL text or stored procedure name.</param>
        /// <param name="parameters">Anonymous object or DynamicParameters with the named parameters; may be null.</param>
        /// <param name="read">Reads the result sets (grid.ReadAsync&lt;T&gt;()) and builds the result.</param>
        /// <param name="commandType">Text for SQL text, StoredProcedure for a stored procedure name.</param>
        /// <returns>The value returned by the callback.</returns>
        Task<TResult> QueryMultipleAsync<TResult>(string sql, object? parameters, Func<SqlMapper.GridReader, Task<TResult>> read, CommandType commandType = CommandType.Text);
    }
}
