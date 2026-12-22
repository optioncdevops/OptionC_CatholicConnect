namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// ParishAcutis-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// None yet: every outcome of the ParishAcutis service maps to a shared code (409 for a duplicate, 422 for a rule, 403 for a right).
    /// </summary>
    public static class ParishAcutisErrorCodes
    {
        /// <summary>A provider the service calls (MattMoney) did not answer or answered with an unexpected status (HTTP 503).</summary>
        public const int ServiceUnavailable = 503;
    }

    /// <summary>
    /// ParishAcutis-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages.
    /// Title Case, a complete sentence ending with a period (backend-api-standards rule 0.27).
    /// </summary>
    public static class ParishAcutisMessages
    {
        /// <summary>Sign-in refused: the same text for an unknown e-mail and a wrong password, so an e-mail cannot be probed.</summary>
        public const string SignInFailed = "Invalid Email Or Password.";

        /// <summary>Sign-in succeeded.</summary>
        public const string SignedInSuccessfully = "Signed In Successfully.";

        /// <summary>The text of the start-up failure when JWTSetting:Audience is empty or is not the audience of the ParishAcutis API.</summary>
        public const string JwtAudienceMissing = "The JWTSetting:Audience Setting Of The ParishAcutis API Must End With \".ParishAcutis\".";

        /// <summary>The rate limit of the anonymous and password endpoints refused the call (status 429).</summary>
        public const string TooManyRequests = "Too Many Requests. Try Again In A Minute.";

        /// <summary>Only an Acutis Admin may give, change or take away the Acutis Admin role (status 403).</summary>
        public const string AdminRoleRestricted = "Only An Acutis Admin Can Grant, Change Or Remove The Acutis Admin Role.";

        /// <summary>Nobody may change the role of their own account (status 403).</summary>
        public const string OwnRoleChangeForbidden = "You Cannot Change The Role Of Your Own Account.";

        /// <summary>The uploaded liturgy workbook expands to more than the allowed size or has too many parts (status 422).</summary>
        public const string LiturgyImportArchiveTooLarge = "The Workbook Is Too Large When Unpacked Or Has Too Many Parts. Upload A Smaller File.";

        /// <summary>The account is locked.</summary>
        public const string AccountLocked = "Your Account Is Locked. Contact Your Administrator.";

        /// <summary>The account is disabled.</summary>
        public const string AccountDisabled = "Your Account Is Disabled. Contact Your Administrator.";

        /// <summary>The current password given for a change is wrong.</summary>
        public const string CurrentPasswordIncorrect = "The Current Password Is Incorrect.";

        /// <summary>The password was changed.</summary>
        public const string PasswordChanged = "Password Changed Successfully.";

        /// <summary>Validation: e-mail missing.</summary>
        public const string EmailRequired = "Email Is Required.";

        /// <summary>Validation: e-mail not valid.</summary>
        public const string EmailInvalid = "Enter A Valid Email Address.";

        /// <summary>Validation: e-mail too long.</summary>
        public const string EmailTooLong = "Email Is Too Long.";

        /// <summary>Validation: password missing.</summary>
        public const string PasswordRequired = "Password Is Required.";

        /// <summary>Validation: password too long.</summary>
        public const string PasswordTooLong = "Password Is Too Long.";

        /// <summary>Validation: current password missing.</summary>
        public const string CurrentPasswordRequired = "Current Password Is Required.";

        /// <summary>Validation: new password too short.</summary>
        public const string NewPasswordTooShort = "New Password Must Be At Least 8 Characters.";

        /// <summary>Validation: new password does not follow the pattern.</summary>
        public const string NewPasswordWeak = "New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>Validation: confirmation differs from the new password.</summary>
        public const string PasswordsDoNotMatch = "New Password And Confirm Password Do Not Match.";

        /// <summary>Validation: first name missing.</summary>
        public const string FirstNameRequired = "First Name Is Required.";

        /// <summary>Validation: first name too long.</summary>
        public const string FirstNameTooLong = "First Name Is Too Long.";

        /// <summary>Validation: middle name too long.</summary>
        public const string MiddleNameTooLong = "Middle Name Is Too Long.";

        /// <summary>Validation: last name missing.</summary>
        public const string LastNameRequired = "Last Name Is Required.";

        /// <summary>Validation: last name too long.</summary>
        public const string LastNameTooLong = "Last Name Is Too Long.";

        /// <summary>Validation: gender missing or not 0 (male) or 1 (female).</summary>
        public const string GenderRequired = "Gender Is Required.";

        /// <summary>Validation: home phone given but not a valid number.</summary>
        public const string HomePhoneInvalid = "Enter A Valid Home Phone Number With At Least 10 Digits.";

        /// <summary>Validation: mobile number missing.</summary>
        public const string MobileRequired = "Mobile Number Is Required.";

        /// <summary>Validation: mobile number not valid.</summary>
        public const string MobileInvalid = "Enter A Valid Mobile Number With At Least 10 Digits.";

        /// <summary>Validation: work phone missing.</summary>
        public const string WorkPhoneRequired = "Work Phone Is Required.";

        /// <summary>Validation: work phone not valid.</summary>
        public const string WorkPhoneInvalid = "Enter A Valid Work Phone Number With At Least 10 Digits.";

        /// <summary>Validation: address line 1 missing.</summary>
        public const string Address1Required = "Address Line 1 Is Required.";

        /// <summary>Validation: address line 1 too long.</summary>
        public const string Address1TooLong = "Address Line 1 Is Too Long.";

        /// <summary>Validation: address line 2 too long.</summary>
        public const string Address2TooLong = "Address Line 2 Is Too Long.";

        /// <summary>Validation: city missing.</summary>
        public const string CityRequired = "City Is Required.";

        /// <summary>Validation: city too long.</summary>
        public const string CityTooLong = "City Is Too Long.";

        /// <summary>Validation: country missing.</summary>
        public const string CountryRequired = "Country Is Required.";

        /// <summary>Validation: state identifier not valid.</summary>
        public const string StateInvalidValue = "Enter A Valid State.";

        /// <summary>Validation: zip code missing.</summary>
        public const string ZipRequired = "Zip Code Is Required.";

        /// <summary>Validation: zip code too long.</summary>
        public const string ZipTooLong = "Zip Code Is Too Long.";

        /// <summary>Validation: zip code of the United States not 5 digits or ZIP+4.</summary>
        public const string ZipInvalidUnitedStates = "Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.";

        /// <summary>Validation: role missing.</summary>
        public const string RoleRequired = "Role Is Required.";

        /// <summary>Validation: user identifier missing.</summary>
        public const string UserIdRequired = "User Id Is Required.";

        /// <summary>Validation: password of a new user too short.</summary>
        public const string UserPasswordTooShort = "Password Must Be At Least 8 Characters.";

        /// <summary>Validation: password of a new user does not follow the pattern.</summary>
        public const string UserPasswordWeak = "Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>Validation: confirmation differs from the password of a new user.</summary>
        public const string UserPasswordsDoNotMatch = "Password And Confirm Password Do Not Match.";

        /// <summary>Validation: confirmation missing.</summary>
        public const string ConfirmPasswordRequired = "Confirm Password Is Required.";

        /// <summary>Validation: photo larger than 1 MB.</summary>
        public const string PhotoTooLarge = "Photo Must Be 1 MB Or Smaller.";

        /// <summary>Validation: photo is not a PNG or JPEG image.</summary>
        public const string PhotoInvalidType = "Photo Must Be A PNG Or JPEG Image.";

        /// <summary>A user with this e-mail already exists.</summary>
        public const string UserEmailExists = "A User With This Email Already Exists.";

        /// <summary>The role is not an Acutis role.</summary>
        public const string UserRoleInvalid = "The Role Must Be An Acutis Role.";

        /// <summary>The country is unknown or not active.</summary>
        public const string CountryInvalid = "The Selected Country Is Not Valid.";

        /// <summary>The state does not belong to the country.</summary>
        public const string StateNotInCountry = "The Selected State Does Not Belong To The Country.";

        /// <summary>The country has states and none was given.</summary>
        public const string StateRequired = "State Is Required For The Selected Country.";

        /// <summary>The last active Acutis administrator may not be deleted, deactivated or given another role.</summary>
        public const string LastAdministrator = "The Last Active Acutis Administrator Cannot Be Deleted, Deactivated Or Given Another Role.";

        /// <summary>A user may not delete the account he is signed in with.</summary>
        public const string UserSelfDelete = "You Cannot Delete Your Own Account.";

        /// <summary>An administrator activated a user from the user grid.</summary>
        public const string UserActivated = "Activated Successfully.";

        /// <summary>An administrator deactivated a user from the user grid.</summary>
        public const string UserDeactivated = "Deactivated Successfully.";

        /// <summary>A user may not activate or deactivate the account he is signed in with.</summary>
        public const string UserOwnStatusChange = "You Cannot Activate Or Deactivate Your Own Account.";

        /// <summary>An administrator set a new password of another user.</summary>
        public const string UserPasswordChanged = "Password Changed Successfully.";

        /// <summary>A user may not set his own password through the user grid (the profile page asks for the current password).</summary>
        public const string UserOwnPasswordReset = "Change Your Own Password On Your Profile Page.";

        /// <summary>Validation: the new password of the Change Password popup is missing.</summary>
        public const string NewPasswordRequired = "New Password Is Required.";

        /// <summary>Validation: the name of a Data Acquisition row is missing.</summary>
        public const string SupportDataNameRequired = "Name Is Required.";

        /// <summary>Validation: the name of a Data Acquisition row is too long.</summary>
        public const string SupportDataNameTooLong = "Name Is Too Long.";

        /// <summary>Validation: the Data Acquisition node is not 1, 2, 3 or 4.</summary>
        public const string SupportDataNodeInvalid = "Support Data Type Is Invalid.";

        /// <summary>Validation: the identifier of a Data Acquisition row is missing.</summary>
        public const string SupportDataIdRequired = "Id Is Required.";

        /// <summary>Validation: the country of a state is missing.</summary>
        public const string StateCountryRequired = "Country Is Required For A State.";

        /// <summary>A Diocese Role with this name already exists.</summary>
        public const string DioceseRoleExists = "Diocese Role Already Exists.";

        /// <summary>A Parish Role with this name already exists.</summary>
        public const string ParishRoleExists = "Parish Role Already Exists.";

        /// <summary>A Country with this name already exists.</summary>
        public const string CountryExists = "Country Already Exists.";

        /// <summary>A State with this name already exists in the country.</summary>
        public const string StateExists = "State Already Exists In This Country.";

        /// <summary>A system role is read only: it cannot be renamed or deleted.</summary>
        public const string SystemRoleReadOnly = "A System Role Is Read Only And Cannot Be Renamed Or Deleted.";

        /// <summary>The role belongs to another role type than the node it was changed through.</summary>
        public const string RoleOtherType = "This Role Belongs To Another Role Type And Cannot Be Changed Here.";

        /// <summary>A role that users or rights hold cannot be deleted.</summary>
        public const string RoleInUse = "This Role Is In Use And Cannot Be Deleted.";

        /// <summary>A country that states, dioceses, parishes or users refer to cannot be deleted.</summary>
        public const string CountryInUse = "This Country Is In Use And Cannot Be Deleted.";

        /// <summary>A state that dioceses, parishes or users refer to cannot be deleted.</summary>
        public const string StateInUse = "This State Is In Use And Cannot Be Deleted.";

        /// <summary>A state that is in use cannot move to another country.</summary>
        public const string StateCountryLocked = "The Country Of A State That Is In Use Cannot Be Changed.";

        /// <summary>Validation: the diocese code is missing.</summary>
        public const string DioceseCodeRequired = "Diocese Code Is Required.";

        /// <summary>Validation: the diocese code is longer than the column.</summary>
        public const string DioceseCodeTooLong = "Diocese Code Is Too Long.";

        /// <summary>Validation: the diocese name is missing.</summary>
        public const string DioceseNameRequired = "Diocese Name Is Required.";

        /// <summary>Validation: the diocese name is longer than the column.</summary>
        public const string DioceseNameTooLong = "Diocese Name Is Too Long.";

        /// <summary>Validation: the motto is longer than the column.</summary>
        public const string MottoTooLong = "Motto Is Too Long.";

        /// <summary>Validation: the bishop name is longer than the column.</summary>
        public const string BishopNameTooLong = "Bishop Name Is Too Long.";

        /// <summary>Validation: the bishop name of the diocese is missing.</summary>
        public const string BishopNameRequired = "Bishop Name Is Required.";

        /// <summary>Validation: the parish priest name is longer than the column.</summary>
        public const string ParishPriestTooLong = "Parish Priest Name Is Too Long.";

        /// <summary>Validation: the category (Customers Type) is not one of the four categories.</summary>
        public const string CustomersTypeInvalid = "Category Must Be One Of The Listed Categories.";

        /// <summary>Validation: the start date is in the future.</summary>
        public const string StartDateInFuture = "Start Date Cannot Be In The Future.";

        /// <summary>Validation: the establishment date is in the future.</summary>
        public const string EstablishmentDateInFuture = "Establishment Date Cannot Be In The Future.";

        /// <summary>Validation: the establishment date is before the start date.</summary>
        public const string EstablishmentDateBeforeStart = "Establishment Date Must Be On Or After The Start Date.";

        /// <summary>Validation: the diocese e-mail is missing.</summary>
        public const string DioceseEmailRequired = "Diocese Email Is Required.";

        /// <summary>Validation: the diocese e-mail is longer than the column.</summary>
        public const string DioceseEmailTooLong = "Diocese Email Is Too Long.";

        /// <summary>Validation: the diocese e-mail is not valid.</summary>
        public const string DioceseEmailInvalid = "Enter A Valid Diocese Email Address.";

        /// <summary>Validation: the landline number is given but not valid.</summary>
        public const string PhoneInvalid = "Enter A Valid Phone Number With At Least 10 Digits.";

        /// <summary>Validation: the fax number is not digits only or too long.</summary>
        public const string FaxInvalid = "Fax Must Contain Digits Only And At Most 15 Characters.";

        /// <summary>Validation: the website is not a valid http or https address or too long.</summary>
        public const string WebsiteInvalid = "Enter A Valid Website Address Starting With Http Or Https.";

        /// <summary>Validation: the diocese identifier is missing.</summary>
        public const string DioceseIdRequired = "Diocese Id Is Required.";

        /// <summary>Validation: the logo is larger than 1 MB.</summary>
        public const string LogoTooLarge = "Logo Must Be 1 MB Or Smaller.";

        /// <summary>Validation: the logo is not a PNG or JPEG image.</summary>
        public const string LogoInvalidType = "Logo Must Be A PNG Or JPEG Image.";

        /// <summary>A diocese with this code already exists.</summary>
        public const string DioceseCodeExists = "A Diocese With This Code Already Exists.";

        /// <summary>A diocese with this name already exists.</summary>
        public const string DioceseNameExists = "A Diocese With This Name Already Exists.";

        /// <summary>A diocese with parishes, vicariates or other users cannot be deleted.</summary>
        public const string DioceseInUse = "This Diocese Cannot Be Deleted Because It Still Has Parishes, Deaneries, Mission Parishes Or Users.";

        /// <summary>Validation: the parish code is missing.</summary>
        public const string ParishCodeRequired = "Parish Code Is Required.";

        /// <summary>Validation: the parish code is longer than the column.</summary>
        public const string ParishCodeTooLong = "Parish Code Is Too Long.";

        /// <summary>Validation: the parish name is missing.</summary>
        public const string ParishNameRequired = "Parish Name Is Required.";

        /// <summary>Validation: the parish name is longer than the column.</summary>
        public const string ParishNameTooLong = "Parish Name Is Too Long.";

        /// <summary>Validation: the patron is missing.</summary>
        public const string PatronRequired = "Patron Is Required.";

        /// <summary>Validation: the patron is longer than the column.</summary>
        public const string PatronTooLong = "Patron Is Too Long.";

        /// <summary>Validation: the diocese of a new parish is missing.</summary>
        public const string ParishDioceseRequired = "Diocese Is Required.";

        /// <summary>Validation: the parish e-mail is missing.</summary>
        public const string ParishEmailRequired = "Parish Email Is Required.";

        /// <summary>Validation: the parish e-mail is longer than the column.</summary>
        public const string ParishEmailTooLong = "Parish Email Is Too Long.";

        /// <summary>Validation: the parish e-mail is not valid.</summary>
        public const string ParishEmailInvalid = "Enter A Valid Parish Email Address.";

        /// <summary>Validation: the parish identifier is missing.</summary>
        public const string ParishIdRequired = "Parish Id Is Required.";

        /// <summary>Validation: the parish priest, a pastor or a clergy identifier is not valid.</summary>
        public const string ParishPersonInvalidValue = "Enter A Valid Parish Priest, Pastor Or Clergy Selection.";

        /// <summary>Validation: a person is chosen twice among the parish priest, the pastors, the associate pastors and the assistant pastors.</summary>
        public const string ParishClergyDuplicate = "A Person Can Hold Only One Place In The Parish Priest, Pastors And Clergy Selection.";

        /// <summary>Validation: the parish priest is also chosen as one of the pastors (script 616).</summary>
        public const string ParishPriestAlsoPastor = "The Parish Priest Cannot Also Be One Of The Pastors.";

        /// <summary>A parish with this code already exists in the diocese.</summary>
        public const string ParishCodeExists = "A Parish Or Mission Parish With This Code Already Exists In The Diocese.";

        /// <summary>A parish with this e-mail already exists.</summary>
        public const string ParishEmailExists = "A Parish Or Mission Parish With This Email Already Exists.";

        /// <summary>The selected diocese does not exist.</summary>
        public const string ParishDioceseInvalid = "The Selected Diocese Is Not Valid.";

        /// <summary>The parish priest, a pastor or a clergy selection is not valid for the diocese, is not free, or a person is in two lists.</summary>
        public const string ParishClergyInvalid = "The Selected Parish Priest, Pastors, Associate Pastors Or Assistant Pastors Are Not Valid For This Diocese.";

        /// <summary>A parish with mission parishes cannot be deleted.</summary>
        public const string ParishHasMissionParishes = "This Parish Has Mission Parishes And Cannot Be Deleted.";

        /// <summary>A parish with a pastor or clergy cannot be deleted.</summary>
        public const string ParishHasClergy = "This Parish Has A Pastor Or Clergy And Cannot Be Deleted.";

        /// <summary>A parish with accounts other than its administrator cannot be deleted.</summary>
        public const string ParishHasUsers = "This Parish Still Has Users Other Than Its Administrator And Cannot Be Deleted.";

        /// <summary>A parish that still has families or members cannot be deleted.</summary>
        public const string ParishHasRecords = "This Parish Still Has Families Or Members And Cannot Be Deleted.";

        /// <summary>A parish that owns or houses an institution of the register cannot be deleted.</summary>
        public const string ParishHasInstitutions = "This Parish Has Institutions And Cannot Be Deleted.";

        /// <summary>The new password given for a change equals the current password.</summary>
        public const string NewPasswordSameAsCurrent = "The New Password Must Be Different From The Current Password.";

        /// <summary>Validation: the User Rights portal is not 1 (Acutis), 2 (Diocese) or 3 (Parish).</summary>
        public const string RightPortalInvalid = "Portal Must Be Acutis, Diocese Or Parish.";

        /// <summary>Validation: a right has no valid feature.</summary>
        public const string RightFeatureRequired = "Feature Is Required.";

        /// <summary>Validation: a right has an access right other than 0, 1 or 2; also the refusal of the procedure.</summary>
        public const string RightAccessInvalid = "Access Right Must Be Deny, Read Only Or Read/Write.";

        /// <summary>Validation: a save carries no right.</summary>
        public const string RightsRequired = "At Least One Right Is Required.";

        /// <summary>Validation: a save carries more rights than the limit.</summary>
        public const string RightsTooMany = "A Save Can Carry At Most 200 Rights.";

        /// <summary>Validation: a feature appears twice in one save.</summary>
        public const string RightsDuplicate = "A Feature Can Appear Only Once.";

        /// <summary>Validation: an entry of the rights list is empty.</summary>
        public const string RightsItemMissing = "Every Right Needs A Feature And An Access Right.";

        /// <summary>The role does not belong to the portal (or the diocese) of the User Rights screen.</summary>
        public const string RightRoleInvalid = "The Selected Role Does Not Belong To This Portal.";

        /// <summary>A feature of a save is not a page of the portal (unknown, inactive, a header or a group).</summary>
        public const string RightFeatureInvalid = "One Or More Features Are Not Valid For This Portal.";

        /// <summary>A save would take away the signed-in user's own access to User Rights.</summary>
        public const string RightOwnAccess = "You Cannot Remove Your Own Access To User Rights.";

        /// <summary>A save would lower the Acutis Admin role below Read/Write on User Rights.</summary>
        public const string RightAdminFloor = "The Acutis Admin Role Must Keep Read/Write Access To User Rights.";

        /// <summary>A save would lower the Admin role below Read/Write on the User Rights page of a parish.</summary>
        public const string RightParishAdminFloor = "The Admin Role Must Keep Read/Write Access To User Rights In Every Parish.";

        /// <summary>Validation: the date of a reading is missing.</summary>
        public const string ReadingDateRequired = "Date Is Required.";

        /// <summary>Validation: the date of a reading is outside the years 1900 to 2100.</summary>
        public const string ReadingDateOutOfRange = "Date Must Be Between The Years 1900 And 2100.";

        /// <summary>Validation: the title of a reading is missing.</summary>
        public const string ReadingTitleRequired = "Title Is Required.";

        /// <summary>Validation: the title of a reading is longer than 500 characters.</summary>
        public const string ReadingTitleTooLong = "Title Must Be At Most 500 Characters.";

        /// <summary>Validation: the first reading is missing.</summary>
        public const string ReadingFirstReadingRequired = "First Reading Is Required.";

        /// <summary>Validation: the first reading is longer than 20,000 characters.</summary>
        public const string ReadingFirstReadingTooLong = "First Reading Must Be At Most 20,000 Characters.";

        /// <summary>Validation: the psalms are longer than 20,000 characters.</summary>
        public const string ReadingPsalmsTooLong = "Psalms Must Be At Most 20,000 Characters.";

        /// <summary>Validation: the second reading is longer than 20,000 characters.</summary>
        public const string ReadingSecondReadingTooLong = "Second Reading Must Be At Most 20,000 Characters.";

        /// <summary>Validation: the alleluia is missing.</summary>
        public const string ReadingAlleluiaRequired = "Alleluia Is Required.";

        /// <summary>Validation: the alleluia is longer than 20,000 characters.</summary>
        public const string ReadingAlleluiaTooLong = "Alleluia Must Be At Most 20,000 Characters.";

        /// <summary>Validation: the gospel is missing.</summary>
        public const string ReadingGospelRequired = "Gospel Is Required.";

        /// <summary>Validation: the gospel is longer than 20,000 characters.</summary>
        public const string ReadingGospelTooLong = "Gospel Must Be At Most 20,000 Characters.";

        /// <summary>Validation: the day of special is longer than 20,000 characters.</summary>
        public const string ReadingDayOfSpecialTooLong = "Day Of Special Must Be At Most 20,000 Characters.";

        /// <summary>Validation: the notes are longer than 20,000 characters.</summary>
        public const string ReadingNotesTooLong = "Notes Must Be At Most 20,000 Characters.";

        /// <summary>Validation: the identifier of the reading to change is missing.</summary>
        public const string ReadingIdRequired = "Reading Id Is Required.";

        /// <summary>Validation: the first date of a calendar window is missing.</summary>
        public const string ReadingFromRequired = "From Date Is Required.";

        /// <summary>Validation: the last date of a calendar window is missing.</summary>
        public const string ReadingToRequired = "To Date Is Required.";

        /// <summary>Validation: the first date of a window or range is outside the years 1900 to 2100.</summary>
        public const string ReadingFromOutOfRange = "From Date Must Be Between The Years 1900 And 2100.";

        /// <summary>Validation: the last date of a window or range is outside the years 1900 to 2100.</summary>
        public const string ReadingToOutOfRange = "To Date Must Be Between The Years 1900 And 2100.";

        /// <summary>Validation: the last date of a window or range is before the first date.</summary>
        public const string ReadingRangeInvalid = "To Date Must Not Be Before From Date.";

        /// <summary>Validation: a calendar window covers more than 62 days.</summary>
        public const string ReadingWindowTooLong = "The Calendar Window Can Cover At Most 62 Days.";

        /// <summary>A reading that is not deleted already exists for the date of a save.</summary>
        public const string ReadingDateExists = "A Reading Already Exists For This Date.";

        /// <summary>Import: no file was sent.</summary>
        public const string ImportFileRequired = "File Is Required.";

        /// <summary>Import: the file has no content.</summary>
        public const string ImportFileEmpty = "File Is Empty.";

        /// <summary>Import: the file is larger than 2 MB.</summary>
        public const string ImportFileTooLarge = "File Must Be At Most 2 MB.";

        /// <summary>Import: the file is not an .xlsx workbook (wrong extension or not a zip package).</summary>
        public const string ImportFileType = "File Must Be An Excel Workbook (.xlsx).";

        /// <summary>Import: the file is a zip package but not a readable Excel workbook.</summary>
        public const string ImportFileInvalid = "File Is Not A Valid Excel Workbook.";

        /// <summary>Import: a heading of the first worksheet is not the one of the template. {0} is the column letter, {1} the expected heading.</summary>
        public static readonly System.Text.CompositeFormat ImportHeadingWrong = System.Text.CompositeFormat.Parse("Heading Of Column {0} Must Be {1}.");

        /// <summary>Import: the first worksheet has a heading row but no reading.</summary>
        public const string ImportNoRows = "The File Has No Data Rows.";

        /// <summary>Import: the file has more than 1,000 readings, or a worksheet too large to read.</summary>
        public const string ImportTooManyRows = "The File Has More Than 1,000 Rows.";

        /// <summary>Import: the date cell is not an Excel date and not text in the format yyyy-MM-dd.</summary>
        public const string ImportDateInvalid = "Date Must Be A Valid Date In The Format yyyy-MM-dd.";

        /// <summary>Import: the date is already used by an earlier row of the file. {0} is that row number.</summary>
        public static readonly System.Text.CompositeFormat ImportDateRepeated = System.Text.CompositeFormat.Parse("Date Is Already Used In Row {0} Of This File.");

        /// <summary>Import: closing note of an error list that was cut at 200 entries.</summary>
        public const string ImportErrorsCapped = "Only The First 200 Errors Are Listed.";

        /// <summary>Import: the file has errors, so nothing was saved (422).</summary>
        public const string ImportHasErrors = "The File Has Errors. Nothing Was Saved.";

        /// <summary>Import: the file was checked and has no error.</summary>
        public const string ImportValidated = "Data Validated Successfully.";

        /// <summary>Import: the file was checked and has errors (the counts and the list are in the answer).</summary>
        public const string ImportValidatedWithErrors = "Data Validated With Errors.";

        /// <summary>Import: every row was saved.</summary>
        public const string ImportSaved = "Imported Successfully.";

        /// <summary>Forgot password: the one answer to every request, whether or not the e-mail belongs to an account (so the answer never says which e-mails exist).</summary>
        public const string ForgotPasswordNeutral = "If The E-Mail Belongs To An Account, A Reset Link Has Been Sent.";

        /// <summary>Reset password: the one refusal for an unknown, used or expired token.</summary>
        public const string ResetLinkInvalid = "The Reset Link Is Invalid Or Has Expired.";

        /// <summary>Reset password: the token is still usable.</summary>
        public const string ResetLinkValid = "The Reset Link Is Valid.";

        /// <summary>Reset password: the new password was saved.</summary>
        public const string PasswordResetSuccessful = "Password Reset Successfully.";

        /// <summary>Sign in as: the transfer was created.</summary>
        public const string LoginTransferCreated = "Transfer Created Successfully.";

        /// <summary>Sign in as: the diocese is closed.</summary>
        public const string LoginTransferDioceseClosed = "A Closed Diocese Cannot Be Signed In To.";

        /// <summary>Sign in as: the diocese or parish has no administrator account.</summary>
        public const string LoginTransferNoAdministrator = "There Is No Administrator Account To Sign In As.";

        /// <summary>Sign in as: the administrator account cannot sign in now.</summary>
        public const string LoginTransferAdministratorBlocked = "The Administrator Account Cannot Sign In Now.";

        /// <summary>Sign in as a chosen user: the account is inactive, locked or has no access to the portal.</summary>
        public const string LoginTransferUserBlocked = "This User Account Cannot Sign In Now.";

        /// <summary>Reset password: the token is missing.</summary>
        public const string ResetTokenRequired = "Reset Token Is Required.";

        /// <summary>Reset password: the token is longer than any real token.</summary>
        public const string ResetTokenTooLong = "Reset Token Is Too Long.";

        /// <summary>Congregation form: the type is not Men or Women.</summary>
        public const string CongregationTypeRequired = "Type Is Required.";

        /// <summary>Congregation list and options: a type filter other than Men or Women.</summary>
        public const string CongregationTypeInvalid = "Enter A Valid Type.";

        /// <summary>Congregation form: the name is missing.</summary>
        public const string CongregationNameRequired = "Congregation Name Is Required.";

        /// <summary>Congregation form: the name is longer than the column.</summary>
        public const string CongregationNameTooLong = "Congregation Name Must Be At Most 250 Characters.";

        /// <summary>Congregation form: the abbreviation is longer than the column.</summary>
        public const string AbbreviationTooLong = "Abbreviation Must Be At Most 20 Characters.";

        /// <summary>Congregation form: the canonical right is not Pontifical or Diocesan.</summary>
        public const string CanonicalRightRequired = "Canonical Right Is Required.";

        /// <summary>Congregation list: a right filter other than Pontifical or Diocesan.</summary>
        public const string CanonicalRightInvalid = "Enter A Valid Canonical Right.";

        /// <summary>Congregation form: the form is not Religious Institute or Society Of Apostolic Life.</summary>
        public const string InstituteFormRequired = "Form Is Required.";

        /// <summary>Congregation form: a men's congregation without Clerical or Lay.</summary>
        public const string IsClericalRequired = "Clerical Or Lay Is Required For A Men's Congregation.";

        /// <summary>Congregation form: Clerical or Lay given for a women's congregation.</summary>
        public const string IsClericalNotForWomen = "Clerical Or Lay Applies Only To A Men's Congregation.";

        /// <summary>Congregation form: diocesan right without a home diocese.</summary>
        public const string HomeDioceseRequired = "Home Diocese Is Required For A Congregation Of Diocesan Right.";

        /// <summary>Congregation form: the founder is longer than the column.</summary>
        public const string FounderTooLong = "Founder Must Be At Most 150 Characters.";

        /// <summary>Congregation form: the place of foundation is longer than the column.</summary>
        public const string FoundedPlaceTooLong = "Founded Place Must Be At Most 150 Characters.";

        /// <summary>Congregation form: the founding year is before 1000 or after the current year.</summary>
        public const string FoundedYearInvalid = "Founded Year Must Be Between 1000 And The Current Year.";

        /// <summary>Congregation form: the charism is longer than the column.</summary>
        public const string CharismTooLong = "Charism Must Be At Most 1000 Characters.";

        /// <summary>Congregation form: the feast day is longer than the column.</summary>
        public const string FeastDayTooLong = "Feast Day Must Be At Most 100 Characters.";

        /// <summary>Congregation form: the generalate address is longer than the column.</summary>
        public const string GeneralateAddressTooLong = "Generalate Address Must Be At Most 255 Characters.";

        /// <summary>Congregation form: the generalate city is longer than the column.</summary>
        public const string GeneralateCityTooLong = "Generalate City Must Be At Most 100 Characters.";

        /// <summary>A country identifier that is not positive.</summary>
        public const string CountryInvalidValue = "Enter A Valid Country.";

        /// <summary>A congregation identifier that is not positive.</summary>
        public const string CongregationIdRequired = "Congregation Id Is Required.";

        /// <summary>Logo upload without a file.</summary>
        public const string LogoRequired = "Logo Is Required.";

        /// <summary>Province form: the name is missing.</summary>
        public const string ProvinceNameRequired = "Province Name Is Required.";

        /// <summary>Province form: the name is longer than the column.</summary>
        public const string ProvinceNameTooLong = "Province Name Must Be At Most 150 Characters.";

        /// <summary>Province form: the provincial superior is longer than the column.</summary>
        public const string ProvincialSuperiorTooLong = "Provincial Superior Must Be At Most 150 Characters.";

        /// <summary>A province identifier that is not positive.</summary>
        public const string ProvinceIdRequired = "Province Id Is Required.";

        /// <summary>A request identifier that is not positive.</summary>
        public const string RequestIdRequired = "Request Id Is Required.";

        /// <summary>Request list: a status filter outside 1 to 4.</summary>
        public const string RequestStatusInvalid = "Enter A Valid Status.";

        /// <summary>Reject: the note is missing.</summary>
        public const string ReviewNoteRequired = "A Note Is Required To Reject A Request.";

        /// <summary>Reject: the note is longer than the column.</summary>
        public const string ReviewNoteTooLong = "Note Must Be At Most 500 Characters.";

        /// <summary>A congregation of the same type and name exists in the master.</summary>
        public const string CongregationNameExists = "A Congregation With This Name Already Exists.";

        /// <summary>The home diocese does not exist or is deleted.</summary>
        public const string HomeDioceseInvalid = "The Selected Home Diocese Is Not Valid.";

        /// <summary>The type of a congregation present in a diocese, or with portal users (their role follows the type), cannot change (script 480).</summary>
        public const string CongregationTypeLocked = "The Type Cannot Change While The Congregation Is Present In A Diocese Or Has Portal Users.";

        /// <summary>A congregation a diocese, a province or an active portal user uses cannot be deleted (script 480).</summary>
        public const string CongregationInUse = "This Congregation Cannot Be Deleted Because It Still Has Dioceses, Provinces Or Active Portal Users.";

        /// <summary>The congregation of a new province does not exist.</summary>
        public const string CongregationNotFound = "The Selected Congregation Does Not Exist.";

        /// <summary>A province of the congregation has the same name.</summary>
        public const string ProvinceNameExists = "A Province With This Name Already Exists In This Congregation.";

        /// <summary>A province a diocese or an active portal user uses cannot be deleted (script 481).</summary>
        public const string ProvinceInUse = "This Province Cannot Be Deleted Because It Still Has Dioceses Or Active Portal Users.";

        /// <summary>A request was approved.</summary>
        public const string RequestApproved = "Request Approved Successfully.";

        /// <summary>A request was rejected.</summary>
        public const string RequestRejected = "Request Rejected Successfully.";

        /// <summary>A request is no longer pending (approved, rejected or withdrawn meanwhile).</summary>
        public const string RequestNotPending = "This Request Is No Longer Pending.";

        /// <summary>Link To Existing: the congregation is of the other type.</summary>
        public const string RequestTypeMismatch = "The Selected Congregation Is Of The Other Type.";

        /// <summary>Link To Existing: the congregation does not exist or is inactive.</summary>
        public const string RequestCongregationNotValid = "The Selected Congregation Does Not Exist Or Is Inactive.";

        /// <summary>Approve As New: a congregation of that type and name exists.</summary>
        public const string RequestNameExists = "A Congregation With This Name Already Exists. Link The Request To It.";

        /// <summary>CFR sync: the CfrSync settings (base URL, client id or client secret) are not set, so nothing can be sent.</summary>
        public const string CfrSyncNotConfigured = "CFR Sync Is Not Configured. Contact Your Administrator.";

        /// <summary>CFR sync: one batch was processed.</summary>
        public const string CfrSyncBatchCompleted = "CFR Sync Batch Completed.";

        /// <summary>CFR sync: a dry run was processed (nothing was sent, nothing was recorded).</summary>
        public const string CfrSyncPreviewCompleted = "CFR Sync Preview Completed. Nothing Was Sent.";

        /// <summary>CFR sync: one entity was pushed again.</summary>
        public const string CfrSyncRetryCompleted = "CFR Sync Retry Completed.";

        /// <summary>CFR sync validation: the scope is not one of All, Diocese, Parish or FailedOnly.</summary>
        public const string CfrSyncScopeInvalid = "Scope Is Not Valid.";

        /// <summary>CFR sync validation: the scope Diocese or Parish needs the diocese or parish.</summary>
        public const string CfrSyncEntityRequired = "Entity Id Is Required For This Scope.";

        /// <summary>CFR sync validation: an entity id is not a positive whole number.</summary>
        public const string CfrSyncEntityIdInvalid = "Entity Id Must Be A Positive Number.";

        /// <summary>CFR sync validation: the cursor is not the text of a previous answer.</summary>
        public const string CfrSyncCursorInvalid = "Cursor Is Not Valid.";

        /// <summary>CFR sync validation: the run id is an empty identifier.</summary>
        public const string CfrSyncRunIdInvalid = "Run Id Is Not Valid.";

        /// <summary>CFR sync validation: the entity type is not Diocese, Parish, Mission or User.</summary>
        public const string CfrSyncEntityTypeInvalid = "Entity Type Is Not Valid.";

        /// <summary>CFR sync validation: the status is not Synced, Failed, Skipped or NotSynced.</summary>
        public const string CfrSyncStatusInvalid = "Status Is Not Valid.";

        /// <summary>CFR sync row: a diocese has no name, so CFR would refuse it.</summary>
        public const string CfrSyncDioceseNameMissing = "Diocese Name Is Missing.";

        /// <summary>CFR sync row: a parish has no name, so CFR would refuse it.</summary>
        public const string CfrSyncParishNameMissing = "Parish Name Is Missing.";

        /// <summary>CFR sync row: the e-mail of an administrator is not a valid address.</summary>
        public const string CfrSyncEmailInvalid = "Email Is Not Valid.";

        /// <summary>CFR sync row: the password of an administrator is longer than CFR accepts.</summary>
        public const string CfrSyncPasswordTooLong = "Password Is Too Long For CFR.";

        /// <summary>CFR sync row skipped: the administrator has no e-mail.</summary>
        public const string CfrSyncUserEmailMissing = "Skipped: Email Is Missing.";

        /// <summary>CFR sync row skipped: the administrator has no first name.</summary>
        public const string CfrSyncUserFirstNameMissing = "Skipped: First Name Is Missing.";

        /// <summary>CFR sync row skipped: the administrator has no last name (CFR refuses a user without one).</summary>
        public const string CfrSyncUserLastNameMissing = "Skipped: Last Name Is Missing.";

        /// <summary>CFR sync row skipped: the password of the administrator could not be read (CFR would send a generated password by e-mail instead).</summary>
        public const string CfrSyncUserPasswordUnavailable = "Skipped: Password Could Not Be Read.";

        /// <summary>CFR sync row skipped: the diocese of a user is not enabled in CFR (its latest push did not succeed).</summary>
        public const string CfrSyncDioceseNotEnabled = "Skipped: Diocese Is Not Enabled. Enable The Diocese First.";

        /// <summary>CFR sync row skipped: the parish or mission of a user is not enabled in CFR (its latest push did not succeed).</summary>
        public const string CfrSyncParishNotEnabled = "Skipped: Parish Is Not Enabled. Enable The Parish First.";

        /// <summary>CFR sync row skipped: the diocese of the row was not synced.</summary>
        public const string CfrSyncDioceseNotSynced = "Skipped: Diocese Not Synced.";

        /// <summary>CFR sync row skipped: the batch deadline passed before the row was started.</summary>
        public const string CfrSyncTimeLimitReached = "Skipped: Time Limit Reached, Run Again To Continue.";

        /// <summary>CFR sync row skipped: the main parish of a mission was not synced.</summary>
        public const string CfrSyncMainParishNotSynced = "Skipped: Main Parish Not Synced.";

        /// <summary>CFR sync row skipped: the parish of an administrator was not synced.</summary>
        public const string CfrSyncParishNotSynced = "Skipped: Parish Not Synced.";

        /// <summary>CFR sync row note: a value was longer than CFR accepts and was cut. {0} is the field, {1} the limit.</summary>
        public const string CfrSyncValueCut = "{0} Cut To {1} Characters.";

        /// <summary>CFR sync row: CFR refused the request. {0} is the HTTP status, {1} the start of its answer.</summary>
        public const string CfrSyncHttpFailed = "CFR Answered With Status {0}. {1}";

        /// <summary>CFR sync row: the request could not be made (CFR could not be reached, or the sign-in failed).</summary>
        public const string CfrSyncRequestFailed = "The Request To CFR Failed.";

        /// <summary>CFR sync row: CFR asked for the diocese first and the diocese could not be synced.</summary>
        public const string CfrSyncDioceseFirstFailed = "The Diocese Could Not Be Synced First.";

        /// <summary>CFR sync queue: one parish was queued.</summary>
        public const string CfrSyncQueued = "Queued For CFR Sync.";

        /// <summary>CFR sync queue: the parishes that were never synced were queued.</summary>
        public const string CfrSyncPendingQueued = "Pending Parishes Queued For CFR Sync.";

        /// <summary>CFR sync queue: a given-up row is waiting again.</summary>
        public const string CfrSyncQueueRetried = "Queued Again For CFR Sync.";

        /// <summary>CFR sync queue: only a row that was given up can be queued again.</summary>
        public const string CfrSyncQueueNotRetryable = "Only A Failed Row Can Be Queued Again.";

        /// <summary>CFR sync queue: the status filter is not Waiting or Given Up.</summary>
        public const string CfrSyncQueueStatusInvalid = "Status Is Not Valid.";

        /// <summary>CFR sync queue: the parish id is not a positive whole number.</summary>
        public const string CfrSyncQueueParishIdInvalid = "Parish Id Must Be A Positive Number.";

        /// <summary>CFR sync queue: the queue row id is not a positive whole number.</summary>
        public const string CfrSyncQueueIdInvalid = "Queue Id Must Be A Positive Number.";

        /// <summary>CFR sync queue: the short reason stored with a row whose push failed (no personal data; the details are in the audit).</summary>
        public const string CfrSyncQueueFailedReason = "A Row Was Not Accepted By CFR. See The CFR Sync Page For Details.";

        /// <summary>Institutions (all dioceses): the owner kind filter is not 1 Diocese, 2 Parish, 3 Congregation or 4 Independent Catholic.</summary>
        public const string InstitutionOwnerKindInvalid = "Owner Kind Is Not Valid.";

        /// <summary>Institutions (all dioceses): the institution type filter is not a positive whole number.</summary>
        public const string InstitutionTypeIdInvalid = "Institution Type Must Be A Positive Number.";

        /// <summary>Institutions (all dioceses): the diocese filter is not a positive whole number.</summary>
        public const string InstitutionDioceseIdInvalid = "Diocese Must Be A Positive Number.";
        /// <summary>Seminaries: the name is used by another active seminary (procedure result -1; the wording of the Diocese and Congregation portals).</summary>
        public const string SeminaryNameExists = "A Seminary With This Name Already Exists.";

        /// <summary>Seminaries: the Administrator e-mail is used by another Seminary Portal account (procedure result -2).</summary>
        public const string SeminaryAdminEmailExists = "This Administrator Email Is Already Used By A Seminary Account.";

        /// <summary>Seminaries: the stages do not fit the seminary type (validator, and procedure result -3).</summary>
        public const string SeminaryStagesInvalid = "A Minor Seminary Offers Only The Minor Seminary Pathway; Any Other Seminary Offers One Or More Of The Four Formation Stages.";

        /// <summary>Seminaries: the new owner of a transfer is the current owner (procedure result -5).</summary>
        public const string SeminarySameOwner = "The Seminary Already Belongs To This Owner.";

        /// <summary>Seminaries: the diocese, congregation or province of the owner is missing, deleted or inactive, or the province is of another congregation (procedure result -6).</summary>
        public const string SeminaryOwnerInvalid = "The Owner Is Not Valid.";

        /// <summary>Seminaries validation: the seminary identifier is missing.</summary>
        public const string SeminaryIdRequired = "Seminary Id Is Required.";

        /// <summary>Seminaries validation: the name is missing.</summary>
        public const string SeminaryNameRequired = "Seminary Name Is Required.";

        /// <summary>Seminaries validation: the name is longer than the column.</summary>
        public const string SeminaryNameTooLong = "Seminary Name Must Be 200 Characters Or Fewer.";

        /// <summary>Seminaries validation: the abbreviation is longer than the column.</summary>
        public const string SeminaryAbbreviationTooLong = "Abbreviation Must Be 30 Characters Or Fewer.";

        /// <summary>Seminaries validation: the type is not Minor, Major or Religious.</summary>
        public const string SeminaryTypeRequired = "Seminary Type Is Required.";

        /// <summary>Seminaries: a Religious Seminary is owned only by a Congregation (Add validator, and procedure result -7 of the update and the transfer).</summary>
        public const string SeminaryReligiousOwner = "A Religious Seminary Must Be Owned By A Congregation.";

        /// <summary>Seminaries validation: no stage was chosen.</summary>
        public const string SeminaryStagesRequired = "Select At Least One Formation Stage.";

        /// <summary>Seminaries validation: the diocese where the seminary stands is missing.</summary>
        public const string SeminaryLocatedInRequired = "Located In Diocese Is Required.";

        /// <summary>Seminaries validation: the establishment date is in the future.</summary>
        public const string SeminaryEstablishedInFuture = "Established On Cannot Be In The Future.";

        /// <summary>Seminaries validation: an optional text is longer than its column.</summary>
        public const string SeminaryFieldTooLong = "A Field Is Longer Than Allowed.";

        /// <summary>Seminaries validation: the phone has fewer than 10 digits or a character that is not a digit, space, +, -, ., ( or ).</summary>
        public const string SeminaryPhoneInvalid = "Enter A Valid Phone Number With At Least 10 Digits.";

        /// <summary>Seminaries validation: the fax has fewer than 10 digits or a character that is not a digit, space, +, -, ., ( or ).</summary>
        public const string SeminaryFaxInvalid = "Enter A Valid Fax Number With At Least 10 Digits.";

        /// <summary>Seminaries validation: the Administrator's first name is missing.</summary>
        public const string SeminaryAdminFirstNameRequired = "Administrator First Name Is Required.";

        /// <summary>Seminaries validation: the Administrator's last name is missing.</summary>
        public const string SeminaryAdminLastNameRequired = "Administrator Last Name Is Required.";

        /// <summary>Seminaries validation: the Administrator's sign-in e-mail is missing.</summary>
        public const string SeminaryAdminEmailRequired = "Sign-In Email Is Required.";

        /// <summary>Seminaries validation: the Administrator's sign-in e-mail is too long or not an e-mail address.</summary>
        public const string SeminaryAdminEmailInvalid = "Enter A Valid Sign-In Email Address.";

        /// <summary>Seminaries validation: the Administrator's password does not meet the rule of the portals.</summary>
        public const string SeminaryAdminPasswordInvalid = "Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>Seminaries validation: the owner type of a form is not Diocese or Congregation.</summary>
        public const string SeminaryOwnerTypeRequired = "Owner Type Is Required.";

        /// <summary>Seminaries list: an owner type filter other than Diocese or Congregation.</summary>
        public const string SeminaryOwnerTypeInvalid = "Enter A Valid Owner Type.";

        /// <summary>Seminaries validation: a diocese owner without its diocese.</summary>
        public const string SeminaryOwnerDioceseRequired = "Owner Diocese Is Required.";

        /// <summary>Seminaries validation: a congregation owner without its congregation.</summary>
        public const string SeminaryOwnerCongregationRequired = "Owner Congregation Is Required.";

        /// <summary>Seminaries validation: a province given without a congregation owner.</summary>
        public const string SeminaryProvinceWithoutCongregation = "A Province Can Only Be Chosen With Its Congregation.";

        /// <summary>Transfer Ownership validation: the reason is missing.</summary>
        public const string SeminaryTransferReasonRequired = "Reason Is Required.";

        /// <summary>Transfer Ownership validation: the reason is longer than the column.</summary>
        public const string SeminaryTransferReasonTooLong = "Reason Must Be 500 Characters Or Fewer.";

        /// <summary>Transfer Ownership validation: the effective date is missing.</summary>
        public const string SeminaryTransferEffectiveDateRequired = "Effective Date Is Required.";
    }

    /// <summary>
    /// Log templates written by the ParishAcutis service.
    /// </summary>
    public static class ParishAcutisLogMessages
    {
        /// <summary>The sign-in failed with an exception.</summary>
        public const string SignInFailed = "Error while signing in";

        /// <summary>Writing the login history of an allowed sign-in failed with an exception; the sign-in went on.</summary>
        public const string RecordLoginFailed = "Error while recording the sign-in of user {UserId}";

        /// <summary>Reading the dashboard counts failed with an exception.</summary>
        public const string GetDashboardSummaryFailed = "Error while reading the dashboard counts";

        /// <summary>Reading the session failed with an exception.</summary>
        public const string GetSessionFailed = "Error while reading the session of user {UserId}";

        /// <summary>Reading the profile of the signed-in user failed with an exception.</summary>
        public const string GetProfileFailed = "Error while reading the profile of user {UserId}";

        /// <summary>Reading the own photo of the signed-in user failed with an exception.</summary>
        public const string GetMyPhotoFailed = "Error while reading the own photo of user {UserId}";

        /// <summary>The photo file of the signed-in user is recorded but missing from the file root.</summary>
        public const string MyPhotoFileMissing = "The photo file of user {UserId} is recorded but not found";

        /// <summary>Changing a password failed with an exception.</summary>
        public const string ChangePasswordFailed = "Error while changing the password of user {UserId}";

        /// <summary>The access check failed with an exception.</summary>
        public const string AccessCheckFailed = "Error while checking the access of user {UserId} to feature {FeatureId}";

        /// <summary>A user was refused a feature.</summary>
        public const string AccessDenied = "User {UserId} with role {RoleId} was refused feature {FeatureId} (write {RequiresWrite})";

        /// <summary>Reading the user list failed with an exception.</summary>
        public const string GetUsersFailed = "Error while reading the Acutis user list for user {UserId}";

        /// <summary>Reading one user failed with an exception.</summary>
        public const string GetUserFailed = "Error while reading Acutis user {Id}";

        /// <summary>Reading the Acutis roles failed with an exception.</summary>
        public const string GetRolesFailed = "Error while reading the Acutis roles";

        /// <summary>Reading a user photo failed with an exception.</summary>
        public const string GetPhotoFailed = "Error while reading the photo of Acutis user {Id}";

        /// <summary>The stored photo file of a user does not exist.</summary>
        public const string PhotoFileMissing = "The photo file of Acutis user {Id} is missing from the file folder";

        /// <summary>Adding a user failed with an exception.</summary>
        public const string SaveUserFailed = "Error while adding an Acutis user by user {UserId}";

        /// <summary>Updating a user failed with an exception.</summary>
        public const string UpdateUserFailed = "Error while updating Acutis user {Id} by user {UserId}";

        /// <summary>Deleting a user failed with an exception.</summary>
        public const string DeleteUserFailed = "Error while deleting Acutis user {Id} by user {UserId}";

        /// <summary>Activating or deactivating a user failed with an exception.</summary>
        public const string UpdateUserStatusFailed = "Error while setting the status of Acutis user {Id} by user {UserId}";

        /// <summary>Setting the password of a user failed with an exception (the password is never logged).</summary>
        public const string ResetUserPasswordFailed = "Error while setting the password of Acutis user {Id} by user {UserId}";

        /// <summary>A photo file could not be removed from the file folder.</summary>
        public const string PhotoCleanupFailed = "The photo file {FileName} could not be removed";

        /// <summary>Reading the country list failed with an exception.</summary>
        public const string GetCountriesFailed = "Error while reading the country list";

        /// <summary>Reading the state list failed with an exception.</summary>
        public const string GetStatesFailed = "Error while reading the states of country {CountryId}";

        /// <summary>Reading a Data Acquisition list failed with an exception.</summary>
        public const string GetSupportDataFailed = "Error while reading the Data Acquisition list {SupportDataId} for user {UserId}";

        /// <summary>Reading one Data Acquisition row failed with an exception.</summary>
        public const string GetSupportDataByIdFailed = "Error while reading Data Acquisition row {Id} of list {SupportDataId}";

        /// <summary>Reading the country options of the State modal failed with an exception.</summary>
        public const string GetCountryOptionsFailed = "Error while reading the country options of the Data Acquisition screen";

        /// <summary>Adding a Data Acquisition row failed with an exception.</summary>
        public const string SaveSupportDataFailed = "Error while adding a row to Data Acquisition list {SupportDataId} by user {UserId}";

        /// <summary>Updating a Data Acquisition row failed with an exception.</summary>
        public const string UpdateSupportDataFailed = "Error while updating Data Acquisition row {Id} of list {SupportDataId} by user {UserId}";

        /// <summary>Deleting a Data Acquisition row failed with an exception.</summary>
        public const string DeleteSupportDataFailed = "Error while deleting Data Acquisition row {Id} of list {SupportDataId} by user {UserId}";

        /// <summary>Reading the diocese list failed with an exception.</summary>
        public const string GetDiocesesFailed = "Error while reading the diocese list for user {UserId}";

        /// <summary>Reading one diocese failed with an exception.</summary>
        public const string GetDioceseFailed = "Error while reading diocese {Id}";

        /// <summary>Reading the diocese form options failed with an exception.</summary>
        public const string GetDioceseOptionsFailed = "Error while reading the diocese form options";

        /// <summary>Reading the users of a diocese failed with an exception.</summary>
        public const string GetDioceseUsersFailed = "Error while reading the users of diocese {Id}";

        /// <summary>Reading a diocese logo failed with an exception.</summary>
        public const string GetLogoFailed = "Error while reading the logo of diocese {Id}";

        /// <summary>The stored logo file of a diocese does not exist.</summary>
        public const string LogoFileMissing = "The logo file of diocese {Id} is missing from the file folder";

        /// <summary>Adding a diocese failed with an exception.</summary>
        public const string SaveDioceseFailed = "Error while adding a diocese by user {UserId}";

        /// <summary>Updating a diocese failed with an exception.</summary>
        public const string UpdateDioceseFailed = "Error while updating diocese {Id} by user {UserId}";

        /// <summary>Deleting a diocese failed with an exception.</summary>
        public const string DeleteDioceseFailed = "Error while deleting diocese {Id} by user {UserId}";

        /// <summary>A logo file could not be removed from the file folder.</summary>
        public const string LogoCleanupFailed = "The logo file {FileName} could not be removed";

        /// <summary>Reading the parish list failed with an exception.</summary>
        public const string GetParishesFailed = "Error while reading the parish list for user {UserId}";

        /// <summary>Reading one parish failed with an exception.</summary>
        public const string GetParishFailed = "Error while reading parish {Id}";

        /// <summary>Reading the parish form options failed with an exception.</summary>
        public const string GetParishOptionsFailed = "Error while reading the parish form options of diocese {DioceseId}";

        /// <summary>Reading the users of a parish failed with an exception.</summary>
        public const string GetParishUsersFailed = "Error while reading the users of parish {Id}";

        /// <summary>Reading a parish logo failed with an exception.</summary>
        public const string GetParishLogoFailed = "Error while reading the logo of parish {Id}";

        /// <summary>The stored logo file of a parish does not exist.</summary>
        public const string ParishLogoFileMissing = "The logo file of parish {Id} is missing from the file folder";

        /// <summary>Adding a parish failed with an exception.</summary>
        public const string SaveParishFailed = "Error while adding a parish by user {UserId}";

        /// <summary>Updating a parish failed with an exception.</summary>
        public const string UpdateParishFailed = "Error while updating parish {Id} by user {UserId}";

        /// <summary>Deleting a parish failed with an exception.</summary>
        public const string DeleteParishFailed = "Error while deleting parish {Id} by user {UserId}";

        /// <summary>Reading the roles of a portal for the User Rights screen failed with an exception.</summary>
        public const string GetRightRolesFailed = "Error while reading the roles of portal {PortalId} for user {UserId}";

        /// <summary>Reading the rights of a role failed with an exception.</summary>
        public const string GetRightsFailed = "Error while reading the rights of role {RoleId} of portal {PortalId} for user {UserId}";

        /// <summary>Saving the rights of a role failed with an exception.</summary>
        public const string SaveRightsFailed = "Error while saving the rights of role {RoleId} of portal {PortalId} by user {UserId}";

        /// <summary>Reading the reading grid failed with an exception.</summary>
        public const string GetReadingsFailed = "Error while reading the liturgy reading list for user {UserId}";

        /// <summary>Reading the calendar window failed with an exception.</summary>
        public const string GetCalendarFailed = "Error while reading the liturgy calendar from {From} to {To} for user {UserId}";

        /// <summary>Reading one liturgy reading failed with an exception.</summary>
        public const string GetReadingFailed = "Error while reading liturgy reading {Id}";

        /// <summary>Adding a liturgy reading failed with an exception.</summary>
        public const string SaveReadingFailed = "Error while adding a liturgy reading by user {UserId}";

        /// <summary>Updating a liturgy reading failed with an exception.</summary>
        public const string UpdateReadingFailed = "Error while updating liturgy reading {Id} by user {UserId}";

        /// <summary>Deleting a liturgy reading failed with an exception.</summary>
        public const string DeleteReadingFailed = "Error while deleting liturgy reading {Id} by user {UserId}";

        /// <summary>Building the import template failed with an exception.</summary>
        public const string ImportTemplateFailed = "Error while building the liturgy reading import template for user {UserId}";

        /// <summary>Validating an import file failed with an exception.</summary>
        public const string ImportValidateFailed = "Error while validating a liturgy reading import file for user {UserId}";

        /// <summary>Saving an import file failed with an exception.</summary>
        public const string ImportCommitFailed = "Error while importing liturgy readings by user {UserId}";

        /// <summary>Starting a password reset failed with an exception (the same 500 for every e-mail).</summary>
        public const string ForgotPasswordFailed = "Error while starting a password reset";

        /// <summary>The reset link cannot be built because PasswordReset:ResetUrl is empty.</summary>
        public const string PasswordResetUrlMissing = "PasswordReset:ResetUrl is not set, so no reset mail was sent";

        /// <summary>The reset mail of an account was not sent (mail is switched off or the send failed).</summary>
        public const string PasswordResetMailNotSent = "The reset mail of user {UserId} was not sent (mail is off or the send failed)";

        /// <summary>Sending the reset mail raised an exception (logged, the answer does not change).</summary>
        public const string PasswordResetMailFailed = "Error while sending the reset mail of user {UserId}";

        /// <summary>Resetting a password with a token failed with an exception.</summary>
        public const string ResetPasswordFailed = "Error while resetting a password with a reset token";

        /// <summary>A reset was refused because the token is unknown, used or expired (the token is never logged).</summary>
        public const string ResetTokenRefused = "A password reset was refused: the token is unknown, used or expired";

        /// <summary>Checking a reset token failed with an exception.</summary>
        public const string ValidateResetTokenFailed = "Error while checking a reset token";

        /// <summary>Creating a sign-in-as transfer failed with an exception.</summary>
        public const string CreateLoginTransferFailed = "Error while creating a sign-in transfer to portal {Portal} id {Id} by user {UserId}";

        /// <summary>A sign-in-as transfer was created (the audit line; the transfer id is never logged).</summary>
        public const string LoginTransferCreated = "User {UserId} created a sign-in transfer to portal {Portal} id {Id}";

        /// <summary>A sign-in-as transfer was refused.</summary>
        public const string LoginTransferRefused = "User {UserId} was refused a sign-in transfer to portal {Portal} id {Id} (status {Status})";

        /// <summary>The auto-login address of a portal is not configured.</summary>
        public const string LoginTransferUrlMissing = "LoginTransfer URL of portal {Portal} is not set, so no transfer was made";

        /// <summary>Creating a sign-in-as transfer for a chosen user failed with an exception.</summary>
        public const string CreateUserLoginTransferFailed = "Error while creating a sign-in transfer to portal {Portal} id {Id} for user {TargetUserId} by user {UserId}";

        /// <summary>A sign-in-as transfer for a chosen user was created (the audit line; the transfer id is never logged).</summary>
        public const string UserLoginTransferCreated = "User {UserId} created a sign-in transfer to portal {Portal} id {Id} as user {TargetUserId}";

        /// <summary>A sign-in-as transfer for a chosen user was refused.</summary>
        public const string UserLoginTransferRefused = "User {UserId} was refused a sign-in transfer to portal {Portal} id {Id} as user {TargetUserId} (status {Status})";

        /// <summary>Reading the congregation list failed with an exception.</summary>
        public const string GetCongregationsFailed = "Error while reading the congregations for user {UserId}";

        /// <summary>Reading one congregation failed with an exception.</summary>
        public const string GetCongregationFailed = "Error while reading congregation {Id}";

        /// <summary>Reading the congregation options failed with an exception.</summary>
        public const string GetCongregationOptionsFailed = "Error while reading the congregation options for user {UserId}";

        /// <summary>Saving a new congregation failed with an exception.</summary>
        public const string SaveCongregationFailed = "Error while saving a congregation by user {UserId}";

        /// <summary>Updating a congregation failed with an exception.</summary>
        public const string UpdateCongregationFailed = "Error while updating congregation {Id} by user {UserId}";

        /// <summary>Deleting a congregation failed with an exception.</summary>
        public const string DeleteCongregationFailed = "Error while deleting congregation {Id} by user {UserId}";

        /// <summary>Reading, saving or removing the logo of a congregation failed with an exception.</summary>
        public const string CongregationLogoFailed = "Error while handling the logo of congregation {Id} by user {UserId}";

        /// <summary>The logo file of a congregation is missing from the file folder.</summary>
        public const string CongregationLogoFileMissing = "The logo file of congregation {Id} is missing from the file folder";

        /// <summary>Reading the provinces failed with an exception.</summary>
        public const string GetProvincesFailed = "Error while reading the provinces of congregation {CongregationId}";

        /// <summary>Reading one province failed with an exception.</summary>
        public const string GetProvinceFailed = "Error while reading province {Id}";

        /// <summary>Saving a province failed with an exception.</summary>
        public const string SaveProvinceFailed = "Error while saving a province of congregation {CongregationId} by user {UserId}";

        /// <summary>Updating a province failed with an exception.</summary>
        public const string UpdateProvinceFailed = "Error while updating province {Id} by user {UserId}";

        /// <summary>Deleting a province failed with an exception.</summary>
        public const string DeleteProvinceFailed = "Error while deleting province {Id} by user {UserId}";

        /// <summary>Reading the congregation requests failed with an exception.</summary>
        public const string GetCongregationRequestsFailed = "Error while reading the congregation requests for user {UserId}";

        /// <summary>Reading one congregation request failed with an exception.</summary>
        public const string GetCongregationRequestFailed = "Error while reading congregation request {Id}";

        /// <summary>Approving a congregation request failed with an exception.</summary>
        public const string ApproveCongregationRequestFailed = "Error while approving congregation request {Id} by user {UserId}";

        /// <summary>Rejecting a congregation request failed with an exception.</summary>
        public const string RejectCongregationRequestFailed = "Error while rejecting congregation request {Id} by user {UserId}";

        /// <summary>A congregation request was approved (the audit line).</summary>
        public const string CongregationRequestApproved = "User {UserId} approved congregation request {Id} as congregation {CongregationId}";

        /// <summary>Reading the CFR sync overview failed with an exception.</summary>
        public const string GetCfrSyncStatusFailed = "Error while reading the CFR sync status for user {UserId}";

        /// <summary>Reading the CFR sync list failed with an exception.</summary>
        public const string GetCfrSyncListFailed = "Error while reading the CFR sync list for user {UserId}";

        /// <summary>Reading the CFR sync audit history failed with an exception.</summary>
        public const string GetCfrSyncAuditFailed = "Error while reading the CFR sync audit of {EntityType} {EntityId} for user {UserId}";

        /// <summary>Reading the CFR sync history page failed with an exception.</summary>
        public const string GetCfrSyncHistoryFailed = "Error while reading the CFR sync history for user {UserId}";

        /// <summary>Running one CFR sync batch failed with an exception.</summary>
        public const string RunCfrSyncFailed = "Error while running a CFR sync batch (scope {Scope}) by user {UserId}";

        /// <summary>Pushing one entity again failed with an exception.</summary>
        public const string RetryCfrSyncFailed = "Error while retrying the CFR sync of {EntityType} {EntityId} by user {UserId}";

        /// <summary>Reading the CFR sync queue failed with an exception.</summary>
        public const string GetCfrSyncQueueFailed = "Error while reading the CFR sync queue for user {UserId}";

        /// <summary>Queueing a parish for the CFR sync from the page failed with an exception.</summary>
        public const string QueueCfrSyncFailed = "Error while queueing parish {ParishId} for the CFR sync by user {UserId}";

        /// <summary>Queueing a given-up CFR sync row again failed with an exception.</summary>
        public const string RetryCfrSyncQueueFailed = "Error while queueing CFR sync queue row {QueueId} again by user {UserId}";

        /// <summary>The automatic queueing of a parish after a save failed (the save itself is not changed).</summary>
        public const string CfrQueueAddFailed = "Error while queueing parish {ParishId} for the CFR sync after a save";

        /// <summary>One round of the CFR sync worker failed with an exception (the worker keeps running).</summary>
        public const string CfrQueueRoundFailed = "Error in a round of the CFR sync queue worker";

        /// <summary>One queue row could not be pushed, ended or rescheduled (its claim expires and the row is tried again).</summary>
        public const string CfrQueueItemFailed = "Error while processing CFR sync queue row {QueueId} of parish {ParishId}";

        /// <summary>A queue row was given up after the last allowed attempt.</summary>
        public const string CfrQueueItemGivenUp = "CFR sync queue row of parish {ParishId} given up after {Attempts} attempts";

        /// <summary>One round of the CFR user worker failed with an exception (the worker keeps running).</summary>
        public const string CfrUserRoundFailed = "Error in a round of the CFR user worker";

        /// <summary>One user could not be pushed to CFR or its result could not be recorded (the user is tried again in a later round).</summary>
        public const string CfrUserItemFailed = "Error while pushing user {UserId} ({EntityType}) to CFR";

        /// <summary>A CFR sync was refused because the CfrSync settings are not configured.</summary>
        public const string CfrSyncNotConfigured = "User {UserId} was refused a CFR sync: the CfrSync settings (BaseUrl, ClientId, ClientSecret) are not all set";

        /// <summary>Pushing one row to CFR failed with an exception (the row and the payload are never logged, only the kind and the id).</summary>
        public const string CfrPushFailed = "Error while pushing {EntityType} {EntityId} to CFR";

        /// <summary>Writing the audit row of a CFR push failed with an exception.</summary>
        public const string CfrAuditWriteFailed = "Error while writing the CFR sync audit row of {EntityType} {EntityId}";

        /// <summary>The inline legacy create of a new diocese failed (refused, unreachable, no ids, or the link was not stored: link result); it is queued for the background worker.</summary>
        public const string LegacyDioceseCreateFailed = "Diocese {DioceseId} was not created in the legacy school system inline (link result {LinkResult}); it is queued for the background worker";

        /// <summary>The legacy sync of a diocese (owner decisions O16 to O18) failed with an exception; the user's save stands.</summary>
        public const string LegacySyncFailed = "Legacy sync {Operation} of {Id} failed; the save in Catholic Connect stands";

        /// <summary>A copy to the legacy system could not be queued (owner decision O18); the user's save stands.</summary>
        public const string LegacyQueueAddFailed = "Legacy sync {Kind} of {EntityId} could not be queued";

        /// <summary>Reading the organisation list (optionccom_ed) failed with an exception.</summary>
        public const string GetOrganizationsFailed = "Error while reading the organizations for user {UserId}";

        /// <summary>Reading one organisation (optionccom_ed) failed with an exception.</summary>
        public const string GetOrganizationFailed = "Error while reading organization {Id}";

        /// <summary>Reading the states and countries of the organisation form (optionccom_ed) failed with an exception.</summary>
        public const string GetOrganizationOptionsFailed = "Error while reading the organization form options for user {UserId}";

        /// <summary>Adding an organisation (optionccom_ed) failed with an exception.</summary>
        public const string AddOrganizationFailed = "Error while adding an organization for user {UserId}";

        /// <summary>Updating an organisation (optionccom_ed) failed with an exception.</summary>
        public const string SaveOrganizationFailed = "Error while saving organization {Id}";

        /// <summary>Reading the organisation access-rights list (optionccom_ed) failed with an exception.</summary>
        public const string GetOrganizationAccessRightsFailed = "Error while reading the organization access rights for user {UserId}";

        /// <summary>Reading, saving or removing an organisation logo failed with an exception.</summary>
        public const string OrganizationLogoFailed = "Error while handling the logo of organization {Id} for user {UserId}";

        /// <summary>The logo file of an organisation is recorded but missing from the file folder.</summary>
        public const string OrganizationLogoFileMissing = "The logo file of organization {Id} is missing from the file folder";

        /// <summary>Saving the organisation access rights (optionccom_ed) failed with an exception.</summary>
        public const string SaveOrganizationAccessRightsFailed = "Error while saving the organization access rights for user {UserId}";

        /// <summary>Reading the institutions of every diocese failed with an exception.</summary>
        public const string GetInstitutionsFailed = "Error while reading the institutions of every diocese for user {UserId}";

        /// <summary>Reading one institution failed with an exception.</summary>
        public const string GetInstitutionFailed = "Error while reading institution {Id}";

        /// <summary>Reading the filter choices of the institution list failed with an exception.</summary>
        public const string GetInstitutionOptionsFailed = "Error while reading the institution options for user {UserId}";

        /// <summary>Reading the institution summary of the dashboard failed with an exception.</summary>
        public const string GetInstitutionSummaryFailed = "Error while reading the institution summary for user {UserId}";
        /// <summary>Reading the seminary list (Seminary.usp_AcutisSeminary_Manage) failed with an exception.</summary>
        public const string GetSeminariesFailed = "Error while reading the seminaries for user {UserId}";

        /// <summary>Reading one seminary failed with an exception.</summary>
        public const string GetSeminaryFailed = "Error while reading seminary {Id}";

        /// <summary>Reading the lists of the seminary forms failed with an exception.</summary>
        public const string GetSeminaryOptionsFailed = "Error while reading the seminary form options for user {UserId}";

        /// <summary>Adding a seminary failed with an exception.</summary>
        public const string SaveSeminaryFailed = "Error while adding a seminary by user {UserId}";

        /// <summary>Updating a seminary failed with an exception.</summary>
        public const string UpdateSeminaryFailed = "Error while updating seminary {Id} by user {UserId}";

        /// <summary>Activating or deactivating a seminary failed with an exception.</summary>
        public const string SetSeminaryStatusFailed = "Error while changing the status of seminary {Id} by user {UserId}";

        /// <summary>Transferring the ownership of a seminary failed with an exception.</summary>
        public const string TransferSeminaryOwnershipFailed = "Error while transferring the ownership of seminary {Id} by user {UserId}";

        /// <summary>Reading the payment settings of an organisation (optionccom_ed) failed with an exception.</summary>
        public const string GetOrganizationPaymentFailed = "Error while reading the payment settings of organization {Id}";

        /// <summary>Saving the payment settings of an organisation failed with an exception (the keys are never logged).</summary>
        public const string SaveOrganizationPaymentFailed = "Error while saving the payment settings of organization {Id} for user {UserId}";

        /// <summary>MattMoney:BaseUrl or MattMoney:OrgKeyEncryptionKey is missing or too short, so payment settings cannot be saved.</summary>
        public const string OrganizationPaymentSettingsMissing = "The MattMoney settings (BaseUrl, OrgKeyEncryptionKey of at least 32 characters) are missing; the payment settings of organization {Id} were not saved";

        /// <summary>MattMoney's health check answered with an HTTP error while an OrgKey was checked (the key is never logged).</summary>
        public const string MattMoneyKeyCheckFailed = "MattMoney answered HTTP {StatusCode} to an OrgKey check";

        /// <summary>MattMoney could not be reached while an OrgKey was checked.</summary>
        public const string MattMoneyUnavailable = "MattMoney could not be reached while the payment settings of organization {Id} were saved";
    }
}
