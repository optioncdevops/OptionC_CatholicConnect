namespace CatholicConnect.ParishAcutis.Application.Services.CfrSync
{
    /// <summary>
    /// Implementation of ICfrPayloadService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Builds the CFR bodies of a diocese, a parish and a user from source rows: trims, joins and cuts every value to the CFR limit (each cut named in the note), refuses what CFR
    ///   would refuse and skips a user without the data CFR needs. Pure and stateless: no database, no network, no logging.
    /// </summary>
    public class CfrPayloadService: ICfrPayloadService
    {
        #region GET Methods

        /// <summary>
        /// Builds the body of Dioceses/UpsertDiocese from a diocese row.
        /// </summary>
        /// <remarks>
        /// Purpose: The payload of a diocese.
        /// Request Flow: CfrPushService.PushRowAsync() -> CfrPayloadService.BuildDiocese().
        /// Validation Details: The name must not be blank (Invalid otherwise).
        /// Business Logic: The address is both address lines joined with a comma; the contact person is the administrator; every value is trimmed and cut to the CFR limit, each cut named in the note.
        /// Response Details: Ready with the payload and the notes, or Invalid with the reason.
        /// </remarks>
        /// <param name="row">The diocese row.</param>
        /// <returns>The payload result.</returns>
        public CfrPayloadResult<CfrDioceseUpsertDTO> BuildDiocese(CfrSyncSourceResult row)
        {
            ArgumentNullException.ThrowIfNull(row);
            var result = new CfrPayloadResult<CfrDioceseUpsertDTO>();
            string? name = ConversionHelper.LimitText(row.Name, CfrSyncLimits.CfrNameMaxLength);
            if (name is null)
            {
                result.Status = CfrPayloadStatus.Invalid;
                result.Message = ParishAcutisMessages.CfrSyncDioceseNameMissing;
                return result;
            }

            string? address = ConversionHelper.JoinText(row.AddressLine1, row.AddressLine2, CfrSyncLimits.AddressSeparator);
            (string Label, string? Value, int Max)[] fields =
            [
                (CfrSyncConstants.FieldName, row.Name, CfrSyncLimits.CfrNameMaxLength),
                (CfrSyncConstants.FieldCode, row.Code, CfrSyncLimits.CfrCodeMaxLength),
                (CfrSyncConstants.FieldAddress, address, CfrSyncLimits.CfrDioceseAddressMaxLength),
                (CfrSyncConstants.FieldCity, row.City, CfrSyncLimits.CfrShortTextMaxLength),
                (CfrSyncConstants.FieldState, row.StateName, CfrSyncLimits.CfrShortTextMaxLength),
                (CfrSyncConstants.FieldZip, row.ZipCode, CfrSyncLimits.CfrZipMaxLength),
                (CfrSyncConstants.FieldCountry, row.CountryName, CfrSyncLimits.CfrShortTextMaxLength),
                (CfrSyncConstants.FieldContactEmail, row.Email, CfrSyncLimits.CfrContactMaxLength),
                (CfrSyncConstants.FieldContactPerson, row.ContactPerson, CfrSyncLimits.CfrContactMaxLength),
                (CfrSyncConstants.FieldContactPhone, row.Phone, CfrSyncLimits.CfrPhoneMaxLength),
                (CfrSyncConstants.FieldWebsite, row.Website, CfrSyncLimits.CfrWebsiteMaxLength)
            ];
            var notes = new List<string>();
            foreach (var (label, value, max) in fields)
            {
                if ((value ?? string.Empty).Trim().Length > max)
                {
                    notes.Add(ParishAcutisMessages.CfrSyncValueCut.Replace("{0}", label, StringComparison.Ordinal).Replace("{1}", max.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
                }
            }

            result.Payload = new CfrDioceseUpsertDTO
            {
                ProductDioceseId = row.EntityId,
                DioceseName = name,
                Code = ConversionHelper.LimitText(row.Code, CfrSyncLimits.CfrCodeMaxLength),
                Address = ConversionHelper.LimitText(address, CfrSyncLimits.CfrDioceseAddressMaxLength),
                City = ConversionHelper.LimitText(row.City, CfrSyncLimits.CfrShortTextMaxLength),
                State = ConversionHelper.LimitText(row.StateName, CfrSyncLimits.CfrShortTextMaxLength),
                Zip = ConversionHelper.LimitText(row.ZipCode, CfrSyncLimits.CfrZipMaxLength),
                Country = ConversionHelper.LimitText(row.CountryName, CfrSyncLimits.CfrShortTextMaxLength),
                ContactEmail = ConversionHelper.LimitText(row.Email, CfrSyncLimits.CfrContactMaxLength),
                ContactPerson = ConversionHelper.LimitText(row.ContactPerson, CfrSyncLimits.CfrContactMaxLength),
                ContactPhone = ConversionHelper.LimitText(row.Phone, CfrSyncLimits.CfrPhoneMaxLength),
                Website = ConversionHelper.LimitText(row.Website, CfrSyncLimits.CfrWebsiteMaxLength)
            };
            result.Message = notes.Count == 0 ? null : string.Join(' ', notes);
            return result;
        }

        /// <summary>
        /// Builds the body of Parishes/UpsertParish from a main parish row or a mission parish row.
        /// </summary>
        /// <remarks>
        /// Purpose: The payload of a parish or a mission.
        /// Request Flow: CfrPushService.PushRowAsync() -> CfrPayloadService.BuildParish().
        /// Validation Details: The name must not be blank (Invalid otherwise).
        /// Business Logic: A mission carries the id of its main parish; the address, the vicariate and the other values are trimmed and cut as for a diocese.
        /// Response Details: Ready with the payload and the notes, or Invalid with the reason.
        /// </remarks>
        /// <param name="row">The parish or mission row.</param>
        /// <returns>The payload result.</returns>
        public CfrPayloadResult<CfrParishUpsertDTO> BuildParish(CfrSyncSourceResult row)
        {
            ArgumentNullException.ThrowIfNull(row);
            var result = new CfrPayloadResult<CfrParishUpsertDTO>();
            string? name = ConversionHelper.LimitText(row.Name, CfrSyncLimits.CfrNameMaxLength);
            if (name is null)
            {
                result.Status = CfrPayloadStatus.Invalid;
                result.Message = ParishAcutisMessages.CfrSyncParishNameMissing;
                return result;
            }

            string? address = ConversionHelper.JoinText(row.AddressLine1, row.AddressLine2, CfrSyncLimits.AddressSeparator);
            (string Label, string? Value, int Max)[] fields =
            [
                (CfrSyncConstants.FieldName, row.Name, CfrSyncLimits.CfrNameMaxLength),
                (CfrSyncConstants.FieldVicariate, row.VicariateName, CfrSyncLimits.CfrShortTextMaxLength),
                (CfrSyncConstants.FieldAddress, address, CfrSyncLimits.CfrParishAddressMaxLength),
                (CfrSyncConstants.FieldCity, row.City, CfrSyncLimits.CfrShortTextMaxLength),
                (CfrSyncConstants.FieldState, row.StateName, CfrSyncLimits.CfrShortTextMaxLength),
                (CfrSyncConstants.FieldZip, row.ZipCode, CfrSyncLimits.CfrZipMaxLength),
                (CfrSyncConstants.FieldCountry, row.CountryName, CfrSyncLimits.CfrShortTextMaxLength),
                (CfrSyncConstants.FieldContactEmail, row.Email, CfrSyncLimits.CfrContactMaxLength),
                (CfrSyncConstants.FieldContactPerson, row.ContactPerson, CfrSyncLimits.CfrContactMaxLength),
                (CfrSyncConstants.FieldContactPhone, row.Phone, CfrSyncLimits.CfrPhoneMaxLength),
                (CfrSyncConstants.FieldWebsite, row.Website, CfrSyncLimits.CfrWebsiteMaxLength)
            ];
            var notes = new List<string>();
            foreach (var (label, value, max) in fields)
            {
                if ((value ?? string.Empty).Trim().Length > max)
                {
                    notes.Add(ParishAcutisMessages.CfrSyncValueCut.Replace("{0}", label, StringComparison.Ordinal).Replace("{1}", max.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
                }
            }

            result.Payload = new CfrParishUpsertDTO
            {
                ProductParishId = row.EntityId,
                ProductDioceseId = row.DioceseId,
                ProductMainParishId = row.MainParishId,
                ParishName = name,
                VicariateName = ConversionHelper.LimitText(row.VicariateName, CfrSyncLimits.CfrShortTextMaxLength),
                Address = ConversionHelper.LimitText(address, CfrSyncLimits.CfrParishAddressMaxLength),
                City = ConversionHelper.LimitText(row.City, CfrSyncLimits.CfrShortTextMaxLength),
                State = ConversionHelper.LimitText(row.StateName, CfrSyncLimits.CfrShortTextMaxLength),
                Zip = ConversionHelper.LimitText(row.ZipCode, CfrSyncLimits.CfrZipMaxLength),
                Country = ConversionHelper.LimitText(row.CountryName, CfrSyncLimits.CfrShortTextMaxLength),
                ContactEmail = ConversionHelper.LimitText(row.Email, CfrSyncLimits.CfrContactMaxLength),
                ContactPerson = ConversionHelper.LimitText(row.ContactPerson, CfrSyncLimits.CfrContactMaxLength),
                ContactPhone = ConversionHelper.LimitText(row.Phone, CfrSyncLimits.CfrPhoneMaxLength),
                Website = ConversionHelper.LimitText(row.Website, CfrSyncLimits.CfrWebsiteMaxLength)
            };
            result.Message = notes.Count == 0 ? null : string.Join(' ', notes);
            return result;
        }

        /// <summary>
        /// Builds the body of Users/CreateUser from a user row.
        /// </summary>
        /// <remarks>
        /// Purpose: The payload of a user, with his Catholic Connect password.
        /// Request Flow: CfrPushService.PushRowAsync() -> CfrPayloadService.BuildUser().
        /// Validation Details: A missing e-mail, first name, last name or password skips the row; an e-mail that is not valid, or a password CFR would refuse, makes it Invalid.
        /// Business Logic: The entity type is diocese for a diocese user and parish otherwise, the organisation is the diocese or parish he administers, the external id is his account id and the role is CfrSyncLimits.AdministratorRoleId.
        /// Response Details: Ready with the payload (holding the password; never log it), or Skipped / Invalid with the reason.
        /// </remarks>
        /// <param name="row">The administrator row.</param>
        /// <returns>The payload result.</returns>
        public CfrPayloadResult<CfrUserUpsertDTO> BuildUser(CfrSyncSourceResult row)
        {
            ArgumentNullException.ThrowIfNull(row);
            var result = new CfrPayloadResult<CfrUserUpsertDTO> { Status = CfrPayloadStatus.Skipped };
            string email = (row.Email ?? string.Empty).Trim();
            string? firstName = ConversionHelper.LimitText(row.FirstName, CfrSyncLimits.CfrPersonNameMaxLength);
            string? lastName = ConversionHelper.LimitText(row.LastName, CfrSyncLimits.CfrPersonNameMaxLength);
            if (email.Length == 0)
            {
                result.Message = ParishAcutisMessages.CfrSyncUserEmailMissing;
            }
            else if (firstName is null)
            {
                result.Message = ParishAcutisMessages.CfrSyncUserFirstNameMissing;
            }
            else if (lastName is null)
            {
                result.Message = ParishAcutisMessages.CfrSyncUserLastNameMissing;
            }
            else if (string.IsNullOrEmpty(row.Password))
            {
                result.Message = ParishAcutisMessages.CfrSyncUserPasswordUnavailable;
            }
            else if (email.Length > CfrSyncLimits.CfrEmailMaxLength || !MailAddress.TryCreate(email, out var mailbox) || !string.Equals(mailbox.Address, email, StringComparison.Ordinal))
            {
                result.Status = CfrPayloadStatus.Invalid;
                result.Message = ParishAcutisMessages.CfrSyncEmailInvalid;
            }
            else if (row.Password.Length > CfrSyncLimits.CfrPasswordMaxLength)
            {
                result.Status = CfrPayloadStatus.Invalid;
                result.Message = ParishAcutisMessages.CfrSyncPasswordTooLong;
            }
            else
            {
                result.Status = CfrPayloadStatus.Ready;
                result.Payload = new CfrUserUpsertDTO
                {
                    ExternalUserId = row.EntityId.ToString(CultureInfo.InvariantCulture),
                    EntityType = row.Stage == (int)CfrSyncStage.DioceseUser ? CfrSyncConstants.DioceseEntity : CfrSyncConstants.ParishEntity,
                    ProductOrgId = row.OrgId,
                    Email = email,
                    FirstName = firstName,
                    LastName = lastName,
                    RoleId = CfrSyncLimits.AdministratorRoleId,
                    IsActive = row.IsActive == true,
                    IsLoginDisabled = row.IsLocked == true,
                    Password = row.Password
                };
            }

            return result;
        }

        #endregion GET Methods
    }
}
