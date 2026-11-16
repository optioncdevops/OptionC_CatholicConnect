namespace CatholicConnect.Diocese.Infrastructure.Repositories.Staff
{
    /// <summary>
    /// Builds the SQL parameters the add and the update of a staff member share (Diocese.usp_Staff_Manage ActionIds 1 and 2), so the two repository methods list them once.
    /// </summary>
    public static class StaffParameters
    {
        /// <summary>
        /// Builds the parameters of a save: the action, the diocese, the caller, the account, the roles, the profile, the two addresses and the notes.
        /// </summary>
        /// <param name="input">The values of the staff member.</param>
        /// <param name="actionId">The ActionId of the save (insert or update).</param>
        /// <param name="dioceseId">The signed-in user's diocese.</param>
        /// <param name="callerId">The signed-in user (a caller cannot lock or disable their own account).</param>
        /// <param name="password">The password to store, or null to keep the current one.</param>
        /// <returns>The parameters; the caller adds the identifier, the code and the audit user.</returns>
        public static DynamicParameters ForSave(StaffBaseDTO input, int actionId, int dioceseId, int callerId, string? password)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, actionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            parameters.Add(Params.Common.CallerId, callerId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: StaffLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: StaffLimits.NameMaxLength);
            parameters.Add(Params.Staff.Gender, input.Gender is null ? null : (byte)input.Gender.Value, DbType.Byte);
            parameters.Add(Params.Common.LoginEmail, string.IsNullOrWhiteSpace(input.LoginEmail) ? null : input.LoginEmail, DbType.String, size: StaffLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.IsLocked, input.IsLocked, DbType.Boolean);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Staff.PrimaryRoleId, input.PrimaryRoleId, DbType.Int32);
            parameters.Add(Params.Staff.RoleIds, CommonMethods.SerializeObject(input.RoleIds), DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.Common.MissionParishId, input.MissionParishId, DbType.Int32);
            parameters.Add(Params.Common.PrefixId, input.PrefixId, DbType.Int32);
            parameters.Add(Params.Common.MiddleName, input.MiddleName, DbType.String, size: StaffLimits.MiddleNameMaxLength);
            parameters.Add(Params.Common.BirthDate, input.BirthDate, DbType.Date);
            parameters.Add(Params.Common.BloodGroupId, input.BloodGroupId, DbType.Int32);
            parameters.Add(Params.Common.ContactEmail, input.ContactEmail, DbType.String, size: StaffLimits.EmailMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: StaffLimits.MobileMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: StaffLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: StaffLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: StaffLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: StaffLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.MailingSameAsAddress, input.MailingSameAsAddress, DbType.Boolean);
            parameters.Add(Params.Common.MailingAddressLine1, input.MailingAddressLine1, DbType.String, size: StaffLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingAddressLine2, input.MailingAddressLine2, DbType.String, size: StaffLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingCity, input.MailingCity, DbType.String, size: StaffLimits.CityMaxLength);
            parameters.Add(Params.Common.MailingStateId, input.MailingStateId, DbType.Int32);
            parameters.Add(Params.Common.MailingZipCode, input.MailingZipCode, DbType.String, size: StaffLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.MailingCountryId, input.MailingCountryId, DbType.Int32);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SqlSize.Max);
            return parameters;
        }
    }
}
