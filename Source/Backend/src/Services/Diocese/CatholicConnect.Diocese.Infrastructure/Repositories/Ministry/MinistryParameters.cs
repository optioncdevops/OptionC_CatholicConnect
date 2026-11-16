namespace CatholicConnect.Diocese.Infrastructure.Repositories.Ministry
{
    /// <summary>
    /// Builds the SQL parameters of the Diocese.usp_Ministry_Manage calls that save a body, so the add and the update share one list (a service project has no private methods).
    /// </summary>
    public static class MinistryParameters
    {
        /// <summary>
        /// Builds the parameters of an insert or an update of a body: the action, the diocese, the kind, the base columns and the member list as one JSON array.
        /// </summary>
        /// <param name="kind">The kind of body.</param>
        /// <param name="input">The values of the body and its members.</param>
        /// <param name="actionId">DefaultNumber.One (insert) or DefaultNumber.Two (update).</param>
        /// <param name="dioceseId">The signed-in user's diocese.</param>
        /// <returns>The parameters, without the audit user and the identifier.</returns>
        public static DynamicParameters ForSave(MinistryKind kind, MinistryBaseDTO input, int actionId, int dioceseId)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            parameters.Add(Params.Ministry.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: MinistryLimits.NameMaxLength);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.Vision, input.Vision, DbType.String, size: MinistryLimits.TextMaxLength);
            parameters.Add(Params.Common.Mission, input.Mission, DbType.String, size: MinistryLimits.TextMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: MinistryLimits.TextMaxLength);
            parameters.Add(Params.Ministry.AllowPriestNun, input.AllowPriestNun, DbType.Boolean);
            parameters.Add(Params.Ministry.AllowStaff, input.AllowStaff, DbType.Boolean);
            parameters.Add(Params.Ministry.Members, input.Members is null ? null : CommonMethods.SerializeObject(input.Members), DbType.String);
            return parameters;
        }
    }
}
