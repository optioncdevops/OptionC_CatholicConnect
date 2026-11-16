namespace CatholicConnect.Diocese.Infrastructure.Repositories.Priest
{
    /// <summary>
    /// Builds the SQL parameters the add and the update of a pastor share (Diocese.usp_Person_Manage ActionIds 1 and 2), so the two repository methods list them once.
    /// </summary>
    public static class PriestParameters
    {
        /// <summary>
        /// Builds the parameters of a save: the action, the diocese, the account, the profile, the two addresses, the notes and the three JSON lists.
        /// </summary>
        /// <param name="input">The values of the pastor.</param>
        /// <param name="actionId">The ActionId of the save (insert or update).</param>
        /// <param name="dioceseId">The signed-in user's diocese.</param>
        /// <param name="password">The password to store, or null.</param>
        /// <returns>The parameters; the caller adds the identifier, the role, the parish and the audit user.</returns>
        public static DynamicParameters ForSave(PriestBaseDTO input, int actionId, int dioceseId, string? password)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: PriestLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: PriestLimits.NameMaxLength);
            parameters.Add(Params.Common.LoginEmail, string.IsNullOrWhiteSpace(input.LoginEmail) ? null : input.LoginEmail, DbType.String, size: PriestLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Priest.HasPortalAccess, input.HasPortalAccess, DbType.Boolean);
            parameters.Add(Params.Common.IsLocked, input.IsLocked, DbType.Boolean);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.PrefixId, input.PrefixId, DbType.Int32);
            parameters.Add(Params.Common.MiddleName, input.MiddleName, DbType.String, size: PriestLimits.MiddleNameMaxLength);
            parameters.Add(Params.Common.BirthDate, input.BirthDate, DbType.Date);
            parameters.Add(Params.Common.BloodGroupId, input.BloodGroupId, DbType.Int32);
            parameters.Add(Params.Priest.DesignationId, input.DesignationId, DbType.Int32);
            parameters.Add(Params.Common.ContactEmail, input.ContactEmail, DbType.String, size: PriestLimits.EmailMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: PriestLimits.MobileMaxLength);
            parameters.Add(Params.Priest.Consecrators, input.Consecrators, DbType.String, size: PriestLimits.ConsecratorsMaxLength);
            parameters.Add(Params.Common.MissionParishId, input.MissionParishId, DbType.Int32);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: PriestLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: PriestLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: PriestLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: PriestLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.MailingSameAsAddress, input.MailingSameAsAddress, DbType.Boolean);
            parameters.Add(Params.Common.MailingAddressLine1, input.MailingAddressLine1, DbType.String, size: PriestLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingAddressLine2, input.MailingAddressLine2, DbType.String, size: PriestLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingCity, input.MailingCity, DbType.String, size: PriestLimits.CityMaxLength);
            parameters.Add(Params.Common.MailingStateId, input.MailingStateId, DbType.Int32);
            parameters.Add(Params.Common.MailingZipCode, input.MailingZipCode, DbType.String, size: PriestLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.MailingCountryId, input.MailingCountryId, DbType.Int32);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Priest.Sacrament, input.Sacrament is null ? null : CommonMethods.SerializeObject(input.Sacrament), DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Priest.Education, input.Education is null ? null : CommonMethods.SerializeObject(input.Education), DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Priest.Formation, input.Formation is null ? null : CommonMethods.SerializeObject(input.Formation), DbType.String, size: SqlSize.Max);
            return parameters;
        }
    }
}
