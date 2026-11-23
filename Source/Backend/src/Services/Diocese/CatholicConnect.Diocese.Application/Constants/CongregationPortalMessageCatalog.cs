namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The user-facing messages of the Congregation portal (Religious Congregations RC6): the texts the API answers in StatusMessage and the validator messages. Title Case, ending
    /// with a period (backend-api-standards 0.27).
    /// </summary>
    public static class CongregationPortalMessages
    {
        /// <summary>A Local Superior asks for an action of a Provincial.</summary>
        public const string ProvincialOnly = "Only A Provincial May Perform This Action.";

        /// <summary>The account in the token no longer matches the database (role, congregation, province or house changed): sign in again.</summary>
        public const string SessionOutdated = "Your Access Has Changed. Please Sign In Again.";

        /// <summary>A new reset link was created for a Local Superior.</summary>
        public const string ResetLinkSent = "A Password Reset Link Has Been Sent To The User.";

        /// <summary>A Local Superior was deactivated.</summary>
        public const string UserDeactivated = "User Deactivated Successfully.";

        /// <summary>Another account uses the e-mail.</summary>
        public const string EmailExists = "An Account With This Email Already Exists.";

        /// <summary>The house is not a house of the congregation within the Provincial's province.</summary>
        public const string HouseInvalid = "The House Is Not A House Of Your Congregation In Your Province.";

        /// <summary>The house of a Local Superior is missing.</summary>
        public const string HouseRequired = "House Is Required.";

        /// <summary>The first name is missing.</summary>
        public const string FirstNameRequired = "First Name Is Required.";

        /// <summary>The first name is too long.</summary>
        public const string FirstNameTooLong = "First Name Must Be At Most 100 Characters.";

        /// <summary>The last name is missing.</summary>
        public const string LastNameRequired = "Last Name Is Required.";

        /// <summary>The last name is too long.</summary>
        public const string LastNameTooLong = "Last Name Must Be At Most 100 Characters.";

        /// <summary>The account identifier is missing.</summary>
        public const string UserIdRequired = "User Is Required.";

        /// <summary>The role filter is not 1 or 2.</summary>
        public const string RoleInvalid = "Role Must Be Provincial Or Local Superior.";

        /// <summary>The presence status filter is not 1 or 2.</summary>
        public const string PresenceStatusInvalid = "Status Must Be Present Or Withdrawn.";

        /// <summary>The presence of the house options is not a positive id.</summary>
        public const string PresenceInvalid = "The Diocese Is Not Valid.";

        /// <summary>The text of the start-up failure when JWTSetting:Audience is empty (the Congregation scheme needs its own audience).</summary>
        public const string JwtAudienceMissing = "The JWTSetting:Audience Setting Is Required By The Congregation Portal Of The Diocese API.";

        /// <summary>The member kind is not 1 to 4, or does not match the congregation's type (-6; RC7).</summary>
        public const string MemberKindInvalid = "Select A Member Kind Of Your Congregation: Priest, Brother Or Seminarian For Men, Sister For Women.";

        /// <summary>The e-mail of the person is missing or used by another live religious person (-9; RC7).</summary>
        public const string MemberEmailUsed = "This Email Is Already Used By Another Religious Person.";

        /// <summary>The diocese of the presence has no country, or no designation for religious exists (-8; RC7).</summary>
        public const string DioceseIncomplete = "The Diocese Profile Is Incomplete. Please Ask The Diocese To Set Its Country.";

        /// <summary>The mobile number is longer than the column (RC7).</summary>
        public const string MobileTooLong = "Mobile Number Must Be 20 Characters Or Fewer.";

        /// <summary>The target of a transfer is missing.</summary>
        public const string TransferDioceseRequired = "Diocese Is Required.";

        /// <summary>The target of a transfer is not a present diocese of the congregation in the scope (-5).</summary>
        public const string TransferDioceseInvalid = "The Diocese Is Not A Present Diocese Of Your Congregation In Your Province.";

        /// <summary>A pastor (a diocesan clergy account) cannot be moved by the congregation (-6).</summary>
        public const string TransferPastorNotMovable = "A Diocesan Pastor Cannot Be Transferred By The Congregation.";

        /// <summary>The transfer date is missing (-7, and the validator).</summary>
        public const string TransferDateRequired = "Transfer Date Is Required.";

        /// <summary>The transfer date lies in the future.</summary>
        public const string TransferDateInFuture = "Transfer Date Cannot Be In The Future.";

        /// <summary>The member is already in the target diocese (-8).</summary>
        public const string TransferSamePresence = "The Member Is Already In This Diocese.";

        /// <summary>The note of a transfer is too long.</summary>
        public const string TransferNotesTooLong = "Notes Must Be 1000 Characters Or Fewer.";

        /// <summary>The answer of a transfer.</summary>
        public const string TransferredSuccessfully = "Transferred Successfully.";

        /// <summary>A pastor's formation is kept by the diocese (-5).</summary>
        public const string FormationPastorReadOnly = "The Formation Of A Diocesan Pastor Is Kept By The Diocese.";

        /// <summary>The stage is not an active stage of the congregation's type (-6).</summary>
        public const string FormationStageInvalid = "The Formation Stage Is Not Valid For Your Congregation.";

        /// <summary>The institution of a formation row is missing.</summary>
        public const string InstitutionRequired = "Institution Is Required.";

        /// <summary>The institution of a formation row is too long.</summary>
        public const string InstitutionTooLong = "Institution Must Be 200 Characters Or Fewer.";

        /// <summary>The head of institution of a formation row is missing.</summary>
        public const string HeadOfInstitutionRequired = "Head Of Institution Is Required.";

        /// <summary>The head of institution of a formation row is too long.</summary>
        public const string HeadOfInstitutionTooLong = "Head Of Institution Must Be 50 Characters Or Fewer.";

        /// <summary>The place of a formation row is too long.</summary>
        public const string PlaceTooLong = "Place Must Be 150 Characters Or Fewer.";

        /// <summary>The answer of a saved assignment that waits for the diocese (kinds 3 to 5, RC19).</summary>
        public const string SavedPendingApproval = "Saved Successfully. The Diocese Will Review It.";

        /// <summary>The answer of a parish proposal (RC19).</summary>
        public const string ProposedSuccessfully = "Proposed Successfully. The Diocese Will Review It.";

        /// <summary>The approval filter is not 1 to 3.</summary>
        public const string ApprovalStatusInvalid = "Approval Must Be Pending, Approved Or Declined.";

        /// <summary>The link kind of a proposal is not 1 or 2.</summary>
        public const string LinkKindInvalid = "Select A Valid Link.";

        /// <summary>The parish of a proposal is missing.</summary>
        public const string ParishRequired = "Parish Is Required.";

        /// <summary>The start of a proposal is missing.</summary>
        public const string StartedOnRequired = "Started On Is Required.";
    }

    /// <summary>
    /// The log templates of the Congregation portal (named placeholders; AppLogger).
    /// </summary>
    public static class CongregationPortalLogMessages
    {
        /// <summary>A sign-in failed with an exception.</summary>
        public const string SignInFailed = "Error while signing in to the Congregation portal";

        /// <summary>The profile could not be read.</summary>
        public const string GetProfileFailed = "Error while reading the Congregation portal profile of user {UserId}";

        /// <summary>The password change failed with an exception.</summary>
        public const string ChangePasswordFailed = "Error while changing the Congregation portal password of user {UserId}";

        /// <summary>The forgot-password request failed with an exception.</summary>
        public const string ForgotPasswordFailed = "Error while creating a Congregation portal reset token";

        /// <summary>The reset failed with an exception.</summary>
        public const string ResetPasswordFailed = "Error while resetting a Congregation portal password with a token";

        /// <summary>A reset token was refused (logged without the token).</summary>
        public const string ResetTokenRefused = "A Congregation portal reset token was refused (unknown, used or expired)";

        /// <summary>The reset page address is not configured, so no link can be mailed.</summary>
        public const string ResetUrlMissing = "CongregationPasswordReset:ResetUrl is empty; the Congregation portal link was not mailed";

        /// <summary>The mail with a link was not sent (mail switched off or the send failed).</summary>
        public const string LinkMailNotSent = "The Congregation portal link mail to user {UserId} was not sent";

        /// <summary>The mail with a link threw.</summary>
        public const string LinkMailFailed = "Error while mailing the Congregation portal link to user {UserId}";

        /// <summary>The access check of a portal action failed with an exception.</summary>
        public const string AccessCheckFailed = "Error while checking the Congregation portal access of user {UserId}";

        /// <summary>A portal action was refused by the access check.</summary>
        public const string AccessDenied = "Congregation portal access refused for user {UserId} (portal role {PortalRole}, required {RequiredRole})";

        /// <summary>The token no longer matches the account.</summary>
        public const string SessionOutdated = "The Congregation portal token of user {UserId} no longer matches the account";

        /// <summary>The dashboard could not be read.</summary>
        public const string GetDashboardFailed = "Error while reading the Congregation portal dashboard of user {UserId}";

        /// <summary>The presence list could not be read.</summary>
        public const string GetPresencesFailed = "Error while reading the Congregation portal presences of user {UserId}";

        /// <summary>A presence could not be read.</summary>
        public const string GetPresenceFailed = "Error while reading the Congregation portal presence {Id} for user {UserId}";

        /// <summary>The house options could not be read.</summary>
        public const string GetHouseOptionsFailed = "Error while reading the Congregation portal house options of user {UserId}";

        /// <summary>The user list could not be read.</summary>
        public const string GetUsersFailed = "Error while reading the Congregation portal users of user {UserId}";

        /// <summary>A user could not be read.</summary>
        public const string GetUserFailed = "Error while reading the Congregation portal user {Id} for user {UserId}";

        /// <summary>The invite failed with an exception.</summary>
        public const string SaveUserFailed = "Error while inviting a Local Superior by user {UserId}";

        /// <summary>The update failed with an exception.</summary>
        public const string UpdateUserFailed = "Error while updating the Congregation portal user {Id} by user {UserId}";

        /// <summary>The deactivation failed with an exception.</summary>
        public const string DeactivateUserFailed = "Error while deactivating the Congregation portal user {Id} by user {UserId}";

        /// <summary>The reset link failed with an exception.</summary>
        public const string ResetUserPasswordFailed = "Error while resetting the password of the Congregation portal user {Id} by user {UserId}";

        /// <summary>The summary report could not be read.</summary>
        public const string GetReportSummaryFailed = "Error while reading the Congregation portal summary report of user {UserId}";

        /// <summary>The away members report could not be read.</summary>
        public const string GetReportAwayMembersFailed = "Error while reading the Congregation portal away members report of user {UserId}";

        /// <summary>The assignments ending report could not be read.</summary>
        public const string GetReportAssignmentsEndingFailed = "Error while reading the Congregation portal assignments ending report of user {UserId}";

        /// <summary>A portal list (houses, members, formation, assignments, absences, works, parishes) failed with an exception.</summary>
        public const string GetPortalListFailed = "Error while reading the Congregation portal list {Feature} of user {UserId}";

        /// <summary>A portal get (one house, member, formation, assignment, absence, work, transfer history, options) failed with an exception.</summary>
        public const string GetPortalItemFailed = "Error while reading the Congregation portal {Feature} {Id} for user {UserId}";

        /// <summary>A portal write (save, update, end, return, transfer, propose, delete) failed with an exception.</summary>
        public const string SavePortalItemFailed = "Error while writing the Congregation portal {Feature} {Id} by user {UserId}";
    }

    /// <summary>
    /// The configuration of the Congregation portal's password links: the name of the PasswordResetSetting options instance and of its section
    /// (CongregationPasswordReset:ResetUrl, the reset page of the congregation app). Bound by ServiceExtension; read through IOptionsMonitor&lt;PasswordResetSetting&gt;.Get(Name).
    /// </summary>
    public static class CongregationPasswordResetSetting
    {
        /// <summary>The named options instance and configuration section.</summary>
        public const string Name = "CongregationPasswordReset";
    }
}
