namespace CatholicConnect.Report.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IReportRepository for the Report microservice. It holds a handler per database: IDapperHandler on
    /// ConnString (optionccom_parish) and IEDDapperHandler on EDConnString (optionccom_ed). It is the one place that builds the SQL parameters of a
    /// report, so the scope parameter and the row cap are always added here, with the values the engine took from the token and the settings.
    /// </summary>
    /// <param name="dapperHandler">Handler of the Diocese, Parish and ParishAcutis database.</param>
    /// <param name="edDapperHandler">Handler of the Event and Donor database.</param>
    public class ReportRepository(IDapperHandler dapperHandler, IEDDapperHandler edDapperHandler): IReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the rows of a report from the database the query names.
        /// </summary>
        /// <remarks>
        /// Purpose: The one data access of the report engine; every report reads its rows through it.
        /// Request Flow: ReportDefinition.BuildAsync() -> ReportRepository.GetReportRowsAsync() -> SQL Server.
        /// Validation Details: A value named like an engine parameter (DioceseId, ParishId, OrganizationId, MaxRows, with or without @, any letter case) is a
        /// programming error of the definition and throws before anything runs, so a client value can never stand in for the scope.
        /// Business Logic: Adds each value under its name, then the scope parameter of query.Scope (Params.Report.DioceseId, ParishId or OrganizationId)
        /// with query.ScopeId and Params.Report.MaxRows with query.MaxRows, both Int32. ReportDatabase.Parish runs on IDapperHandler,
        /// ReportDatabase.EventDonor on IEDDapperHandler.
        /// Repository Interaction: query.Procedure (a StoredProcedure constant) with CommandType.StoredProcedure (Dapper).
        /// Response Details: The rows mapped by column name to TRow, buffered into a list (at most query.MaxRows, the procedure applies TOP (@MaxRows)).
        /// </remarks>
        /// <typeparam name="TRow">The row class of the report.</typeparam>
        /// <param name="query">The database, procedure, scope, row cap and parameter values.</param>
        /// <returns>The rows of the report.</returns>
        /// <exception cref="InvalidOperationException">A value is named like an engine parameter.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The query names a database or scope that is not a ReportDatabase or ReportScope value.</exception>
        public async Task<List<TRow>> GetReportRowsAsync<TRow>(ReportDataQuery query)
        {
            ArgumentNullException.ThrowIfNull(query);
            string[] engineParameters = [Params.Report.DioceseId, Params.Report.ParishId, Params.Report.OrganizationId, Params.Report.MaxRows];
            if (query.Values.Keys.Any(name => engineParameters.Any(engine => string.Equals(engine.TrimStart('@'), name.TrimStart('@'), StringComparison.OrdinalIgnoreCase))))
            {
                throw new InvalidOperationException(ReportRepositoryMessages.EngineParameterDeclared);
            }

            var parameters = new DynamicParameters();
            foreach (var value in query.Values)
            {
                parameters.Add(value.Key, value.Value);
            }

            string scopeParameter = query.Scope switch
            {
                ReportScope.Diocese => Params.Report.DioceseId,
                ReportScope.Parish => Params.Report.ParishId,
                ReportScope.Organization => Params.Report.OrganizationId,
                _ => throw new ArgumentOutOfRangeException(nameof(query))
            };
            parameters.Add(scopeParameter, query.ScopeId, DbType.Int32);
            parameters.Add(Params.Report.MaxRows, query.MaxRows, DbType.Int32);

            var handler = query.Database switch
            {
                ReportDatabase.Parish => dapperHandler,
                ReportDatabase.EventDonor => edDapperHandler,
                _ => throw new ArgumentOutOfRangeException(nameof(query))
            };
            return [.. await handler.QueryAsync<TRow>(query.Procedure, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods
    }
}
