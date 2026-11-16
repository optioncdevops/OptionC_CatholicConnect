namespace CatholicConnect.Diocese.Infrastructure.Repositories.Announcement
{
    /// <summary>
    /// Builds the SQL parameters of the Diocese.usp_Announcement_Manage calls that save an announcement, so the add and the update share one list (a service project has no
    /// private methods).
    /// </summary>
    public static class AnnouncementParameters
    {
        /// <summary>
        /// Builds the parameters of an insert or an update of an announcement: the action, the diocese, the signed-in user and the editable columns.
        /// </summary>
        /// <param name="input">The values of the announcement.</param>
        /// <param name="actionId">DefaultNumber.One (insert) or DefaultNumber.Two (update).</param>
        /// <param name="user">The signed-in user: the diocese and the user id.</param>
        /// <returns>The parameters, without the audit user and the identifier.</returns>
        public static DynamicParameters ForSave(AnnouncementBaseDTO input, int actionId, UserContextData user)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(user);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, user.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CallerId, user.UserId, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: AnnouncementLimits.TitleMaxLength);
            parameters.Add(Params.Announcement.Content, input.Content, DbType.String, size: AnnouncementLimits.ContentMaxLength);
            parameters.Add(Params.Announcement.DateFrom, input.DateFrom, DbType.Date);
            parameters.Add(Params.Announcement.DateTo, input.DateTo, DbType.Date);
            parameters.Add(Params.Announcement.Audiences, CommonMethods.SerializeObject(input.AudienceIds), DbType.String);
            return parameters;
        }
    }
}
