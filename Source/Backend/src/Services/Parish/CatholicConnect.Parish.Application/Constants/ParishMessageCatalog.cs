namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// Parish-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class ParishErrorCodes
    {
    }

    /// <summary>
    /// Parish-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages.
    /// </summary>
    public static class ParishMessages
    {
        /// <summary>Sign-in refused: the same text for an unknown e-mail and a wrong password, so an e-mail cannot be probed.</summary>
        public const string SignInFailed = "Invalid Email Or Password.";

        /// <summary>Sign-in succeeded.</summary>
        public const string SignedInSuccessfully = "Signed In Successfully.";

        /// <summary>The account is locked.</summary>
        public const string AccountLocked = "Your Account Is Locked. Contact Your Administrator.";

        /// <summary>The account is disabled.</summary>
        public const string AccountDisabled = "Your Account Is Disabled. Contact Your Administrator.";

        /// <summary>The role asked for is not one the user holds.</summary>
        public const string RoleNotHeld = "You Do Not Hold This Role.";

        /// <summary>The role was changed.</summary>
        public const string RoleChanged = "Role Changed Successfully.";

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

        /// <summary>Validation: role missing.</summary>
        public const string RoleRequired = "Role Is Required.";

        /// <summary>Validation: a right has no valid feature.</summary>
        public const string RightFeatureRequired = "Feature Is Required.";

        /// <summary>Validation: an access right is not 0 (Deny), 1 (Read/Write) or 2 (Read Only).</summary>
        public const string RightAccessInvalid = "Access Right Must Be Deny, Read/Write Or Read Only.";

        /// <summary>Validation: a save carries no right.</summary>
        public const string RightsRequired = "At Least One Right Is Required.";

        /// <summary>Validation: a save carries more rights than the limit.</summary>
        public const string RightsTooMany = "A Save Can Carry At Most 200 Rights.";

        /// <summary>Validation: a feature appears twice in one save.</summary>
        public const string RightsDuplicate = "A Feature Can Appear Only Once.";

        /// <summary>Validation: an entry of the rights list is empty.</summary>
        public const string RightsItemMissing = "Every Right Needs A Feature And An Access Right.";

        /// <summary>The role is not one the signed-in user's parish can edit.</summary>
        public const string RightRoleInvalid = "The Selected Role Is Not Available In This Parish.";

        /// <summary>A feature of a save is not a page of the Parish menu (unknown, inactive, a header or a group).</summary>
        public const string RightFeatureInvalid = "One Or More Features Are Not Valid For The Parish Menu.";

        /// <summary>A save would take away the signed-in user's own access to User Rights.</summary>
        public const string RightOwnAccess = "You Cannot Remove Your Own Access To User Rights.";

        /// <summary>A save would lower the Admin role below Read/Write on User Rights.</summary>
        public const string RightAdminFloor = "The Admin Role Must Keep Read/Write Access To User Rights.";

        /// <summary>Validation: the Data Acquisition node is not 1 to 7.</summary>
        public const string SupportDataNodeInvalid = "Support Data Type Is Invalid.";

        /// <summary>Validation: the identifier of a Data Acquisition row is missing.</summary>
        public const string SupportDataIdRequired = "Id Is Required.";

        /// <summary>Validation: the name of a Data Acquisition row is missing.</summary>
        public const string SupportDataNameRequired = "Name Is Required.";

        /// <summary>Validation: the name of a Data Acquisition row is too long.</summary>
        public const string SupportDataNameTooLong = "Name Is Too Long.";

        /// <summary>Validation: a program has no study level.</summary>
        public const string ProgramStudyLevelRequired = "Study Level Is Required For A Program.";

        /// <summary>A Data Acquisition name already exists in the list of the parish.</summary>
        public const string SupportDataNameExists = "A Record With This Name Already Exists In This List.";

        /// <summary>A Data Acquisition row that other records refer to cannot be deleted.</summary>
        public const string SupportDataInUse = "This Record Is In Use And Cannot Be Deleted.";

        /// <summary>A global role is read only: it cannot be renamed or deleted from a parish.</summary>
        public const string SystemRoleReadOnly = "A System Role Is Read Only And Cannot Be Renamed Or Deleted.";

        /// <summary>A role that users or rights hold cannot be deleted.</summary>
        public const string RoleInUse = "This Role Is In Use And Cannot Be Deleted.";

        /// <summary>The study level of a program does not belong to the parish.</summary>
        public const string StudyLevelInvalid = "The Selected Study Level Is Not Valid.";

        /// <summary>Validation: a Family, Member or Staff id prefix is missing while the codes are automatic.</summary>
        public const string ProfilePrefixRequired = "Family, Member And Staff Id Prefixes Are Required For Automatic Ids.";

        /// <summary>Validation: a Family, Member or Staff id prefix is longer than 15 characters.</summary>
        public const string ProfilePrefixTooLong = "An Id Prefix Must Be 15 Characters Or Fewer.";

        /// <summary>Validation: a sacramental register prefix is missing while the codes are automatic.</summary>
        public const string RegisterPrefixRequired = "Every Sacramental Register Prefix Is Required For Automatic Ids.";

        /// <summary>Validation: a sacramental register prefix is longer than 5 characters.</summary>
        public const string RegisterPrefixTooLong = "A Register Prefix Must Be 5 Characters Or Fewer.";

        /// <summary>Validation: no banner image was uploaded.</summary>
        public const string BannerRequired = "A Banner Image Is Required.";

        /// <summary>Validation: the banner image is larger than 2 MB.</summary>
        public const string BannerTooLarge = "A Banner Image Must Be 2 MB Or Smaller.";

        /// <summary>Validation: the banner image is not a PNG or JPEG file.</summary>
        public const string BannerInvalidType = "A Banner Image Must Be A PNG Or JPEG Image.";

        /// <summary>The parish already keeps the most banner images allowed.</summary>
        public const string BannerLimitReached = "The Parish Already Has The Maximum Of 10 Banner Images.";

        /// <summary>Validation: the mobile number is missing.</summary>
        public const string MobileRequired = "Mobile Number Is Required.";

        /// <summary>Validation: the mobile number has the wrong characters, too few digits or is too long.</summary>
        public const string MobileInvalid = "Enter A Valid Mobile Number With At Least 10 Digits.";

        /// <summary>Validation: the first address line is missing.</summary>
        public const string Address1Required = "Address Line 1 Is Required.";

        /// <summary>Validation: an address line is longer than 150 characters.</summary>
        public const string AddressTooLong = "An Address Line Must Be 150 Characters Or Fewer.";

        /// <summary>Validation: the city is missing.</summary>
        public const string CityRequired = "City Is Required.";

        /// <summary>Validation: the city is longer than 50 characters.</summary>
        public const string CityTooLong = "City Must Be 50 Characters Or Fewer.";

        /// <summary>Validation: the country is missing.</summary>
        public const string CountryRequired = "Country Is Required.";

        /// <summary>Validation: the state is not a positive identifier.</summary>
        public const string StateInvalidValue = "The Selected State Is Not Valid.";

        /// <summary>Validation: the zip code is missing.</summary>
        public const string ZipRequired = "Zip Code Is Required.";

        /// <summary>Validation: the zip code is longer than 20 characters.</summary>
        public const string ZipTooLong = "Zip Code Must Be 20 Characters Or Fewer.";

        /// <summary>Validation: the zip code of the United States is not 5 digits or ZIP+4.</summary>
        public const string ZipInvalidUnitedStates = "Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.";

        /// <summary>Validation: no photo was uploaded.</summary>
        public const string PhotoRequired = "A Photo Is Required.";

        /// <summary>Validation: the photo is larger than 1 MB.</summary>
        public const string PhotoTooLarge = "Photo Must Be 1 MB Or Smaller.";

        /// <summary>Validation: the photo is not a PNG or JPEG file.</summary>
        public const string PhotoInvalidType = "Photo Must Be A PNG Or JPEG Image.";

        /// <summary>The country of an address is not a known, active country.</summary>
        public const string CountryInvalid = "The Selected Country Is Not Valid.";

        /// <summary>The state of an address does not belong to its country.</summary>
        public const string StateNotInCountry = "The Selected State Does Not Belong To The Country.";

        /// <summary>The country of an address has states and none was chosen.</summary>
        public const string StateRequired = "State Is Required For The Selected Country.";

        /// <summary>The parish has no vicariate (the Vicariate page shows an empty state).</summary>
        public const string NoVicariate = "The Parish Has No Vicariate.";

        /// <summary>Validation: the name of a parish or mission parish is missing.</summary>
        public const string ParishNameRequired = "Name Is Required.";

        /// <summary>Validation: the name of a parish or mission parish is longer than 250 characters.</summary>
        public const string ParishNameTooLong = "Name Must Be 250 Characters Or Fewer.";

        /// <summary>Validation: the patron is missing.</summary>
        public const string PatronRequired = "Patron Is Required.";

        /// <summary>Validation: the patron is longer than 250 characters.</summary>
        public const string PatronTooLong = "Patron Must Be 250 Characters Or Fewer.";

        /// <summary>Validation: the start date is missing.</summary>
        public const string StartDateRequired = "Start Date Is Required.";

        /// <summary>Validation: the start date is after today.</summary>
        public const string StartDateInFuture = "Start Date Cannot Be In The Future.";

        /// <summary>Validation: the establishment date is missing.</summary>
        public const string EstablishmentDateRequired = "Establishment Date Is Required.";

        /// <summary>Validation: the establishment date is after today.</summary>
        public const string EstablishmentDateInFuture = "Establishment Date Cannot Be In The Future.";

        /// <summary>Validation: the establishment date is before the start date.</summary>
        public const string EstablishmentBeforeStart = "Establishment Date Cannot Be Before The Start Date.";

        /// <summary>Validation: an address line of a parish is longer than 255 characters.</summary>
        public const string ParishAddressTooLong = "An Address Line Must Be 255 Characters Or Fewer.";

        /// <summary>Validation: the city of a parish is longer than 100 characters.</summary>
        public const string ParishCityTooLong = "City Must Be 100 Characters Or Fewer.";

        /// <summary>Validation: the zip code of a parish is longer than 10 characters.</summary>
        public const string ParishZipTooLong = "Zip Code Must Be 10 Characters Or Fewer.";

        /// <summary>Validation: the landline has the wrong characters or too few digits.</summary>
        public const string LandlineInvalid = "Enter A Valid Phone Number With At Least 10 Digits.";

        /// <summary>Validation: the e-mail address of a parish is missing.</summary>
        public const string ParishEmailRequired = "Email Is Required.";

        /// <summary>Validation: the e-mail address of a parish is not valid or too long.</summary>
        public const string ParishEmailInvalid = "Enter A Valid Email Address.";

        /// <summary>Validation: the website is not an http or https address or is too long.</summary>
        public const string WebsiteInvalid = "Enter A Valid Website Address Starting With http:// Or https://.";

        /// <summary>Validation: the landmark is longer than 255 characters.</summary>
        public const string LandmarkTooLong = "Landmark Must Be 255 Characters Or Fewer.";

        /// <summary>Validation: the vicariate or pastor identifier is not positive.</summary>
        public const string ParishSelectionInvalid = "The Selected Value Is Not Valid.";

        /// <summary>Validation: a priest was chosen more than once.</summary>
        public const string ClergyDuplicate = "A Priest Can Be Chosen Only Once.";

        /// <summary>Validation: the logo is larger than 1 MB.</summary>
        public const string LogoTooLarge = "Logo Must Be 1 MB Or Smaller.";

        /// <summary>Validation: the logo is not a PNG or JPEG file.</summary>
        public const string LogoInvalidType = "Logo Must Be A PNG Or JPEG Image.";

        /// <summary>Validation: the mission parish code is longer than 20 characters.</summary>
        public const string ParishCodeTooLong = "Id Must Be 20 Characters Or Fewer.";

        /// <summary>Validation: the mission parish identifier is missing.</summary>
        public const string MissionParishIdRequired = "Mission Parish Is Required.";

        /// <summary>The e-mail address is used by another parish or mission parish.</summary>
        public const string ParishEmailExists = "A Parish Or Mission Parish With This Email Already Exists.";

        /// <summary>The code is used by another parish or mission parish of the diocese.</summary>
        public const string ParishCodeExists = "A Parish Or Mission Parish With This Id Already Exists.";

        /// <summary>The diocese does not generate codes and none was typed.</summary>
        public const string ParishCodeRequired = "Id Is Required.";

        /// <summary>The vicariate is not one of the parish's diocese.</summary>
        public const string ParishVicariateInvalid = "The Selected Vicariate Is Not Valid For This Diocese.";

        /// <summary>The pastor or a clergy member is not a valid priest of the diocese or serves another parish.</summary>
        public const string ParishClergyInvalid = "The Selected Pastor, Associate Pastors Or Assistant Pastors Are Not Valid For This Parish.";

        /// <summary>The parish of the token is not a main parish.</summary>
        public const string MainParishInvalid = "Mission Parishes Can Only Be Added To A Parish.";

        /// <summary>Users are attached to the mission parish.</summary>
        public const string MissionParishInUse = "This Mission Parish Has Users And Cannot Be Deleted.";

        /// <summary>Live families point at the mission parish.</summary>
        public const string MissionParishHasFamilies = "This Mission Parish Has Families And Cannot Be Deleted.";

        /// <summary>The family name of the family form is empty.</summary>
        public const string FamilyNameRequired = "Family Name Is Required.";

        /// <summary>The family name is longer than the column.</summary>
        public const string FamilyNameTooLong = "Family Name Must Be 100 Characters Or Fewer.";

        /// <summary>The home phone of the family form is empty.</summary>
        public const string HomePhoneRequired = "Home Phone Is Required.";

        /// <summary>The home phone is too long, has a foreign character or fewer than 10 digits.</summary>
        public const string HomePhoneInvalid = "Enter A Valid Home Phone With At Least 10 Digits.";

        /// <summary>The parish types its ids and the family form has none.</summary>
        public const string FamilyCodeRequired = "Family Id Is Required.";

        /// <summary>The family id is longer than the column.</summary>
        public const string FamilyCodeTooLong = "Family Id Must Be 20 Characters Or Fewer.";

        /// <summary>The typed family id is used by another family of the parish.</summary>
        public const string FamilyCodeExists = "A Family With This Id Already Exists.";

        /// <summary>The family e-mail is used by another family.</summary>
        public const string FamilyEmailExists = "A Family With This Email Already Exists.";

        /// <summary>A new family was sent without a member.</summary>
        public const string NoMember = "Add At Least One Member To The Family.";

        /// <summary>A new family was sent with more members than the limit.</summary>
        public const string TooManyMembers = "A New Family Can Have At Most 50 Members.";

        /// <summary>More than one member of a new family is marked as the head.</summary>
        public const string OneHeadOnly = "Choose At Most One Head Of The Family.";

        /// <summary>The chosen head is not a live member of the family.</summary>
        public const string HeadInvalid = "The Head Must Be A Member Of The Family.";

        /// <summary>The family still has live members and cannot be deleted.</summary>
        public const string FamilyHasMembers = "This Family Has Members And Cannot Be Deleted.";

        /// <summary>The family of a member save is not one of the parish.</summary>
        public const string FamilyInvalid = "The Selected Family Is Not Valid.";

        /// <summary>The family of a member save is inactive.</summary>
        public const string FamilyInactive = "The Family Is Inactive.";

        /// <summary>The mission parish of a family is not one of the parish.</summary>
        public const string FamilyMissionParishInvalid = "The Selected Mission Parish Is Not Valid For This Parish.";

        /// <summary>A bulk update was sent without a family.</summary>
        public const string BulkNoFamily = "Select At Least One Family.";

        /// <summary>A bulk update was sent with more families than the limit.</summary>
        public const string BulkTooManyFamilies = "At Most 500 Families Can Be Updated At Once.";

        /// <summary>A bulk update was sent with no field to change.</summary>
        public const string BulkNoField = "Fill At Least One Field To Update.";

        /// <summary>The parish types its ids and a member has none.</summary>
        public const string MemberCodeRequired = "Member Id Is Required.";

        /// <summary>The member id is longer than the column.</summary>
        public const string MemberCodeTooLong = "Member Id Must Be 20 Characters Or Fewer.";

        /// <summary>The typed member id is used by another member of the parish.</summary>
        public const string MemberCodeExists = "A Member With This Id Already Exists.";

        /// <summary>The first name of a member is empty.</summary>
        public const string FirstNameRequired = "First Name Is Required.";

        /// <summary>The last name of a member is empty.</summary>
        public const string LastNameRequired = "Last Name Is Required.";

        /// <summary>A name of a member is longer than the column.</summary>
        public const string PersonNameTooLong = "A Name Must Be 100 Characters Or Fewer.";

        /// <summary>The date of birth of a member is empty.</summary>
        public const string DateOfBirthRequired = "Date Of Birth Is Required.";

        /// <summary>The date of birth of a member is in the future.</summary>
        public const string DateOfBirthInFuture = "Date Of Birth Cannot Be In The Future.";

        /// <summary>The gender of a member is empty or not 0 or 1.</summary>
        public const string GenderRequired = "Gender Is Required.";

        /// <summary>The ethnicity of a member is empty.</summary>
        public const string EthnicityRequired = "Ethnicity Is Required.";

        /// <summary>The relationship of a member is empty.</summary>
        public const string RelationshipRequired = "Relationship Is Required.";

        /// <summary>The blood group of a member is empty.</summary>
        public const string BloodGroupRequired = "Blood Group Is Required.";

        /// <summary>The marital status is not one of the select.</summary>
        public const string MaritalStatusInvalid = "The Selected Marital Status Is Not Valid.";

        /// <summary>The study level, program or occupation is not one of the parish.</summary>
        public const string MemberLookupInvalid = "The Selected Study Level, Program Or Occupation Is Not Valid For This Parish.";

        /// <summary>The annual income is negative or too large.</summary>
        public const string AnnualIncomeInvalid = "Enter A Valid Annual Income.";

        /// <summary>Sign-in access was given without a sign-in e-mail or password.</summary>
        public const string SignInDataRequired = "Sign-In Email And Password Are Required For Sign-In Access.";

        /// <summary>The sign-in e-mail is not a valid e-mail address.</summary>
        public const string LoginEmailInvalid = "Enter A Valid Sign-In Email Address.";

        /// <summary>The sign-in e-mail is used by another account.</summary>
        public const string LoginEmailExists = "An Account With This Sign-In Email Already Exists.";

        /// <summary>The password does not meet the policy.</summary>
        public const string PasswordInvalid = "Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>The password and its confirmation differ.</summary>
        public const string ConfirmPasswordMismatch = "Password And Confirm Password Do Not Match.";

        /// <summary>The member is the head of a live family.</summary>
        public const string MemberIsHead = "The Head Of A Family Cannot Be Deleted Or Archived.";

        /// <summary>A member was archived.</summary>
        public const string ArchivedSuccessfully = "Archived Successfully.";

        /// <summary>A member was restored from the archive.</summary>
        public const string RestoredSuccessfully = "Restored Successfully.";

        /// <summary>A staff save is refused: the staff code is used by another staff member of the parish.</summary>
        public const string StaffCodeExists = "A Staff Member With This Id Already Exists.";

        /// <summary>A staff save is refused: the parish types its ids and none was given.</summary>
        public const string StaffCodeRequired = "Staff Id Is Required.";

        /// <summary>The staff code of the add form is longer than the column.</summary>
        public const string StaffCodeTooLong = "Staff Id Must Be 20 Characters Or Fewer.";

        /// <summary>A staff save is refused: a role is not one the signed-in user may give (decision P24).</summary>
        public const string StaffRoleNotAllowed = "One Or More Of The Selected Roles Cannot Be Given.";

        /// <summary>A staff change is refused: the signed-in user's own roles or status cannot change, and the own account cannot be deleted or archived.</summary>
        public const string StaffOwnAccount = "You Cannot Change The Roles Or Status Of Your Own Account, Or Delete Or Archive It.";

        /// <summary>A staff change is refused: an Admin account is changed by a user who is not Admin.</summary>
        public const string StaffAdminProtected = "Only An Administrator Can Change An Administrator Account.";

        /// <summary>The primary role of the staff form is empty.</summary>
        public const string PrimaryRoleRequired = "Primary Role Is Required.";

        /// <summary>The staff form lists too many roles.</summary>
        public const string StaffTooManyRoles = "Select At Most 20 Roles.";

        /// <summary>A staff note is refused: the staff member is not one of the parish.</summary>
        public const string StaffInvalid = "The Selected Staff Member Is Not Valid.";

        /// <summary>A name in the sacrament details is longer than the column.</summary>
        public const string SacramentNameTooLong = "A Name In The Sacrament Details Must Be 50 Characters Or Fewer.";

        /// <summary>A parish or place in the sacrament details is longer than the column.</summary>
        public const string SacramentPlaceTooLong = "A Parish Or Place In The Sacrament Details Must Be 150 Characters Or Fewer.";

        /// <summary>An anointing place or parish is longer than the column.</summary>
        public const string AnointingPlaceTooLong = "An Anointing Place Or Parish Must Be 100 Characters Or Fewer.";

        /// <summary>A matrimony witness is longer than the column.</summary>
        public const string WitnessTooLong = "A Witness Name Must Be 30 Characters Or Fewer.";

        /// <summary>A sacrament date is in the future.</summary>
        public const string SacramentDateInFuture = "A Sacrament Date Cannot Be In The Future.";

        /// <summary>A family was transferred to another parish.</summary>
        public const string TransferredSuccessfully = "Transferred Successfully.";

        /// <summary>The target parish of a transfer is empty.</summary>
        public const string TransferParishRequired = "Target Parish Is Required.";

        /// <summary>The target parish of a transfer is not a main parish of the diocese.</summary>
        public const string TransferParishInvalid = "The Selected Parish Is Not Valid For This Diocese.";

        /// <summary>The target mission parish of a transfer is not one of the target parish.</summary>
        public const string TransferMissionParishInvalid = "The Selected Mission Parish Is Not Valid For The Target Parish.";

        /// <summary>The pastor feedback of a transfer is empty.</summary>
        public const string PastorFeedbackRequired = "Pastor Feedback Is Required.";

        /// <summary>The pastor feedback of a transfer is longer than the validator allows.</summary>
        public const string PastorFeedbackTooLong = "Pastor Feedback Must Be 4000 Characters Or Fewer.";

        /// <summary>The family id already exists in the target parish of a transfer.</summary>
        public const string TransferCodeExists = "The Family Id Already Exists In The Target Parish.";

        /// <summary>A member id already exists in the target parish of a transfer.</summary>
        public const string TransferMemberCodeExists = "A Member Id Already Exists In The Target Parish.";

        /// <summary>The member of a note is not one of the parish.</summary>
        public const string MemberInvalid = "The Selected Member Is Not Valid.";

        /// <summary>The date of a note is empty.</summary>
        public const string NoteDateRequired = "Date Is Required.";

        /// <summary>The text of a note is empty.</summary>
        public const string NoteRequired = "Note Is Required.";

        /// <summary>The title of a note is longer than the column.</summary>
        public const string NoteTitleTooLong = "Title Must Be 100 Characters Or Fewer.";

        /// <summary>The text of a note is longer than the validator allows.</summary>
        public const string NoteTooLong = "Note Must Be 4000 Characters Or Fewer.";

        /// <summary>The same note already exists on the same date.</summary>
        public const string NoteDuplicate = "The Same Note Already Exists On This Date.";

        /// <summary>The institution code is empty.</summary>
        public const string InstitutionCodeRequired = "Institution Id Is Required.";

        /// <summary>The institution code is longer than its column.</summary>
        public const string InstitutionCodeTooLong = "Institution Id Must Be 20 Characters Or Fewer.";

        /// <summary>The institution name is empty.</summary>
        public const string InstitutionNameRequired = "Institution Name Is Required.";

        /// <summary>The institution name is longer than its column.</summary>
        public const string InstitutionNameTooLong = "Institution Name Must Be 200 Characters Or Fewer.";

        /// <summary>The motto is longer than its column.</summary>
        public const string MottoTooLong = "Motto Must Be 200 Characters Or Fewer.";

        /// <summary>The vision is longer than its column.</summary>
        public const string VisionTooLong = "Vision Must Be 500 Characters Or Fewer.";

        /// <summary>The mission is longer than its column.</summary>
        public const string MissionTooLong = "Mission Must Be 500 Characters Or Fewer.";

        /// <summary>The additional notes are longer than the validator allows.</summary>
        public const string InstitutionNotesTooLong = "Additional Notes Must Be 4000 Characters Or Fewer.";

        /// <summary>The institution code is used by another live institution of the parish.</summary>
        public const string InstitutionCodeExists = "An Institution With This Id Already Exists.";

        /// <summary>The institution e-mail is used by another live institution of the parish.</summary>
        public const string InstitutionEmailExists = "An Institution With This Email Already Exists.";

        /// <summary>The institution identifier is missing or not of the parish.</summary>
        public const string InstitutionInvalid = "The Selected Institution Is Not Valid.";

        /// <summary>The office bearer identifier is missing.</summary>
        public const string InstitutionMemberInvalid = "The Selected Office Bearer Is Not Valid.";

        /// <summary>The member type is not one of pastor, religious man, religious woman or member.</summary>
        public const string PersonTypeInvalid = "The Selected Member Type Is Not Valid.";

        /// <summary>No person was chosen.</summary>
        public const string PersonRequired = "Member Is Required.";

        /// <summary>The person is not of the member type in the parish (a pastor: in the diocese).</summary>
        public const string InstitutionPersonInvalid = "The Selected Member Is Not Valid For The Member Type.";

        /// <summary>No office was chosen.</summary>
        public const string ManagementRoleRequired = "Role Is Required.";

        /// <summary>The office is not an active management role.</summary>
        public const string ManagementRoleInvalid = "The Selected Role Is Not Valid.";

        /// <summary>Date From is empty.</summary>
        public const string DateFromRequired = "Date From Is Required.";

        /// <summary>Date From is in the future.</summary>
        public const string DateFromInFuture = "Date From Cannot Be In The Future.";

        /// <summary>Date To is in the future.</summary>
        public const string DateToInFuture = "Date To Cannot Be In The Future.";

        /// <summary>Date To is before Date From.</summary>
        public const string DateToBeforeDateFrom = "Date To Cannot Be Before Date From.";

        /// <summary>Date From is before the establishment date of the institution.</summary>
        public const string DateFromBeforeEstablishment = "Date From Cannot Be Before The Establishment Date Of The Institution.";

        /// <summary>The person already holds this office in the institution (the legacy text).</summary>
        public const string InstitutionRoleTaken = "Member Already Assigned To This Role.";

        /// <summary>An import upload without a file.</summary>
        public const string ImportFileRequired = "An Excel File Is Required.";

        /// <summary>An import upload above ImportLimits.FileMaxBytes.</summary>
        public const string ImportFileTooLarge = "The File Must Be 5 MB Or Smaller.";

        /// <summary>An import upload that is not an .xlsx workbook by its extension or its signature.</summary>
        public const string ImportFileInvalidType = "The File Must Be An Excel Workbook (.xlsx).";

        /// <summary>An import upload whose file name is longer than ImportLimits.FileNameMaxLength.</summary>
        public const string ImportFileNameTooLong = "The File Name Must Be 255 Characters Or Fewer.";

        /// <summary>An import upload that cannot be opened as a workbook.</summary>
        public const string ImportFileUnreadable = "The File Is Not A Valid Excel Workbook.";

        /// <summary>An import upload with a sheet of the template missing or its headers changed.</summary>
        public const string ImportTemplateMismatch = "The File Does Not Match The Template. Download The Template And Fill It In.";

        /// <summary>An import upload without a filled row.</summary>
        public const string ImportNoRows = "The File Has No Rows To Import.";

        /// <summary>A staff upload above ImportLimits.StaffMaxRows.</summary>
        public const string ImportTooManyStaffRows = "An Upload Can Have At Most 1,000 Staff Rows.";

        /// <summary>A families upload above ImportLimits.FamilyMaxRows.</summary>
        public const string ImportTooManyFamilyRows = "An Upload Can Have At Most 2,000 Families.";

        /// <summary>A families upload above ImportLimits.MemberMaxRows.</summary>
        public const string ImportTooManyMemberRows = "An Upload Can Have At Most 10,000 Members.";

        /// <summary>An upload staged and checked.</summary>
        public const string ImportUploaded = "Uploaded Successfully.";

        /// <summary>The rows without an error of an upload saved.</summary>
        public const string ImportConfirmed = "Imported Successfully.";

        /// <summary>A confirm of a batch that is no longer the pending upload.</summary>
        public const string ImportNotPending = "This Upload Was Replaced Or Removed. Review The Latest Upload.";

        /// <summary>A confirm of an upload in which every row has an error.</summary>
        public const string ImportNothingValid = "Every Row Has An Error. Correct The File And Upload It Again.";

        /// <summary>A confirm without a valid upload identifier.</summary>
        public const string ImportBatchInvalid = "The Upload Is Not Valid.";

        /// <summary>An import row whose prefix is not in the list.</summary>
        public const string ImportPrefixUnknown = "Prefix Is Not In The List.";

        /// <summary>An import row whose gender is empty or not Male or Female.</summary>
        public const string ImportGenderInvalid = "Gender Must Be Male Or Female.";

        /// <summary>An import row whose date of birth is not a yyyy-MM-dd date.</summary>
        public const string ImportDateOfBirthInvalid = "Date Of Birth Must Be A Date In The Format YYYY-MM-DD.";

        /// <summary>An import row whose blood group is not in the list.</summary>
        public const string ImportBloodGroupUnknown = "Blood Group Is Not In The List.";

        /// <summary>An import row whose ethnicity is not in the list.</summary>
        public const string ImportEthnicityUnknown = "Ethnicity Is Not In The List.";

        /// <summary>An import row whose relationship is not in the list.</summary>
        public const string ImportRelationshipUnknown = "Relationship Is Not In The List.";

        /// <summary>An import row whose marital status is not Single or Married.</summary>
        public const string ImportMaritalStatusInvalid = "Marital Status Must Be Single Or Married.";

        /// <summary>A member row whose head, Hispanic or sign-in access flag is not Yes or No.</summary>
        public const string ImportYesNoInvalid = "Head Of The Family, Hispanic And Sign-In Access Must Be Yes Or No.";

        /// <summary>A staff row without a sign-in e-mail.</summary>
        public const string ImportLoginEmailRequired = "Sign-In Email Is Required.";

        /// <summary>A family or member row without a family ref.</summary>
        public const string ImportFamilyRefRequired = "Family Ref Is Required.";

        /// <summary>A family row whose family ref is longer than 50 characters.</summary>
        public const string ImportFamilyRefTooLong = "Family Ref Must Be 50 Characters Or Fewer.";

        /// <summary>A family row whose family ref is on another family row of the file.</summary>
        public const string ImportFamilyRefRepeated = "Another Family Row Has The Same Family Ref.";

        /// <summary>A member row whose family ref no family row has.</summary>
        public const string ImportFamilyRefUnknown = "No Family Row Has This Family Ref.";

        /// <summary>A family row with a member row in error (a family is imported whole or not at all).</summary>
        public const string ImportMemberHasError = "A Member Of This Family Has An Error.";

        /// <summary>A member row of a family that is not imported.</summary>
        public const string ImportFamilyHasError = "The Family Or Another Member Of It Has An Error.";

        /// <summary>The parish types its codes and no baptism id was given.</summary>
        public const string BaptismCodeRequired = "Baptism Id Is Required.";

        /// <summary>The baptism id is longer than its column.</summary>
        public const string BaptismCodeTooLong = "Baptism Id Must Be 20 Characters Or Fewer.";

        /// <summary>The baptism id is used by a live entry of the parish.</summary>
        public const string BaptismCodeExists = "A Baptism With This Id Already Exists.";

        /// <summary>The member already has a live baptism entry.</summary>
        public const string BaptismMemberTaken = "This Member Already Has A Baptism Entry.";

        /// <summary>The baptism identifier is missing.</summary>
        public const string BaptismInvalid = "The Selected Baptism Is Not Valid.";

        /// <summary>The Christian name is empty.</summary>
        public const string BaptismNameRequired = "Baptism Name Is Required.";

        /// <summary>The Christian name is longer than its column.</summary>
        public const string BaptismNameTooLong = "Baptism Name Must Be 100 Characters Or Fewer.";

        /// <summary>The baptism date is empty.</summary>
        public const string BaptismDateRequired = "Date Of Baptism Is Required.";

        /// <summary>The baptism date is after today.</summary>
        public const string BaptismDateInFuture = "Date Of Baptism Cannot Be In The Future.";

        /// <summary>The baptism date is before the date of birth.</summary>
        public const string BaptismBeforeBirth = "Date Of Baptism Cannot Be Before The Date Of Birth.";

        /// <summary>The father's name is empty.</summary>
        public const string FatherNameRequired = "Father Name Is Required.";

        /// <summary>The mother's name is empty.</summary>
        public const string MotherNameRequired = "Mother Name Is Required.";

        /// <summary>Neither a godfather nor a godmother was given.</summary>
        public const string GodparentRequired = "God Father Name Or God Mother Name Is Required.";

        /// <summary>A parent, godparent or minister name of a register entry is longer than its column.</summary>
        public const string SacramentPersonNameTooLong = "A Parent, Godparent Or Minister Name Must Be 150 Characters Or Fewer.";

        /// <summary>The place of birth is longer than its column.</summary>
        public const string PlaceOfBirthTooLong = "Place Of Birth Must Be 150 Characters Or Fewer.";

        /// <summary>The place of the sacrament is empty.</summary>
        public const string SacramentPlaceRequired = "Place Is Required.";

        /// <summary>The place of the sacrament is longer than its column.</summary>
        public const string RegisterPlaceTooLong = "Place Must Be 150 Characters Or Fewer.";

        /// <summary>The minister's name is empty.</summary>
        public const string MinisterNameRequired = "Minister Name Is Required.";

        /// <summary>A register book number, page or entry number is longer than its column.</summary>
        public const string RegisterBookTooLong = "Book, Page And Entry Numbers Must Be 20 Characters Or Fewer.";

        /// <summary>The notations are longer than their column.</summary>
        public const string NotationsTooLong = "Notations Must Be 1000 Characters Or Fewer.";

        /// <summary>The remarks are longer than their column.</summary>
        public const string RemarksTooLong = "Remarks Must Be 500 Characters Or Fewer.";

        /// <summary>The member of a eucharist, confirmation or matrimony entry has no baptism (neither a live entry nor a baptism date on the sacrament summary).</summary>
        public const string BaptismRequired = "This Member Has No Baptism Entry Or Baptism Date.";

        /// <summary>The baptism's member has a live later sacrament entry: the baptism cannot be deleted or moved to another person.</summary>
        public const string BaptismInUse = "This Baptism Cannot Be Deleted Or Moved While The Member Has A Later Sacrament Entry.";

        /// <summary>The parish types its codes and no eucharist id was given.</summary>
        public const string EucharistCodeRequired = "Eucharist Id Is Required.";

        /// <summary>The eucharist id is longer than its column.</summary>
        public const string EucharistCodeTooLong = "Eucharist Id Must Be 20 Characters Or Fewer.";

        /// <summary>The eucharist id is used by a live entry of the parish.</summary>
        public const string EucharistCodeExists = "A Holy Eucharist Entry With This Id Already Exists.";

        /// <summary>The member already has a live holy eucharist entry.</summary>
        public const string EucharistMemberTaken = "This Member Already Has A Holy Eucharist Entry.";

        /// <summary>The holy eucharist identifier is missing.</summary>
        public const string EucharistInvalid = "The Selected Holy Eucharist Entry Is Not Valid.";

        /// <summary>The date of the first holy eucharist is empty.</summary>
        public const string EucharistDateRequired = "Date Of Holy Eucharist Is Required.";

        /// <summary>The date of the first holy eucharist is after today.</summary>
        public const string EucharistDateInFuture = "Date Of Holy Eucharist Cannot Be In The Future.";

        /// <summary>The date of the first reconciliation is after the date of the holy eucharist.</summary>
        public const string ReconciliationAfterEucharist = "Date Of Reconciliation Cannot Be After The Date Of Holy Eucharist.";

        /// <summary>The parish types its codes and no confirmation id was given.</summary>
        public const string ConfirmationCodeRequired = "Confirmation Id Is Required.";

        /// <summary>The confirmation id is longer than its column.</summary>
        public const string ConfirmationCodeTooLong = "Confirmation Id Must Be 20 Characters Or Fewer.";

        /// <summary>The confirmation id is used by a live entry of the parish.</summary>
        public const string ConfirmationCodeExists = "A Confirmation With This Id Already Exists.";

        /// <summary>The member already has a live confirmation entry.</summary>
        public const string ConfirmationMemberTaken = "This Member Already Has A Confirmation Entry.";

        /// <summary>The confirmation identifier is missing.</summary>
        public const string ConfirmationInvalid = "The Selected Confirmation Is Not Valid.";

        /// <summary>The date of the confirmation is empty.</summary>
        public const string ConfirmationDateRequired = "Date Of Confirmation Is Required.";

        /// <summary>The date of the confirmation is after today.</summary>
        public const string ConfirmationDateInFuture = "Date Of Confirmation Cannot Be In The Future.";

        /// <summary>The confirmation name is longer than its column.</summary>
        public const string ConfirmationNameTooLong = "Confirmation Name Must Be 100 Characters Or Fewer.";

        /// <summary>The sponsor's name is longer than its column.</summary>
        public const string SponsorNameTooLong = "Sponsor Name Must Be 150 Characters Or Fewer.";

        /// <summary>The parish types its codes and no matrimony id was given.</summary>
        public const string MatrimonyCodeRequired = "Matrimony Id Is Required.";

        /// <summary>The typed matrimony id is longer than its column.</summary>
        public const string MatrimonyCodeTooLong = "Matrimony Id Must Be 20 Characters Or Fewer.";

        /// <summary>The matrimony id is used by a live entry of the parish.</summary>
        public const string MatrimonyCodeExists = "A Matrimony Entry With This Id Already Exists.";

        /// <summary>The groom or the bride already has a live matrimony entry with the same marriage date.</summary>
        public const string MatrimonyMemberTaken = "The Groom Or The Bride Already Has A Matrimony Entry On This Date.";

        /// <summary>The matrimony identifier is not valid.</summary>
        public const string MatrimonyInvalid = "The Selected Matrimony Entry Is Not Valid.";

        /// <summary>The same member was chosen as the groom and the bride.</summary>
        public const string MatrimonySameMember = "The Groom And The Bride Cannot Be The Same Member.";

        /// <summary>A spouse linked to a member has no baptism (neither a live entry nor a baptism date on the sacrament summary).</summary>
        public const string SpouseBaptismRequired = "The Groom Or The Bride Has No Baptism Entry Or Baptism Date.";

        /// <summary>The date of the marriage is missing.</summary>
        public const string MarriageDateRequired = "Date Of Marriage Is Required.";

        /// <summary>The date of the marriage is after today.</summary>
        public const string MarriageDateInFuture = "Date Of Marriage Cannot Be In The Future.";

        /// <summary>The groom's first name is missing.</summary>
        public const string GroomFirstNameRequired = "Groom First Name Is Required.";

        /// <summary>The groom's last name is missing.</summary>
        public const string GroomLastNameRequired = "Groom Last Name Is Required.";

        /// <summary>The bride's first name is missing.</summary>
        public const string BrideFirstNameRequired = "Bride First Name Is Required.";

        /// <summary>The bride's last name is missing.</summary>
        public const string BrideLastNameRequired = "Bride Last Name Is Required.";

        /// <summary>A spouse's date of birth is not before the date of the marriage.</summary>
        public const string SpouseBirthAfterMarriage = "A Date Of Birth Must Be Before The Date Of Marriage.";

        /// <summary>The first witness's name is missing.</summary>
        public const string FirstWitnessRequired = "Witness 1 Is Required.";

        /// <summary>The second witness's name is missing.</summary>
        public const string SecondWitnessRequired = "Witness 2 Is Required.";

        /// <summary>The parish types its codes and no anointing id was given.</summary>
        public const string AnointingCodeRequired = "Anointing Id Is Required.";

        /// <summary>The typed anointing id is longer than its column.</summary>
        public const string AnointingCodeTooLong = "Anointing Id Must Be 20 Characters Or Fewer.";

        /// <summary>The anointing id is used by a live entry of the parish.</summary>
        public const string AnointingCodeExists = "An Anointing Of The Sick Entry With This Id Already Exists.";

        /// <summary>The member already has a live anointing entry on the date.</summary>
        public const string AnointingMemberTaken = "This Member Already Has An Anointing Of The Sick Entry On This Date.";

        /// <summary>The anointing identifier is not valid.</summary>
        public const string AnointingInvalid = "The Selected Anointing Of The Sick Entry Is Not Valid.";

        /// <summary>The date of the anointing is missing.</summary>
        public const string AnointingDateRequired = "Date Of Anointing Is Required.";

        /// <summary>The date of the anointing is after today.</summary>
        public const string AnointingDateInFuture = "Date Of Anointing Cannot Be In The Future.";

        /// <summary>The date of the Mass is after today.</summary>
        public const string MassDateInFuture = "Date Of The Mass Cannot Be In The Future.";

        /// <summary>The parish or hospital is longer than its column.</summary>
        public const string AnointingLocationTooLong = "Parish Or Hospital Must Be 150 Characters Or Fewer.";

        /// <summary>The parish types its codes and no funeral id was given.</summary>
        public const string FuneralCodeRequired = "Funeral Id Is Required.";

        /// <summary>The typed funeral id is longer than its column.</summary>
        public const string FuneralCodeTooLong = "Funeral Id Must Be 20 Characters Or Fewer.";

        /// <summary>The funeral id is used by a live entry of the parish.</summary>
        public const string FuneralCodeExists = "A Funeral Entry With This Id Already Exists.";

        /// <summary>The member already has a live funeral entry.</summary>
        public const string FuneralMemberTaken = "This Member Already Has A Funeral Entry.";

        /// <summary>The funeral identifier is not valid.</summary>
        public const string FuneralInvalid = "The Selected Funeral Entry Is Not Valid.";

        /// <summary>The date of death is missing.</summary>
        public const string DeathDateRequired = "Date Of Death Is Required.";

        /// <summary>The date of death is after today.</summary>
        public const string DeathDateInFuture = "Date Of Death Cannot Be In The Future.";

        /// <summary>The place of death is missing.</summary>
        public const string PlaceOfDeathRequired = "Place Of Death Is Required.";

        /// <summary>The date of burial is missing.</summary>
        public const string BurialDateRequired = "Date Of Burial Is Required.";

        /// <summary>The date of burial is after today.</summary>
        public const string BurialDateInFuture = "Date Of Burial Cannot Be In The Future.";

        /// <summary>The date of burial is before the date of death.</summary>
        public const string BurialBeforeDeath = "Date Of Burial Cannot Be Before The Date Of Death.";

        /// <summary>The place of death, cause of death, spouse or burial place is longer than its column.</summary>
        public const string FuneralTextTooLong = "Place, Cause, Spouse And Burial Place Must Be 150 Characters Or Fewer.";

        /// <summary>A register upload has more rows than the limit.</summary>
        public const string ImportTooManySacramentRows = "An Upload Can Have At Most 2,000 Rows.";

        /// <summary>The member id of an import row is not a live member of the parish.</summary>
        public const string ImportMemberCodeUnknown = "No Live Member Of The Parish Has This Member Id.";

        /// <summary>The bride's member id of a matrimony import row is not a live member of the parish.</summary>
        public const string ImportBrideMemberCodeUnknown = "No Live Member Of The Parish Has The Bride Member Id.";

        /// <summary>The member of an import row already has an entry of the register, or is on another row of the file.</summary>
        public const string ImportMemberTaken = "The Member Already Has An Entry Of This Register, Or Appears On Another Row Of The File.";

        /// <summary>The date of the sacrament of an import row is not a date.</summary>
        public const string ImportSacramentDateInvalid = "The Date Of The Sacrament Must Be A Date In The Format YYYY-MM-DD.";

        /// <summary>The date of reconciliation of an eucharist import row is not a date, or is after the eucharist.</summary>
        public const string ImportReconciliationDateInvalid = "Date Of Reconciliation Must Be A Date In The Format YYYY-MM-DD, Not After The Date Of Holy Eucharist.";

        /// <summary>The father or the mother of a baptism import row is missing.</summary>
        public const string ImportParentsRequired = "Father Name And Mother Name Are Required.";

        /// <summary>A value of an import row is longer than its column.</summary>
        public const string ImportTextTooLong = "A Value Is Longer Than Its Column Allows.";

        /// <summary>A witness of a matrimony import row is missing.</summary>
        public const string ImportWitnessRequired = "Witness 1 And Witness 2 Are Required.";

        /// <summary>The bride's first or last name of a matrimony import row is missing.</summary>
        public const string ImportBrideNameRequired = "Bride First Name And Last Name Are Required.";

        /// <summary>The notification identifier is not valid.</summary>
        public const string NotificationInvalid = "The Selected Notification Is Not Valid.";

        /// <summary>A register request was saved.</summary>
        public const string SacramentRequestSent = "Request Sent Successfully.";

        /// <summary>A register request was approved.</summary>
        public const string SacramentRequestApproved = "Request Approved Successfully.";

        /// <summary>A register request was rejected.</summary>
        public const string SacramentRequestRejected = "Request Rejected Successfully.";

        /// <summary>An open request exists for the entry.</summary>
        public const string SacramentRequestOpen = "A Request For This Entry Is Already Open.";

        /// <summary>The request was already approved or rejected.</summary>
        public const string SacramentRequestDecided = "This Request Was Already Approved Or Rejected.";

        /// <summary>The request identifier is not valid.</summary>
        public const string SacramentRequestInvalid = "The Selected Request Is Not Valid.";

        /// <summary>The entry identifier of a request is not valid.</summary>
        public const string SacramentRequestEntryInvalid = "The Selected Entry Is Not Valid.";

        /// <summary>What a request asks for is not a certificate or a correction.</summary>
        public const string RequestForInvalid = "Request For Must Be Certificate Or Correction.";

        /// <summary>The reason of a request is missing.</summary>
        public const string RequestReasonRequired = "Request Reason Is Required.";

        /// <summary>The reason of a request is longer than its column.</summary>
        public const string RequestReasonTooLong = "Request Reason Must Be 500 Characters Or Fewer.";

        /// <summary>The reason of a rejection is missing.</summary>
        public const string RejectionReasonRequired = "A Reason For The Rejection Is Required.";

        /// <summary>The note of a decision is longer than its column.</summary>
        public const string DecisionNoteTooLong = "The Note Must Be 500 Characters Or Fewer.";

        /// <summary>The register filter is not 1 to 5.</summary>
        public const string RequestKindInvalid = "The Register Is Not Valid.";

        /// <summary>The status filter is not 1 to 3.</summary>
        public const string RequestStatusInvalid = "The Status Is Not Valid.";

        /// <summary>A public registration was saved.</summary>
        public const string RegistrationSubmitted = "Registration Sent Successfully. The Parish Will Contact You.";

        /// <summary>The registration key is missing or unknown.</summary>
        public const string RegistrationLinkInvalid = "This Registration Link Is Not Valid.";

        /// <summary>The parish's registration switch is off.</summary>
        public const string RegistrationClosed = "Online Registration Is Closed For This Parish.";

        /// <summary>A live family or a waiting registration has the e-mail.</summary>
        public const string RegistrationEmailExists = "A Family Or A Waiting Registration With This Email Already Exists.";

        /// <summary>The e-mail of a member registration is missing.</summary>
        public const string RegistrationEmailRequired = "Email Is Required.";

        /// <summary>A registration was approved.</summary>
        public const string RegistrationApproved = "Registration Approved Successfully.";

        /// <summary>A registration was rejected.</summary>
        public const string RegistrationRejected = "Registration Rejected Successfully.";

        /// <summary>The registration was already approved or rejected.</summary>
        public const string RegistrationDecided = "This Registration Was Already Approved Or Rejected.";

        /// <summary>The registration identifier is not valid.</summary>
        public const string RegistrationInvalid = "The Selected Registration Is Not Valid.";

        /// <summary>The generated family or member id of an approval is already used by a typed one.</summary>
        public const string RegistrationCodeTaken = "The Next Generated Id Is Already Used. Approve Again To Use The Following Id.";

        /// <summary>The reason of a rejection is longer than its column.</summary>
        public const string RegistrationReasonTooLong = "The Reason Must Be 500 Characters Or Fewer.";

        /// <summary>The kind filter is not 1 or 2.</summary>
        public const string RegistrationKindInvalid = "The Registration Type Is Not Valid.";

        /// <summary>The public page was asked too often from one address.</summary>
        public const string TooManyRequests = "Too Many Requests. Try Again In A Minute.";

        /// <summary>The name of a ministry is missing.</summary>
        public const string MinistryNameRequired = "Name Is Required.";

        /// <summary>The name of a ministry is longer than its column.</summary>
        public const string MinistryNameTooLong = "Name Must Be 100 Characters Or Fewer.";

        /// <summary>The description of a ministry is longer than its column.</summary>
        public const string DescriptionTooLong = "Description Must Be 500 Characters Or Fewer.";

        /// <summary>A council of the parish has the name.</summary>
        public const string CouncilNameExists = "Council Name Already Exists.";

        /// <summary>An association of the parish has the name.</summary>
        public const string AssociationNameExists = "Association Name Already Exists.";

        /// <summary>A community of the parish has the name.</summary>
        public const string CommunityNameExists = "Community Name Already Exists.";

        /// <summary>The ministry identifier is not valid.</summary>
        public const string MinistryInvalid = "The Selected Ministry Is Not Valid.";

        /// <summary>The member row identifier is not valid.</summary>
        public const string MinistryMemberInvalid = "The Selected Ministry Member Is Not Valid.";

        /// <summary>The members of an inactive ministry are read only.</summary>
        public const string MinistryInactive = "This Ministry Is Inactive, So Its Members Cannot Be Changed.";

        /// <summary>The date of joining is missing.</summary>
        public const string JoiningDateRequired = "Date Of Joining Is Required.";

        /// <summary>The date of joining is in the future.</summary>
        public const string JoiningDateInFuture = "Date Of Joining Cannot Be In The Future.";

        /// <summary>The date of joining is before the establishment date of the ministry.</summary>
        public const string JoiningBeforeEstablishment = "Date Of Joining Cannot Be Before The Establishment Date.";

        /// <summary>The exit date is in the future.</summary>
        public const string ExitDateInFuture = "Date Of Exit Cannot Be In The Future.";

        /// <summary>The exit date is before the date of joining.</summary>
        public const string ExitBeforeJoining = "Date Of Exit Cannot Be Before The Date Of Joining.";

        /// <summary>The Exit status needs the exit date.</summary>
        public const string ExitDateRequired = "Date Of Exit Is Required When The Status Is Exit.";

        /// <summary>An exit date is given with another status.</summary>
        public const string ExitDateNotAllowed = "Date Of Exit Is Allowed Only When The Status Is Exit.";

        /// <summary>The name of a base community is missing.</summary>
        public const string BaseCommunityNameRequired = "Name Is Required.";

        /// <summary>The name of a base community is longer than its column.</summary>
        public const string BaseCommunityNameTooLong = "Name Must Be 100 Characters Or Fewer.";

        /// <summary>A base community of the parish has the name.</summary>
        public const string BaseCommunityNameExists = "Base Community Name Already Exists.";

        /// <summary>The area covered is missing.</summary>
        public const string AreaCoveredRequired = "Area Covered Is Required.";

        /// <summary>The area covered is longer than its column.</summary>
        public const string AreaCoveredTooLong = "Area Covered Must Be 250 Characters Or Fewer.";

        /// <summary>The president is not the head of a family of the base community.</summary>
        public const string BaseCommunityPresidentInvalid = "The President Must Be The Head Of A Family Of This Base Community.";

        /// <summary>A base community still has families.</summary>
        public const string BaseCommunityHasFamilies = "This Base Community Cannot Be Deleted While Families Belong To It.";

        /// <summary>The base community identifier is not valid, or the community cannot be chosen.</summary>
        public const string BaseCommunityInvalid = "The Selected Base Community Is Not Valid.";

        /// <summary>The name of a program is missing.</summary>
        public const string ProgramNameRequired = "Name Is Required.";

        /// <summary>The name of a program is longer than its column.</summary>
        public const string ProgramNameTooLong = "Name Must Be 100 Characters Or Fewer.";

        /// <summary>A program of the parish has the name.</summary>
        public const string ProgramNameExists = "Program Name Already Exists.";

        /// <summary>The program identifier is not valid.</summary>
        public const string ProgramInvalid = "The Selected Program Is Not Valid.";

        /// <summary>The title of an activity is missing.</summary>
        public const string ActivityTitleRequired = "Title Is Required.";

        /// <summary>The title of an activity is longer than its column.</summary>
        public const string ActivityTitleTooLong = "Title Must Be 100 Characters Or Fewer.";

        /// <summary>The date and start time of an activity are missing.</summary>
        public const string ActivityStartRequired = "Date And Start Time Is Required.";

        /// <summary>The scope or objective is longer than its column.</summary>
        public const string ActivityScopeTooLong = "Scope Or Objective Must Be 2000 Characters Or Fewer.";

        /// <summary>The sponsor is longer than its column.</summary>
        public const string ActivitySponsorTooLong = "Sponsored By Must Be 50 Characters Or Fewer.";

        /// <summary>A number of participants is out of range.</summary>
        public const string ActivityParticipantsInvalid = "Participants Must Be A Number From 0 To 9999.";

        /// <summary>The expenses are out of range.</summary>
        public const string ActivityExpensesInvalid = "Expenses Must Be An Amount From 0 With At Most 14 Digits And 2 Decimals.";

        /// <summary>The results are longer than their column.</summary>
        public const string ActivityResultsTooLong = "Results Achieved Must Be 2000 Characters Or Fewer.";

        /// <summary>No organiser was chosen.</summary>
        public const string ActivityOrganizerRequired = "Headed By Is Required.";

        /// <summary>Too many organisers were chosen.</summary>
        public const string ActivityOrganizersTooMany = "At Most 50 Organizers Can Be Chosen.";

        /// <summary>An organiser id is not valid or does not belong to the parent.</summary>
        public const string ActivityOrganizerInvalid = "A Selected Organizer Does Not Belong To This Activity.";

        /// <summary>The parent has an activity with the title on that day.</summary>
        public const string ActivityExists = "An Activity With This Title Already Exists On This Day.";

        /// <summary>The parent is inactive, so its activities are read only.</summary>
        public const string ActivityParentInactive = "This Group Is Inactive, So Its Activities Cannot Be Changed.";

        /// <summary>The activity starts before the parent's establishment date.</summary>
        public const string ActivityBeforeEstablishment = "The Activity Cannot Start Before The Establishment Date.";

        /// <summary>The parent identifier of an activity is not valid.</summary>
        public const string ActivityParentInvalid = "The Selected Group Is Not Valid.";

        /// <summary>The activity identifier is not valid.</summary>
        public const string ActivityInvalid = "The Selected Activity Is Not Valid.";

        /// <summary>The calendar range is missing, reversed or too long.</summary>
        public const string ActivityCalendarRangeInvalid = "Choose A Date Range Of At Most 62 Days.";

        /// <summary>The meeting name is missing.</summary>
        public const string MeetingNameRequired = "Meeting Name Is Required.";

        /// <summary>The meeting name is longer than its column.</summary>
        public const string MeetingNameTooLong = "Meeting Name Must Be 100 Characters Or Fewer.";

        /// <summary>The venue is longer than its column.</summary>
        public const string MeetingVenueTooLong = "Venue Must Be 100 Characters Or Fewer.";

        /// <summary>The number of attendees is missing.</summary>
        public const string MeetingAttendeesRequired = "Attendees Is Required.";

        /// <summary>The number of attendees is out of range.</summary>
        public const string MeetingAttendeesInvalid = "Attendees Must Be A Number From 0 To 9999.";

        /// <summary>The start of a meeting is missing.</summary>
        public const string MeetingStartRequired = "Start Date And Time Is Required.";

        /// <summary>The end of a meeting is missing.</summary>
        public const string MeetingEndRequired = "End Date And Time Is Required.";

        /// <summary>The end of a meeting is before its start.</summary>
        public const string MeetingEndBeforeStart = "End Date And Time Cannot Be Before The Start Date And Time.";

        /// <summary>The agenda is too long.</summary>
        public const string MeetingAgendaTooLong = "Agenda Must Be 20000 Characters Or Fewer.";

        /// <summary>The proceedings are too long.</summary>
        public const string MeetingProceedingsTooLong = "Proceedings Must Be 20000 Characters Or Fewer.";

        /// <summary>The remarks are too long.</summary>
        public const string MeetingRemarksTooLong = "Remarks Must Be 20000 Characters Or Fewer.";

        /// <summary>A meeting has too many action items.</summary>
        public const string MeetingActionItemsTooMany = "At Most 50 Action Items Can Be Added.";

        /// <summary>An action item has no text.</summary>
        public const string MeetingActionItemRequired = "Action Item Is Required.";

        /// <summary>An action item is longer than its column.</summary>
        public const string MeetingActionItemTooLong = "Action Item Must Be 100 Characters Or Fewer.";

        /// <summary>An action item has no responsible person.</summary>
        public const string MeetingResponsibleRequired = "Responsible Person Is Required.";

        /// <summary>An action item has no deadline.</summary>
        public const string MeetingDeadlineRequired = "Deadline Is Required.";

        /// <summary>A responsible person is not an active member of the ministry.</summary>
        public const string MeetingResponsibleInvalid = "A Responsible Person Is Not An Active Member Of This Group.";

        /// <summary>The ministry has a meeting with the name.</summary>
        public const string MeetingExists = "A Meeting With This Name Already Exists.";

        /// <summary>The ministry is inactive: its meetings are read only.</summary>
        public const string MeetingMinistryInactive = "This Group Is Inactive, So Its Meetings Cannot Be Changed.";

        /// <summary>The meeting starts before the establishment date of the ministry.</summary>
        public const string MeetingBeforeEstablishment = "The Meeting Cannot Start Before The Establishment Date.";

        /// <summary>The ministry identifier of a meeting is not valid.</summary>
        public const string MeetingMinistryInvalid = "The Selected Group Is Not Valid.";

        /// <summary>The meeting identifier is not valid.</summary>
        public const string MeetingInvalid = "The Selected Meeting Is Not Valid.";

        /// <summary>No attachment file was sent.</summary>
        public const string MeetingAttachmentRequired = "A PDF File Is Required.";

        /// <summary>The attachment is larger than allowed.</summary>
        public const string MeetingAttachmentTooLarge = "A PDF File Must Be 3 MB Or Smaller.";

        /// <summary>The attachment is not a PDF file.</summary>
        public const string MeetingAttachmentInvalidType = "Please Upload Only PDF Files.";

        /// <summary>The attachment's file name is longer than its column.</summary>
        public const string MeetingAttachmentNameTooLong = "The File Name Must Be 255 Characters Or Fewer.";

        /// <summary>The meeting already has the most attachments allowed.</summary>
        public const string MeetingAttachmentLimitReached = "A Meeting Can Have At Most 5 PDF Files.";

        /// <summary>The attachment identifier is not valid.</summary>
        public const string MeetingAttachmentInvalid = "The Selected Attachment Is Not Valid.";

        /// <summary>The ministry identifier of a Groups query is not valid.</summary>
        public const string MyMinistryInvalid = "The Selected Group Is Not Valid.";

        /// <summary>The title of a daily reading is missing.</summary>
        public const string DailyReadingTitleRequired = "Title Is Required.";

        /// <summary>The title of a daily reading is longer than its column.</summary>
        public const string DailyReadingTitleTooLong = "Title Must Be 50 Characters Or Fewer.";

        /// <summary>The date of a daily reading is missing.</summary>
        public const string DailyReadingDateRequired = "Date Of Reading Is Required.";

        /// <summary>The book of a daily reading is missing.</summary>
        public const string DailyReadingBookRequired = "Book Name Is Required.";

        /// <summary>The book of a daily reading is longer than its column.</summary>
        public const string DailyReadingBookTooLong = "Book Name Must Be 50 Characters Or Fewer.";

        /// <summary>The Bible verse of a daily reading is missing.</summary>
        public const string DailyReadingVerseRequired = "Bible Verse Is Required.";

        /// <summary>The Bible verse of a daily reading is longer than its column.</summary>
        public const string DailyReadingVerseTooLong = "Bible Verse Must Be 15 Characters Or Fewer.";

        /// <summary>The reference of a daily reading is longer than its column.</summary>
        public const string DailyReadingReferenceTooLong = "Reference Must Be 50 Characters Or Fewer.";

        /// <summary>The content of a daily reading is missing.</summary>
        public const string DailyReadingContentRequired = "Content Is Required.";

        /// <summary>The content of a daily reading is too long.</summary>
        public const string DailyReadingContentTooLong = "Content Must Be 20000 Characters Or Fewer.";

        /// <summary>The daily reading identifier is not valid.</summary>
        public const string DailyReadingInvalid = "The Selected Reading Is Not Valid.";

        /// <summary>The parish has a daily reading with the title.</summary>
        public const string DailyReadingTitleExists = "A Reading With This Title Already Exists.";

        /// <summary>The song name is missing.</summary>
        public const string SongTitleRequired = "Song Name Is Required.";

        /// <summary>The song name is longer than its column.</summary>
        public const string SongTitleTooLong = "Song Name Must Be 50 Characters Or Fewer.";

        /// <summary>The song category is missing.</summary>
        public const string SongCategoryRequired = "Category Is Required.";

        /// <summary>The song link is missing.</summary>
        public const string SongLinkRequired = "Song Link Is Required.";

        /// <summary>The song link is not an absolute http or https address.</summary>
        public const string SongLinkInvalid = "Song Link Must Be A Valid Web Address.";

        /// <summary>The song link is longer than its column.</summary>
        public const string SongLinkTooLong = "Song Link Must Be 1000 Characters Or Fewer.";

        /// <summary>The lyrics are too long.</summary>
        public const string SongLyricsTooLong = "Lyrics Must Be 20000 Characters Or Fewer.";

        /// <summary>The new category name is missing.</summary>
        public const string SongCategoryNameRequired = "Category Name Is Required.";

        /// <summary>The new category name is longer than its column.</summary>
        public const string SongCategoryNameTooLong = "Category Name Must Be 100 Characters Or Fewer.";

        /// <summary>The song identifier is not valid.</summary>
        public const string SongInvalid = "The Selected Song Is Not Valid.";

        /// <summary>The parish has a song with the name.</summary>
        public const string SongTitleExists = "A Song With This Name Already Exists.";

        /// <summary>The parish has a song category with the name.</summary>
        public const string SongCategoryExists = "This Category Already Exists.";

        /// <summary>The song category is not of the parish.</summary>
        public const string SongCategoryInvalid = "The Selected Category Is Not Valid.";

        /// <summary>A worship schedule item uses the song.</summary>
        public const string SongInUse = "This Song Is Used By A Worship Schedule And Cannot Be Deleted.";
    }

    /// <summary>
    /// Log templates written by the Parish service.
    /// </summary>
    public static class ParishLogMessages
    {
        /// <summary>Sign-in failed with an exception.</summary>
        public const string SignInFailed = "Error while signing in";

        /// <summary>A role switch failed with an exception.</summary>
        public const string SwitchRoleFailed = "Error while switching the role of user {UserId}";

        /// <summary>Loading the session failed with an exception.</summary>
        public const string GetSessionFailed = "Error while loading the session of user {UserId}";

        /// <summary>A password change failed with an exception.</summary>
        public const string ChangePasswordFailed = "Error while changing the password of user {UserId}";

        /// <summary>The access check failed with an exception.</summary>
        public const string AccessCheckFailed = "Error while checking the access of user {UserId} to feature {FeatureId}";

        /// <summary>An action was refused for lack of rights.</summary>
        public const string AccessDenied = "User {UserId} with role {RoleId} was refused feature {FeatureId} (write {RequiresWrite})";

        /// <summary>Reading the roles of a parish for the User Rights screen failed with an exception.</summary>
        public const string GetRightRolesFailed = "Error while reading the roles of parish {ParishId} for user {UserId}";

        /// <summary>Reading the rights of a role failed with an exception.</summary>
        public const string GetRightsFailed = "Error while reading the rights of role {RoleId} in parish {ParishId} for user {UserId}";

        /// <summary>Saving the rights of a role failed with an exception.</summary>
        public const string SaveRightsFailed = "Error while saving the rights of role {RoleId} in parish {ParishId} by user {UserId}";

        /// <summary>Reading a Data Acquisition list failed with an exception.</summary>
        public const string GetSupportDataFailed = "Error while reading the Data Acquisition list {SupportDataId} of parish {ParishId} for user {UserId}";

        /// <summary>Reading one Data Acquisition row failed with an exception.</summary>
        public const string GetSupportDataByIdFailed = "Error while reading Data Acquisition row {Id} of list {SupportDataId} in parish {ParishId}";

        /// <summary>Reading the study level options failed with an exception.</summary>
        public const string GetStudyLevelOptionsFailed = "Error while reading the study levels of parish {ParishId}";

        /// <summary>Adding a Data Acquisition row failed with an exception.</summary>
        public const string SaveSupportDataFailed = "Error while adding a row to Data Acquisition list {SupportDataId} of parish {ParishId} by user {UserId}";

        /// <summary>Updating a Data Acquisition row failed with an exception.</summary>
        public const string UpdateSupportDataFailed = "Error while updating Data Acquisition row {Id} of list {SupportDataId} by user {UserId}";

        /// <summary>Deleting a Data Acquisition row failed with an exception.</summary>
        public const string DeleteSupportDataFailed = "Error while deleting Data Acquisition row {Id} of list {SupportDataId} by user {UserId}";

        /// <summary>Reading the General Settings failed with an exception.</summary>
        public const string GetSettingFailed = "Error while reading the settings of parish {ParishId}";

        /// <summary>Saving the General Settings failed with an exception.</summary>
        public const string SaveSettingFailed = "Error while saving the settings of parish {ParishId} by user {UserId}";

        /// <summary>Reading a banner image failed with an exception.</summary>
        public const string GetBannerFailed = "Error while reading banner {BannerId} of parish {ParishId}";

        /// <summary>A banner row names a file that is not in the banner folder.</summary>
        public const string BannerFileMissing = "The file of banner {BannerId} of parish {ParishId} is missing from the file folder";

        /// <summary>Storing or recording a banner failed with an exception.</summary>
        public const string SaveBannerFailed = "Error while adding a banner to parish {ParishId} by user {UserId}";

        /// <summary>Deleting a banner failed with an exception.</summary>
        public const string DeleteBannerFailed = "Error while deleting banner {BannerId} of parish {ParishId}";

        /// <summary>A banner file that no row names any more could not be removed.</summary>
        public const string BannerCleanupFailed = "The banner file {FileName} could not be removed";

        /// <summary>Reading the profile failed with an exception.</summary>
        public const string GetProfileFailed = "Error while reading the profile of user {UserId}";

        /// <summary>Reading the country and state options failed with an exception.</summary>
        public const string GetProfileOptionsFailed = "Error while reading the contact options for user {UserId}";

        /// <summary>Reading the photo failed with an exception.</summary>
        public const string GetPhotoFailed = "Error while reading the photo of user {UserId}";

        /// <summary>The profile names a photo file that is not in the photo folder.</summary>
        public const string PhotoFileMissing = "The photo file of user {UserId} is missing from the file folder";

        /// <summary>Storing or recording a photo failed with an exception.</summary>
        public const string UploadPhotoFailed = "Error while uploading the photo of user {UserId}";

        /// <summary>Saving the contact details failed with an exception.</summary>
        public const string UpdateContactFailed = "Error while saving the contact details of user {UserId}";

        /// <summary>Removing the photo failed with an exception.</summary>
        public const string RemovePhotoFailed = "Error while removing the photo of user {UserId}";

        /// <summary>A photo file that no row names any more could not be removed.</summary>
        public const string PhotoCleanupFailed = "The photo file {FileName} could not be removed";

        /// <summary>Reading the diocese of the parish failed with an exception.</summary>
        public const string GetDioceseFailed = "Error while reading the diocese of parish {ParishId}";

        /// <summary>Reading the vicariate of the parish failed with an exception.</summary>
        public const string GetVicariateFailed = "Error while reading the vicariate of parish {ParishId}";

        /// <summary>Reading the parish profile failed with an exception.</summary>
        public const string GetParishProfileFailed = "Error while reading the profile of parish {ParishId}";

        /// <summary>Reading the parish form lists failed with an exception.</summary>
        public const string GetParishOptionsFailed = "Error while reading the profile form lists of parish {ParishId}";

        /// <summary>Reading the logo failed with an exception.</summary>
        public const string GetLogoFailed = "Error while reading the logo of parish {ParishId}";

        /// <summary>The parish names a logo file that is not in the logo folder.</summary>
        public const string LogoFileMissing = "The logo file of parish {ParishId} is missing from the file folder";

        /// <summary>Reading the pastors failed with an exception.</summary>
        public const string GetPastorsFailed = "Error while reading the pastors of parish {ParishId}";

        /// <summary>Saving the parish profile failed with an exception.</summary>
        public const string UpdateParishProfileFailed = "Error while saving the profile of parish {ParishId} by user {UserId}";

        /// <summary>A logo file that no row names any more could not be removed.</summary>
        public const string LogoCleanupFailed = "The logo file {FileName} could not be removed";

        /// <summary>Reading the mission parish list failed with an exception.</summary>
        public const string GetMissionParishesFailed = "Error while reading the mission parishes of parish {ParishId}";

        /// <summary>Reading one mission parish failed with an exception.</summary>
        public const string GetMissionParishFailed = "Error while reading mission parish {Id} of parish {ParishId}";

        /// <summary>Reading the mission parish form lists failed with an exception.</summary>
        public const string GetMissionParishOptionsFailed = "Error while reading the mission parish form lists of parish {ParishId}";

        /// <summary>Adding a mission parish failed with an exception.</summary>
        public const string SaveMissionParishFailed = "Error while adding a mission parish to parish {ParishId} by user {UserId}";

        /// <summary>Updating a mission parish failed with an exception.</summary>
        public const string UpdateMissionParishFailed = "Error while updating mission parish {Id} by user {UserId}";

        /// <summary>Deleting a mission parish failed with an exception.</summary>
        public const string DeleteMissionParishFailed = "Error while deleting mission parish {Id} by user {UserId}";

        /// <summary>The families list could not be read.</summary>
        public const string GetFamiliesFailed = "Error while reading the families of parish {ParishId}";

        /// <summary>A family could not be read.</summary>
        public const string GetFamilyFailed = "Error while reading family {Id} of parish {ParishId}";

        /// <summary>The family form lists could not be read.</summary>
        public const string GetFamilyOptionsFailed = "Error while reading the family options of parish {ParishId}";

        /// <summary>A family could not be added.</summary>
        public const string SaveFamilyFailed = "Error while adding a family to parish {ParishId} by user {UserId}";

        /// <summary>A family could not be updated.</summary>
        public const string UpdateFamilyFailed = "Error while updating family {Id} by user {UserId}";

        /// <summary>A family could not be deleted.</summary>
        public const string DeleteFamilyFailed = "Error while deleting family {Id} by user {UserId}";

        /// <summary>A bulk update of families failed.</summary>
        public const string BulkUpdateFamiliesFailed = "Error while bulk updating families of parish {ParishId} by user {UserId}";

        /// <summary>The transfer targets could not be read.</summary>
        public const string GetTransferTargetsFailed = "Error while reading the transfer targets of parish {ParishId}";

        /// <summary>A family transfer failed.</summary>
        public const string TransferFamilyFailed = "Error while transferring family {FamilyId} by user {UserId}";

        /// <summary>The transfer history of a family could not be read.</summary>
        public const string GetFamilyHistoryFailed = "Error while reading the history of family {FamilyId} of parish {ParishId}";

        /// <summary>The members list could not be read.</summary>
        public const string GetMembersFailed = "Error while reading the members of parish {ParishId}";

        /// <summary>The archived members list could not be read.</summary>
        public const string GetArchivedMembersFailed = "Error while reading the archived members of parish {ParishId}";

        /// <summary>A member could not be read.</summary>
        public const string GetMemberFailed = "Error while reading member {Id} of parish {ParishId}";

        /// <summary>The member form lists could not be read.</summary>
        public const string GetMemberOptionsFailed = "Error while reading the member options of parish {ParishId}";

        /// <summary>The photo of a member could not be read.</summary>
        public const string GetMemberPhotoFailed = "Error while reading the photo of member {Id} of parish {ParishId}";

        /// <summary>The photo row of a member names a file that is not in the file folder.</summary>
        public const string MemberPhotoMissing = "The photo file of member {Id} is missing from the file folder";

        /// <summary>A member could not be added.</summary>
        public const string SaveMemberFailed = "Error while adding a member to parish {ParishId} by user {UserId}";

        /// <summary>A member could not be updated.</summary>
        public const string UpdateMemberFailed = "Error while updating member {Id} by user {UserId}";

        /// <summary>A member could not be deleted.</summary>
        public const string DeleteMemberFailed = "Error while deleting member {Id} by user {UserId}";

        /// <summary>A member could not be archived.</summary>
        public const string ArchiveMemberFailed = "Error while archiving member {Id} by user {UserId}";

        /// <summary>A member could not be restored.</summary>
        public const string RestoreMemberFailed = "Error while restoring member {Id} by user {UserId}";

        /// <summary>A stored member photo file could not be removed after a replacement, a removal or a refused save.</summary>
        public const string MemberPhotoCleanupFailed = "The photo file {FileName} could not be removed";

        /// <summary>Log text: the staff list could not be read.</summary>
        public const string GetStaffListFailed = "Error while reading the staff of parish {ParishId}";

        /// <summary>Log text: the archived staff list could not be read.</summary>
        public const string GetArchivedStaffFailed = "Error while reading the archived staff of parish {ParishId}";

        /// <summary>Log text: a staff member could not be read.</summary>
        public const string GetStaffFailed = "Error while reading staff member {Id} of parish {ParishId}";

        /// <summary>Log text: the staff options could not be read.</summary>
        public const string GetStaffOptionsFailed = "Error while reading the staff options of parish {ParishId}";

        /// <summary>Log text: the photo of a staff member could not be read.</summary>
        public const string GetStaffPhotoFailed = "Error while reading the photo of staff member {Id} of parish {ParishId}";

        /// <summary>Log text: the stored photo file of a staff member is missing.</summary>
        public const string StaffPhotoMissing = "The photo file of staff member {Id} is missing from the file folder";

        /// <summary>Log text: a staff member could not be added.</summary>
        public const string SaveStaffFailed = "Error while adding a staff member to parish {ParishId} by user {UserId}";

        /// <summary>Log text: a staff member could not be updated.</summary>
        public const string UpdateStaffFailed = "Error while updating staff member {Id} by user {UserId}";

        /// <summary>Log text: a staff member could not be deleted.</summary>
        public const string DeleteStaffFailed = "Error while deleting staff member {Id} by user {UserId}";

        /// <summary>Log text: a staff member could not be archived.</summary>
        public const string ArchiveStaffFailed = "Error while archiving staff member {Id} by user {UserId}";

        /// <summary>Log text: a staff member could not be restored.</summary>
        public const string RestoreStaffFailed = "Error while restoring staff member {Id} by user {UserId}";

        /// <summary>Log text: a stale staff photo file could not be removed.</summary>
        public const string StaffPhotoCleanupFailed = "The staff photo file {FileName} could not be removed";

        /// <summary>Log text: the notes of a staff member could not be read.</summary>
        public const string GetStaffNotesFailed = "Error while reading the notes of staff member {StaffId} of parish {ParishId}";

        /// <summary>Log text: a staff note could not be read.</summary>
        public const string GetStaffNoteFailed = "Error while reading staff note {Id} of parish {ParishId}";

        /// <summary>Log text: a staff note could not be added.</summary>
        public const string SaveStaffNoteFailed = "Error while adding a note on staff member {StaffId} by user {UserId}";

        /// <summary>Log text: a staff note could not be updated.</summary>
        public const string UpdateStaffNoteFailed = "Error while updating staff note {Id} by user {UserId}";

        /// <summary>Log text: a staff note could not be deleted.</summary>
        public const string DeleteStaffNoteFailed = "Error while deleting staff note {Id} by user {UserId}";

        /// <summary>The notes of a member could not be read.</summary>
        public const string GetNotesFailed = "Error while reading the notes of member {MemberId} of parish {ParishId}";

        /// <summary>A note could not be read.</summary>
        public const string GetNoteFailed = "Error while reading note {Id} of parish {ParishId}";

        /// <summary>A note could not be added.</summary>
        public const string SaveNoteFailed = "Error while adding a note on member {MemberId} by user {UserId}";

        /// <summary>A note could not be updated.</summary>
        public const string UpdateNoteFailed = "Error while updating note {Id} by user {UserId}";

        /// <summary>A note could not be deleted.</summary>
        public const string DeleteNoteFailed = "Error while deleting note {Id} by user {UserId}";

        /// <summary>Log text: the institutions could not be read.</summary>
        public const string GetInstitutionsFailed = "Error while reading the institutions of parish {ParishId}";

        /// <summary>Log text: an institution could not be read.</summary>
        public const string GetInstitutionFailed = "Error while reading institution {Id} of parish {ParishId}";

        /// <summary>Log text: the institution options could not be read.</summary>
        public const string GetInstitutionOptionsFailed = "Error while reading the institution options of parish {ParishId}";

        /// <summary>Log text: an institution could not be added.</summary>
        public const string SaveInstitutionFailed = "Error while adding an institution to parish {ParishId} by user {UserId}";

        /// <summary>Log text: an institution could not be updated.</summary>
        public const string UpdateInstitutionFailed = "Error while updating institution {Id} by user {UserId}";

        /// <summary>Log text: an institution could not be deleted.</summary>
        public const string DeleteInstitutionFailed = "Error while deleting institution {Id} by user {UserId}";

        /// <summary>Log text: the office bearers could not be read.</summary>
        public const string GetInstitutionMembersFailed = "Error while reading the office bearers of institution {InstitutionId} of parish {ParishId}";

        /// <summary>Log text: an office bearer could not be read.</summary>
        public const string GetInstitutionMemberFailed = "Error while reading office bearer {Id} of parish {ParishId}";

        /// <summary>Log text: the person picker could not be read.</summary>
        public const string SearchPeopleFailed = "Error while searching people of type {PersonType} of parish {ParishId}";

        /// <summary>Log text: an office bearer could not be added.</summary>
        public const string SaveInstitutionMemberFailed = "Error while adding an office bearer to institution {InstitutionId} by user {UserId}";

        /// <summary>Log text: an office bearer could not be updated.</summary>
        public const string UpdateInstitutionMemberFailed = "Error while updating office bearer {Id} by user {UserId}";

        /// <summary>Log text: an office bearer could not be removed.</summary>
        public const string DeleteInstitutionMemberFailed = "Error while removing office bearer {Id} by user {UserId}";

        /// <summary>Log text: an import template could not be built.</summary>
        public const string ImportTemplateFailed = "Error while building the {Import} import template of parish {ParishId}";

        /// <summary>Log text: the pending upload or its rows could not be read.</summary>
        public const string GetImportFailed = "Error while reading the pending {Import} import of parish {ParishId}";

        /// <summary>Log text: an upload could not be read or staged.</summary>
        public const string UploadImportFailed = "Error while staging a {Import} import of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a pending upload could not be confirmed.</summary>
        public const string ConfirmImportFailed = "Error while confirming {Import} import {BatchId} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a pending upload could not be discarded.</summary>
        public const string DiscardImportFailed = "Error while discarding the pending {Import} import of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the baptism register could not be read.</summary>
        public const string GetBaptismsFailed = "Error while reading the baptism register of parish {ParishId}";

        /// <summary>Log text: a baptism entry could not be read.</summary>
        public const string GetBaptismFailed = "Error while reading baptism {Id} of parish {ParishId}";

        /// <summary>Log text: the defaults of the baptism form could not be read.</summary>
        public const string GetBaptismOptionsFailed = "Error while reading the baptism options of parish {ParishId}";

        /// <summary>Log text: the data of a baptism certificate could not be read.</summary>
        public const string GetBaptismCertificateFailed = "Error while reading the certificate of baptism {Id} of parish {ParishId}";

        /// <summary>Log text: a baptism entry could not be added.</summary>
        public const string SaveBaptismFailed = "Error while adding a baptism to parish {ParishId} by user {UserId}";

        /// <summary>Log text: a baptism entry could not be updated.</summary>
        public const string UpdateBaptismFailed = "Error while updating baptism {Id} by user {UserId}";

        /// <summary>Log text: a baptism entry could not be deleted.</summary>
        public const string DeleteBaptismFailed = "Error while deleting baptism {Id} by user {UserId}";

        /// <summary>Log text: the member picker of a register form could not be read.</summary>
        public const string SearchSacramentMembersFailed = "Error while searching the members of parish {ParishId} for a register form";

        /// <summary>Log text: the member of a register form could not be read.</summary>
        public const string GetSacramentMemberFailed = "Error while reading member {MemberId} of parish {ParishId} for a register form";

        /// <summary>Log text: the holy eucharist register could not be read.</summary>
        public const string GetEucharistsFailed = "Error while reading the holy eucharist register of parish {ParishId}";

        /// <summary>Log text: a holy eucharist entry could not be read.</summary>
        public const string GetEucharistFailed = "Error while reading holy eucharist {Id} of parish {ParishId}";

        /// <summary>Log text: the holy eucharist form defaults could not be read.</summary>
        public const string GetEucharistOptionsFailed = "Error while reading the holy eucharist options of parish {ParishId}";

        /// <summary>Log text: a holy eucharist certificate could not be read.</summary>
        public const string GetEucharistCertificateFailed = "Error while reading the certificate of holy eucharist {Id} of parish {ParishId}";

        /// <summary>Log text: a holy eucharist entry could not be added.</summary>
        public const string SaveEucharistFailed = "Error while adding a holy eucharist entry to parish {ParishId} by user {UserId}";

        /// <summary>Log text: a holy eucharist entry could not be updated.</summary>
        public const string UpdateEucharistFailed = "Error while updating holy eucharist {Id} by user {UserId}";

        /// <summary>Log text: a holy eucharist entry could not be deleted.</summary>
        public const string DeleteEucharistFailed = "Error while deleting holy eucharist {Id} by user {UserId}";

        /// <summary>Log text: the confirmation register could not be read.</summary>
        public const string GetConfirmationsFailed = "Error while reading the confirmation register of parish {ParishId}";

        /// <summary>Log text: a confirmation entry could not be read.</summary>
        public const string GetConfirmationFailed = "Error while reading confirmation {Id} of parish {ParishId}";

        /// <summary>Log text: the confirmation form defaults could not be read.</summary>
        public const string GetConfirmationOptionsFailed = "Error while reading the confirmation options of parish {ParishId}";

        /// <summary>Log text: a confirmation certificate could not be read.</summary>
        public const string GetConfirmationCertificateFailed = "Error while reading the certificate of confirmation {Id} of parish {ParishId}";

        /// <summary>Log text: a confirmation entry could not be added.</summary>
        public const string SaveConfirmationFailed = "Error while adding a confirmation entry to parish {ParishId} by user {UserId}";

        /// <summary>Log text: a confirmation entry could not be updated.</summary>
        public const string UpdateConfirmationFailed = "Error while updating confirmation {Id} by user {UserId}";

        /// <summary>Log text: a confirmation entry could not be deleted.</summary>
        public const string DeleteConfirmationFailed = "Error while deleting confirmation {Id} by user {UserId}";

        /// <summary>Log text: the matrimony register could not be read.</summary>
        public const string GetMatrimoniesFailed = "Error while reading the matrimony register of parish {ParishId}";

        /// <summary>Log text: a matrimony entry could not be read.</summary>
        public const string GetMatrimonyFailed = "Error while reading matrimony {Id} of parish {ParishId}";

        /// <summary>Log text: the matrimony form defaults could not be read.</summary>
        public const string GetMatrimonyOptionsFailed = "Error while reading the matrimony options of parish {ParishId}";

        /// <summary>Log text: a matrimony certificate could not be read.</summary>
        public const string GetMatrimonyCertificateFailed = "Error while reading the certificate of matrimony {Id} of parish {ParishId}";

        /// <summary>Log text: a matrimony entry could not be added.</summary>
        public const string SaveMatrimonyFailed = "Error while adding a matrimony entry to parish {ParishId} by user {UserId}";

        /// <summary>Log text: a matrimony entry could not be updated.</summary>
        public const string UpdateMatrimonyFailed = "Error while updating matrimony {Id} by user {UserId}";

        /// <summary>Log text: a matrimony entry could not be deleted.</summary>
        public const string DeleteMatrimonyFailed = "Error while deleting matrimony {Id} by user {UserId}";

        /// <summary>Log text: the anointing of the sick register could not be read.</summary>
        public const string GetAnointingsFailed = "Error while reading the anointing of the sick register of parish {ParishId}";

        /// <summary>Log text: a anointing of the sick entry could not be read.</summary>
        public const string GetAnointingFailed = "Error while reading anointing of the sick {Id} of parish {ParishId}";

        /// <summary>Log text: the anointing of the sick form defaults could not be read.</summary>
        public const string GetAnointingOptionsFailed = "Error while reading the anointing of the sick options of parish {ParishId}";

        /// <summary>Log text: a anointing of the sick entry could not be added.</summary>
        public const string SaveAnointingFailed = "Error while adding a anointing of the sick entry to parish {ParishId} by user {UserId}";

        /// <summary>Log text: a anointing of the sick entry could not be updated.</summary>
        public const string UpdateAnointingFailed = "Error while updating anointing of the sick {Id} by user {UserId}";

        /// <summary>Log text: a anointing of the sick entry could not be deleted.</summary>
        public const string DeleteAnointingFailed = "Error while deleting anointing of the sick {Id} by user {UserId}";

        /// <summary>Log text: the funeral register could not be read.</summary>
        public const string GetFuneralsFailed = "Error while reading the funeral register of parish {ParishId}";

        /// <summary>Log text: a funeral entry could not be read.</summary>
        public const string GetFuneralFailed = "Error while reading funeral {Id} of parish {ParishId}";

        /// <summary>Log text: the funeral form defaults could not be read.</summary>
        public const string GetFuneralOptionsFailed = "Error while reading the funeral options of parish {ParishId}";

        /// <summary>Log text: a death and burial certificate could not be read.</summary>
        public const string GetFuneralCertificateFailed = "Error while reading the certificate of funeral {Id} of parish {ParishId}";

        /// <summary>Log text: a funeral entry could not be added.</summary>
        public const string SaveFuneralFailed = "Error while adding a funeral entry to parish {ParishId} by user {UserId}";

        /// <summary>Log text: a funeral entry could not be updated.</summary>
        public const string UpdateFuneralFailed = "Error while updating funeral {Id} by user {UserId}";

        /// <summary>Log text: a funeral entry could not be deleted.</summary>
        public const string DeleteFuneralFailed = "Error while deleting funeral {Id} by user {UserId}";

        /// <summary>Log text: the notifications of a user could not be read.</summary>
        public const string GetNotificationsFailed = "Error while reading the notifications of user {UserId} of parish {ParishId}";

        /// <summary>Log text: notifications could not be marked read.</summary>
        public const string MarkNotificationReadFailed = "Error while marking notification {Id} read for user {UserId}";

        /// <summary>Log text: a notification could not be deleted.</summary>
        public const string DeleteNotificationFailed = "Error while deleting notification {Id} of user {UserId}";

        /// <summary>Log text: the register requests could not be read.</summary>
        public const string GetSacramentRequestsFailed = "Error while reading the register requests of parish {ParishId}";

        /// <summary>Log text: a register request could not be saved.</summary>
        public const string SaveSacramentRequestFailed = "Error while saving a request about entry {EntryId} by user {UserId}";

        /// <summary>Log text: a register request could not be decided.</summary>
        public const string DecideSacramentRequestFailed = "Error while deciding request {Id} by user {UserId}";

        /// <summary>Log text: the public registration page could not be read.</summary>
        public const string GetRegistrationFormFailed = "Error while reading the public registration page of a key";

        /// <summary>Log text: a public registration could not be saved.</summary>
        public const string SubmitRegistrationFailed = "Error while saving a public registration of kind {Kind}";

        /// <summary>Log text: the registrations of a parish could not be read.</summary>
        public const string GetRegistrationsFailed = "Error while reading the registrations of parish {ParishId}";

        /// <summary>Log text: a registration could not be decided.</summary>
        public const string DecideRegistrationFailed = "Error while deciding registration {Id} by user {UserId}";

        /// <summary>Log text: the ministries of a kind could not be read.</summary>
        public const string GetMinistriesFailed = "Error while reading the ministries of kind {Kind} of parish {ParishId}";

        /// <summary>Log text: a ministry could not be saved.</summary>
        public const string SaveMinistryFailed = "Error while saving a ministry of kind {Kind} by user {UserId}";

        /// <summary>Log text: a ministry could not be deleted.</summary>
        public const string DeleteMinistryFailed = "Error while deleting ministry {Id} of kind {Kind} by user {UserId}";

        /// <summary>Log text: the members of a ministry could not be read.</summary>
        public const string GetMinistryMembersFailed = "Error while reading the members of ministry {MinistryId} of kind {Kind}";

        /// <summary>Log text: a member of a ministry could not be saved.</summary>
        public const string SaveMinistryMemberFailed = "Error while saving a member of a ministry of kind {Kind} by user {UserId}";

        /// <summary>Log text: a member of a ministry could not be deleted.</summary>
        public const string DeleteMinistryMemberFailed = "Error while deleting member {Id} of a ministry of kind {Kind} by user {UserId}";

        /// <summary>Log text: the base communities could not be read.</summary>
        public const string GetBaseCommunitiesFailed = "Error while reading the base communities of parish {ParishId}";

        /// <summary>Log text: the families, members or presidents of a base community could not be read.</summary>
        public const string GetBaseCommunityPeopleFailed = "Error while reading the people of base community {Id} of parish {ParishId}";

        /// <summary>Log text: a base community could not be saved.</summary>
        public const string SaveBaseCommunityFailed = "Error while saving a base community of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a base community could not be deleted.</summary>
        public const string DeleteBaseCommunityFailed = "Error while deleting base community {Id} by user {UserId}";

        /// <summary>Log text: the programs could not be read.</summary>
        public const string GetProgramsFailed = "Error while reading the programs of parish {ParishId}";

        /// <summary>Log text: a program could not be saved.</summary>
        public const string SaveProgramFailed = "Error while saving a program of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a program could not be deleted.</summary>
        public const string DeleteProgramFailed = "Error while deleting program {Id} by user {UserId}";

        /// <summary>Log text: the activities, an activity, its options or the calendar could not be read.</summary>
        public const string GetActivitiesFailed = "Error while reading the activities of kind {Kind} of parish {ParishId}";

        /// <summary>Log text: an activity could not be saved.</summary>
        public const string SaveActivityFailed = "Error while saving an activity of kind {Kind} by user {UserId}";

        /// <summary>Log text: an activity could not be deleted.</summary>
        public const string DeleteActivityFailed = "Error while deleting activity {Id} of kind {Kind} by user {UserId}";

        /// <summary>Log text: the meetings, a meeting or its options could not be read.</summary>
        public const string GetMeetingsFailed = "Error while reading the meetings of kind {Kind} of parish {ParishId}";

        /// <summary>Log text: a meeting could not be saved.</summary>
        public const string SaveMeetingFailed = "Error while saving a meeting of kind {Kind} by user {UserId}";

        /// <summary>Log text: a meeting could not be deleted.</summary>
        public const string DeleteMeetingFailed = "Error while deleting meeting {Id} of kind {Kind} by user {UserId}";

        /// <summary>Log text: an attachment of a meeting could not be read.</summary>
        public const string GetMeetingAttachmentFailed = "Error while reading attachment {AttachmentId} of meeting {MeetingId}";

        /// <summary>Log text: an attachment of a meeting could not be saved.</summary>
        public const string SaveMeetingAttachmentFailed = "Error while saving an attachment of meeting {MeetingId} by user {UserId}";

        /// <summary>Log text: an attachment of a meeting could not be removed.</summary>
        public const string DeleteMeetingAttachmentFailed = "Error while removing attachment {AttachmentId} of meeting {MeetingId} by user {UserId}";

        /// <summary>Log text: the file of an attachment is missing from the file folder.</summary>
        public const string MeetingAttachmentMissing = "The file of attachment {AttachmentId} of meeting {MeetingId} is missing from the file folder";

        /// <summary>Log text: a meeting attachment file could not be removed.</summary>
        public const string MeetingAttachmentCleanupFailed = "The meeting attachment file {FileName} could not be removed";

        /// <summary>Log text: the user's ministries, one of them, its activities, its meetings or a meeting could not be read.</summary>
        public const string GetMyMinistriesFailed = "Error while reading the ministries of user {UserId} of parish {ParishId}";

        /// <summary>Log text: the daily readings or one reading could not be read.</summary>
        public const string GetDailyReadingsFailed = "Error while reading the daily readings of parish {ParishId}";

        /// <summary>Log text: a daily reading could not be saved.</summary>
        public const string SaveDailyReadingFailed = "Error while saving a daily reading of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a daily reading could not be deleted.</summary>
        public const string DeleteDailyReadingFailed = "Error while deleting daily reading {Id} by user {UserId}";

        /// <summary>Log text: the songs, one song or the categories could not be read.</summary>
        public const string GetSongsFailed = "Error while reading the songs of parish {ParishId}";

        /// <summary>Log text: a song or a song category could not be saved.</summary>
        public const string SaveSongFailed = "Error while saving a song of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a song could not be deleted.</summary>
        public const string DeleteSongFailed = "Error while deleting song {Id} by user {UserId}";
    }
}
