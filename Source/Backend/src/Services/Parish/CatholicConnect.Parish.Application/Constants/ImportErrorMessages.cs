namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// The catalog message of each rule an import row can fail (the bits of ErrorFlags, script 075). The texts are those of the staff, family and member forms
    /// wherever the rule is the same, so a row of a file and a form answer alike.
    /// </summary>
    public static class ImportErrorMessages
    {
        /// <summary>The message of each rule of a staff row, in the order of the bits.</summary>
        public static IReadOnlyList<KeyValuePair<StaffImportErrors, string>> Staff { get; } =
        [
            new(StaffImportErrors.CodeRequired, ParishMessages.StaffCodeRequired),
            new(StaffImportErrors.CodeTooLong, ParishMessages.StaffCodeTooLong),
            new(StaffImportErrors.CodeExists, ParishMessages.StaffCodeExists),
            new(StaffImportErrors.FirstNameRequired, ParishMessages.FirstNameRequired),
            new(StaffImportErrors.LastNameRequired, ParishMessages.LastNameRequired),
            new(StaffImportErrors.NameTooLong, ParishMessages.PersonNameTooLong),
            new(StaffImportErrors.PrefixUnknown, ParishMessages.ImportPrefixUnknown),
            new(StaffImportErrors.GenderRequired, ParishMessages.ImportGenderInvalid),
            new(StaffImportErrors.DateOfBirthRequired, ParishMessages.DateOfBirthRequired),
            new(StaffImportErrors.DateOfBirthInvalid, ParishMessages.ImportDateOfBirthInvalid),
            new(StaffImportErrors.DateOfBirthInFuture, ParishMessages.DateOfBirthInFuture),
            new(StaffImportErrors.BloodGroupRequired, ParishMessages.BloodGroupRequired),
            new(StaffImportErrors.BloodGroupUnknown, ParishMessages.ImportBloodGroupUnknown),
            new(StaffImportErrors.MissionParishUnknown, ParishMessages.FamilyMissionParishInvalid),
            new(StaffImportErrors.MobileRequired, ParishMessages.MobileRequired),
            new(StaffImportErrors.MobileInvalid, ParishMessages.MobileInvalid),
            new(StaffImportErrors.EmailInvalid, ParishMessages.ParishEmailInvalid),
            new(StaffImportErrors.AddressRequired, ParishMessages.Address1Required),
            new(StaffImportErrors.AddressTooLong, ParishMessages.AddressTooLong),
            new(StaffImportErrors.CityRequired, ParishMessages.CityRequired),
            new(StaffImportErrors.CityTooLong, ParishMessages.CityTooLong),
            new(StaffImportErrors.CountryRequired, ParishMessages.CountryRequired),
            new(StaffImportErrors.CountryUnknown, ParishMessages.CountryInvalid),
            new(StaffImportErrors.StateRequired, ParishMessages.StateRequired),
            new(StaffImportErrors.StateUnknown, ParishMessages.StateNotInCountry),
            new(StaffImportErrors.ZipRequired, ParishMessages.ZipRequired),
            new(StaffImportErrors.ZipTooLong, ParishMessages.ZipTooLong),
            new(StaffImportErrors.ZipInvalidUnitedStates, ParishMessages.ZipInvalidUnitedStates),
            new(StaffImportErrors.LoginEmailRequired, ParishMessages.ImportLoginEmailRequired),
            new(StaffImportErrors.LoginEmailInvalid, ParishMessages.LoginEmailInvalid),
            new(StaffImportErrors.LoginEmailExists, ParishMessages.LoginEmailExists),
            new(StaffImportErrors.PasswordRequired, ParishMessages.PasswordRequired),
            new(StaffImportErrors.PasswordInvalid, ParishMessages.PasswordInvalid)
        ];

        /// <summary>The message of each rule of a family row, in the order of the bits.</summary>
        public static IReadOnlyList<KeyValuePair<FamilyImportErrors, string>> Family { get; } =
        [
            new(FamilyImportErrors.FamilyRefRequired, ParishMessages.ImportFamilyRefRequired),
            new(FamilyImportErrors.FamilyRefTooLong, ParishMessages.ImportFamilyRefTooLong),
            new(FamilyImportErrors.FamilyRefRepeated, ParishMessages.ImportFamilyRefRepeated),
            new(FamilyImportErrors.CodeRequired, ParishMessages.FamilyCodeRequired),
            new(FamilyImportErrors.CodeTooLong, ParishMessages.FamilyCodeTooLong),
            new(FamilyImportErrors.CodeExists, ParishMessages.FamilyCodeExists),
            new(FamilyImportErrors.NameRequired, ParishMessages.FamilyNameRequired),
            new(FamilyImportErrors.NameTooLong, ParishMessages.FamilyNameTooLong),
            new(FamilyImportErrors.HomePhoneRequired, ParishMessages.HomePhoneRequired),
            new(FamilyImportErrors.HomePhoneInvalid, ParishMessages.HomePhoneInvalid),
            new(FamilyImportErrors.EmailRequired, ParishMessages.ParishEmailRequired),
            new(FamilyImportErrors.EmailInvalid, ParishMessages.ParishEmailInvalid),
            new(FamilyImportErrors.EmailExists, ParishMessages.FamilyEmailExists),
            new(FamilyImportErrors.MissionParishUnknown, ParishMessages.FamilyMissionParishInvalid),
            new(FamilyImportErrors.AddressRequired, ParishMessages.Address1Required),
            new(FamilyImportErrors.AddressTooLong, ParishMessages.ParishAddressTooLong),
            new(FamilyImportErrors.CityRequired, ParishMessages.CityRequired),
            new(FamilyImportErrors.CityTooLong, ParishMessages.ParishCityTooLong),
            new(FamilyImportErrors.CountryRequired, ParishMessages.CountryRequired),
            new(FamilyImportErrors.CountryUnknown, ParishMessages.CountryInvalid),
            new(FamilyImportErrors.StateRequired, ParishMessages.StateRequired),
            new(FamilyImportErrors.StateUnknown, ParishMessages.StateNotInCountry),
            new(FamilyImportErrors.ZipRequired, ParishMessages.ZipRequired),
            new(FamilyImportErrors.ZipTooLong, ParishMessages.ParishZipTooLong),
            new(FamilyImportErrors.ZipInvalidUnitedStates, ParishMessages.ZipInvalidUnitedStates),
            new(FamilyImportErrors.NoMember, ParishMessages.NoMember),
            new(FamilyImportErrors.TooManyMembers, ParishMessages.TooManyMembers),
            new(FamilyImportErrors.MoreThanOneHead, ParishMessages.OneHeadOnly),
            new(FamilyImportErrors.MemberHasError, ParishMessages.ImportMemberHasError)
        ];

        /// <summary>The message of each rule of a member row, in the order of the bits.</summary>
        public static IReadOnlyList<KeyValuePair<MemberImportErrors, string>> Member { get; } =
        [
            new(MemberImportErrors.FamilyRefRequired, ParishMessages.ImportFamilyRefRequired),
            new(MemberImportErrors.FamilyRefUnknown, ParishMessages.ImportFamilyRefUnknown),
            new(MemberImportErrors.CodeRequired, ParishMessages.MemberCodeRequired),
            new(MemberImportErrors.CodeTooLong, ParishMessages.MemberCodeTooLong),
            new(MemberImportErrors.CodeExists, ParishMessages.MemberCodeExists),
            new(MemberImportErrors.YesNoInvalid, ParishMessages.ImportYesNoInvalid),
            new(MemberImportErrors.PrefixUnknown, ParishMessages.ImportPrefixUnknown),
            new(MemberImportErrors.FirstNameRequired, ParishMessages.FirstNameRequired),
            new(MemberImportErrors.LastNameRequired, ParishMessages.LastNameRequired),
            new(MemberImportErrors.NameTooLong, ParishMessages.PersonNameTooLong),
            new(MemberImportErrors.DateOfBirthRequired, ParishMessages.DateOfBirthRequired),
            new(MemberImportErrors.DateOfBirthInvalid, ParishMessages.ImportDateOfBirthInvalid),
            new(MemberImportErrors.DateOfBirthInFuture, ParishMessages.DateOfBirthInFuture),
            new(MemberImportErrors.GenderRequired, ParishMessages.ImportGenderInvalid),
            new(MemberImportErrors.EthnicityRequired, ParishMessages.EthnicityRequired),
            new(MemberImportErrors.EthnicityUnknown, ParishMessages.ImportEthnicityUnknown),
            new(MemberImportErrors.RelationshipRequired, ParishMessages.RelationshipRequired),
            new(MemberImportErrors.RelationshipUnknown, ParishMessages.ImportRelationshipUnknown),
            new(MemberImportErrors.EmailInvalid, ParishMessages.ParishEmailInvalid),
            new(MemberImportErrors.MobileRequired, ParishMessages.MobileRequired),
            new(MemberImportErrors.MobileInvalid, ParishMessages.MobileInvalid),
            new(MemberImportErrors.BloodGroupRequired, ParishMessages.BloodGroupRequired),
            new(MemberImportErrors.BloodGroupUnknown, ParishMessages.ImportBloodGroupUnknown),
            new(MemberImportErrors.MaritalStatusInvalid, ParishMessages.ImportMaritalStatusInvalid),
            new(MemberImportErrors.SignInDataRequired, ParishMessages.SignInDataRequired),
            new(MemberImportErrors.LoginEmailInvalid, ParishMessages.LoginEmailInvalid),
            new(MemberImportErrors.LoginEmailExists, ParishMessages.LoginEmailExists),
            new(MemberImportErrors.PasswordInvalid, ParishMessages.PasswordInvalid),
            new(MemberImportErrors.FamilyHasError, ParishMessages.ImportFamilyHasError),
            new(MemberImportErrors.SignInUnderAge, ParishMessages.SignInUnderAge)
        ];

        /// <summary>
        /// Returns the messages of the rules a row fails, in the order of the map.
        /// </summary>
        /// <typeparam name="TFlags">The flags enum of the row kind.</typeparam>
        /// <param name="flags">The ErrorFlags of the row.</param>
        /// <param name="messages">The map of the row kind (Staff, Family or Member).</param>
        /// <returns>The messages; empty for a row without an error.</returns>
        public static IReadOnlyList<string> Describe<TFlags>(long flags, IReadOnlyList<KeyValuePair<TFlags, string>> messages)
            where TFlags : struct, Enum
        {
            ArgumentNullException.ThrowIfNull(messages);
            return [.. messages.Where(pair => (flags & Convert.ToInt64(pair.Key, CultureInfo.InvariantCulture)) != 0).Select(pair => pair.Value)];
        }

        /// <summary>
        /// Maps an upload the reader refused to its status code and catalog message (a sheet with too many rows names the limit of that sheet).
        /// </summary>
        /// <param name="read">The reader's outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapReadFailure(ExcelReadResult read)
        {
            ArgumentNullException.ThrowIfNull(read);
            return read.Status switch
            {
                ExcelReadStatus.NotAWorkbook => (ErrorCodes.UnprocessableEntity, ParishMessages.ImportFileUnreadable),
                ExcelReadStatus.SheetMissing or ExcelReadStatus.HeaderMismatch => (ErrorCodes.UnprocessableEntity, ParishMessages.ImportTemplateMismatch),
                ExcelReadStatus.TooManyRows => (ErrorCodes.UnprocessableEntity, read.SheetName switch
                {
                    StaffImportTemplate.SheetName => ParishMessages.ImportTooManyStaffRows,
                    FamilyImportTemplate.FamilySheetName => ParishMessages.ImportTooManyFamilyRows,
                    SacramentImportTemplates.BaptismSheet or SacramentImportTemplates.EucharistSheet or SacramentImportTemplates.ConfirmationSheet
                        or SacramentImportTemplates.MatrimonySheet => ParishMessages.ImportTooManySacramentRows,
                    _ => ParishMessages.ImportTooManyMemberRows
                }),
                ExcelReadStatus.Read => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
            };
        }

        /// <summary>
        /// Maps the outcome of a confirm to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapCommit(ImportCommitStatus status)
        {
            return status switch
            {
                ImportCommitStatus.Done => (ErrorCodes.Success, ParishMessages.ImportConfirmed),
                ImportCommitStatus.NotPending => (ErrorCodes.Conflict, ParishMessages.ImportNotPending),
                ImportCommitStatus.NothingValid => (ErrorCodes.UnprocessableEntity, ParishMessages.ImportNothingValid),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
            };
        }
    }
}
