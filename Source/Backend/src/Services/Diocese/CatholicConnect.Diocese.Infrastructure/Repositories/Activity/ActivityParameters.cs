namespace CatholicConnect.Diocese.Infrastructure.Repositories.Activity
{
    /// <summary>
    /// Builds the SQL parameters of the Diocese.usp_Activity_Manage calls that save an activity, so the add and the update share one list (a service project has no private methods).
    /// </summary>
    public static class ActivityParameters
    {
        /// <summary>
        /// Builds the parameters of an insert or an update of an activity: the action, the diocese, the owner kind, the editable columns and the organizers as one JSON array.
        /// </summary>
        /// <param name="kind">The kind of owner.</param>
        /// <param name="input">The values of the activity.</param>
        /// <param name="actionId">DefaultNumber.One (insert) or DefaultNumber.Two (update).</param>
        /// <param name="dioceseId">The signed-in user's diocese.</param>
        /// <returns>The parameters, without the owner, the audit user and the identifier.</returns>
        public static DynamicParameters ForSave(ActivityOwnerKind kind, ActivityBaseDTO input, int actionId, int dioceseId)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: ActivityLimits.TitleMaxLength);
            parameters.Add(Params.Common.StartsAt, input.StartsAt, DbType.DateTime2);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Activity.Objective, input.Objective, DbType.String, size: ActivityLimits.TextMaxLength);
            parameters.Add(Params.Activity.SponsoredBy, input.SponsoredBy, DbType.String, size: ActivityLimits.SponsoredByMaxLength);
            parameters.Add(Params.Activity.ParticipantsMen, input.ParticipantsMen, DbType.Int16);
            parameters.Add(Params.Activity.ParticipantsWomen, input.ParticipantsWomen, DbType.Int16);
            parameters.Add(Params.Activity.ParticipantsChildren, input.ParticipantsChildren, DbType.Int16);
            parameters.Add(Params.Activity.Expenses, input.Expenses, DbType.Decimal, precision: 18, scale: 2);
            parameters.Add(Params.Activity.ResultsAchieved, input.ResultsAchieved, DbType.String, size: ActivityLimits.TextMaxLength);
            parameters.Add(Params.Activity.Organizers, CommonMethods.SerializeObject(input.OrganizerIds), DbType.String);
            return parameters;
        }
    }
}
