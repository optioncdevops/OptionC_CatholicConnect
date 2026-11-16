namespace CatholicConnect.Diocese.Infrastructure.Repositories.Meeting
{
    /// <summary>
    /// Builds the SQL parameters of the Diocese.usp_Meeting_Manage calls that save a meeting, so the add and the update share one list (a service project has no private methods).
    /// </summary>
    public static class MeetingParameters
    {
        /// <summary>
        /// Builds the parameters of an insert or an update of a meeting: the action, the diocese, the ministry kind, the editable columns and the action items as one JSON array
        /// (or null to leave the saved items as they are).
        /// </summary>
        /// <param name="kind">The kind of ministry.</param>
        /// <param name="input">The values of the meeting.</param>
        /// <param name="actionId">DefaultNumber.One (insert) or DefaultNumber.Two (update).</param>
        /// <param name="dioceseId">The signed-in user's diocese.</param>
        /// <returns>The parameters, without the ministry, the audit user and the identifier.</returns>
        public static DynamicParameters ForSave(MinistryKind kind, MeetingBaseDTO input, int actionId, int dioceseId)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: MeetingLimits.NameMaxLength);
            parameters.Add(Params.Meeting.Venue, input.Venue, DbType.String, size: MeetingLimits.VenueMaxLength);
            parameters.Add(Params.Meeting.Attendees, input.Attendees, DbType.Int16);
            parameters.Add(Params.Common.StartsAt, input.StartsAt, DbType.DateTime2);
            parameters.Add(Params.Meeting.EndsAt, input.EndsAt, DbType.DateTime2);
            parameters.Add(Params.Meeting.Agenda, input.Agenda, DbType.String, size: MeetingLimits.TextMaxLength);
            parameters.Add(Params.Meeting.Proceedings, input.Proceedings, DbType.String, size: MeetingLimits.TextMaxLength);
            parameters.Add(Params.Meeting.Remarks, input.Remarks, DbType.String, size: MeetingLimits.TextMaxLength);
            parameters.Add(Params.Meeting.ActionItems, input.ActionItems is null ? null : CommonMethods.SerializeObject(input.ActionItems), DbType.String);
            return parameters;
        }
    }
}
