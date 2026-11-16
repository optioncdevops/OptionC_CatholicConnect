namespace CatholicConnect.Diocese.Infrastructure.Repositories.CustomReport
{
    /// <summary>
    /// Builds the SQL parameters of the Diocese.usp_CustomReport_Manage calls that save a report, so the add and the update share one list (a service project has no private methods).
    /// </summary>
    public static class CustomReportParameters
    {
        /// <summary>
        /// Builds the parameters of an insert or an update of a custom report: the action, the diocese of the signed-in user, the name, the description and the column ids as a JSON array.
        /// </summary>
        /// <param name="input">The values of the report.</param>
        /// <param name="actionId">DefaultNumber.One (insert) or DefaultNumber.Two (update).</param>
        /// <param name="user">The signed-in user: the diocese.</param>
        /// <returns>The parameters, without the audit user, the type and the identifier.</returns>
        public static DynamicParameters ForSave(CustomReportBaseDTO input, int actionId, UserContextData user)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(user);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, user.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CustomReportLimits.NameMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: CustomReportLimits.DescriptionMaxLength);
            parameters.Add(Params.CustomReport.Columns, CommonMethods.SerializeObject(input.ColumnIds), DbType.String);
            return parameters;
        }
    }
}
