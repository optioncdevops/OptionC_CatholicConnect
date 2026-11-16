namespace CatholicConnect.Diocese.Infrastructure.Repositories.Program
{
    /// <summary>
    /// Builds the SQL parameters of the Diocese.usp_Program_Manage calls that save a program, so the add and the update share one list (a service project has no private methods).
    /// </summary>
    public static class ProgramParameters
    {
        /// <summary>
        /// Builds the parameters of an insert or an update of a program: the action, the diocese and the editable columns.
        /// </summary>
        /// <param name="input">The values of the program.</param>
        /// <param name="actionId">DefaultNumber.One (insert) or DefaultNumber.Two (update).</param>
        /// <param name="dioceseId">The signed-in user's diocese.</param>
        /// <returns>The parameters, without the audit user and the identifier.</returns>
        public static DynamicParameters ForSave(ProgramBaseDTO input, int actionId, int dioceseId)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ProgramLimits.NameMaxLength);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Common.Vision, input.Vision, DbType.String, size: ProgramLimits.TextMaxLength);
            parameters.Add(Params.Common.Mission, input.Mission, DbType.String, size: ProgramLimits.TextMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: ProgramLimits.TextMaxLength);
            return parameters;
        }
    }
}
