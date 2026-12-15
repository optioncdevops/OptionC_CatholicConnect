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
        /// <summary>The alert preferences were saved and the SMS and Email choices were passed on to Arc Alerts (Communication Center).</summary>
        public const string PreferencesSavedWithArcAlerts = "Updated Successfully. Your SMS And Email Choices Were Also Applied To Arc Alerts.";

        /// <summary>The alert preferences were saved but Arc Alerts could not be updated; the reason follows this text (Communication Center).</summary>
        public const string PreferencesSavedArcAlertsFailed = "Updated Successfully, But Arc Alerts Was Not Updated: ";

        /// <summary>The mobile number or sign-in email was saved and also changed in Arc Alerts (Communication Center).</summary>
        public const string ContactSavedWithArcAlerts = "Updated Successfully. Arc Alerts Was Also Updated.";

        /// <summary>The mobile number or sign-in email was saved but Arc Alerts could not be updated; the reason follows this text.</summary>
        public const string ContactSavedArcAlertsFailed = "Saved Here, But Arc Alerts Was Not Updated: ";

        /// <summary>Added after EmailChanged when Arc Alerts got the new email too.</summary>
        public const string ArcAlertsAlsoUpdated = "Arc Alerts Was Also Updated.";

        /// <summary>Added after EmailChanged when Arc Alerts could not be updated; the reason follows this text.</summary>
        public const string ArcAlertsNotUpdated = "Arc Alerts Was Not Updated: ";

        /// <summary>The reason used when CFR gave none.</summary>
        public const string ArcAlertsUnavailable = "Arc Alerts Could Not Be Reached. Please Try Again Later.";

        /// <summary>The sacrament of a certificate template save is not one of the four (Report Settings).</summary>
        public const string CertificateSacramentInvalid = "Sacrament Must Be Baptism, First Holy Communion, Confirmation Or Matrimony.";

        /// <summary>A certificate template save carries no template (Report Settings).</summary>
        public const string CertificateTemplateRequired = "Template Is Required.";

        /// <summary>The chosen template is not an active template of the sacrament (Report Settings, 422).</summary>
        public const string CertificateTemplateInvalid = "This Template Is Not Available For The Sacrament.";

        /// <summary>A certificate template is created or renamed without a name (Report Settings).</summary>
        public const string CertificateTemplateNameRequired = "Template Name Is Required.";

        /// <summary>A certificate template name is longer than CertificateTemplateLimits.NameMaxLength (Report Settings).</summary>
        public const string CertificateTemplateNameTooLong = "Template Name Must Be At Most 100 Characters.";

        /// <summary>A certificate template description is longer than CertificateTemplateLimits.DescriptionMaxLength (Report Settings).</summary>
        public const string CertificateTemplateDescriptionTooLong = "Description Must Be At Most 300 Characters.";

        /// <summary>The template to copy is given but is not a positive identifier (Report Settings).</summary>
        public const string CertificateTemplateSourceRequired = "Template To Copy Is Not Valid.";

        /// <summary>The template to copy is not an active template of the sacrament that the parish sees (Report Settings, 422).</summary>
        public const string CertificateTemplateSourceInvalid = "The Template To Copy Is Not Available For The Sacrament.";

        /// <summary>Another active template of the parish for the sacrament already has the name (Report Settings, 409).</summary>
        public const string CertificateTemplateNameExists = "A Template With This Name Already Exists For The Sacrament.";

        /// <summary>A banner upload carries no image (Report Settings).</summary>
        public const string CertificateBannerRequired = "A Banner Image Is Required.";

        /// <summary>A banner image is larger than CertificateTemplateLimits.BannerMaxBytes (Report Settings).</summary>
        public const string CertificateBannerTooLarge = "Banner Image Must Be 1 MB Or Smaller.";

        /// <summary>A banner image is not a PNG or JPEG file by its signature and extension (Report Settings).</summary>
        public const string CertificateBannerInvalidType = "Banner Image Must Be A PNG Or JPEG Image.";

        /// <summary>Sign-in refused: the same text for an unknown e-mail and a wrong password, so an e-mail cannot be probed.</summary>
        public const string SignInFailed = "Invalid Email Or Password.";

        /// <summary>Sign-in succeeded.</summary>
        public const string SignedInSuccessfully = "Signed In Successfully.";

        /// <summary>The transfer id of a sign-in-as request is missing.</summary>
        public const string TransferIdRequired = "Transfer Id Is Required.";

        /// <summary>The CFR launch could not be verified (CFR refused the code).</summary>
        public const string LaunchFailed = "Sign In From CFR Failed. Open The App From CFR Again.";

        /// <summary>No Parish portal account matches the CFR e-mail.</summary>
        public const string LaunchAccountNotFound = "No Parish Portal Account Matches Your CFR Email. Contact Your Administrator.";

        /// <summary>The launch code is missing.</summary>
        public const string LaunchCodeRequired = "Launch Code Is Required.";

        /// <summary>The launch code is longer than the limit.</summary>
        public const string LaunchCodeTooLong = "Launch Code Is Too Long.";

        /// <summary>The entity type of the launch is longer than the limit.</summary>
        public const string LaunchEntityTypeTooLong = "Entity Type Is Too Long.";

        /// <summary>The account is locked.</summary>
        public const string AccountLocked = "Your Account Is Locked. Contact Your Administrator.";

        /// <summary>The account is disabled.</summary>
        public const string AccountDisabled = "Your Account Is Disabled. Contact Your Administrator.";

        /// <summary>The role asked for is not one the user holds.</summary>
        public const string RoleNotHeld = "You Do Not Hold This Role.";

        /// <summary>The role was changed.</summary>
        public const string RoleChanged = "Role Changed Successfully.";

        /// <summary>The parish asked for is not a parish of the user's cluster, or the role may not work across the cluster.</summary>
        public const string ParishNotInCluster = "You Cannot Work In This Parish.";

        /// <summary>The parish the user works in was changed.</summary>
        public const string ParishChanged = "Parish Changed Successfully.";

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

        /// <summary>Validation: the parish of a parish switch is missing.</summary>
        public const string SwitchParishRequired = "Parish Is Required.";

        /// <summary>Validation: the parish filter of the cluster dashboard is not a valid identifier.</summary>
        public const string ClusterDashboardParishInvalid = "Parish Is Invalid.";

        /// <summary>Validation: the start of the cluster dashboard period is missing.</summary>
        public const string ClusterDashboardDateFromRequired = "From Date Is Required.";

        /// <summary>Validation: the end of the cluster dashboard period is missing.</summary>
        public const string ClusterDashboardDateToRequired = "To Date Is Required.";

        /// <summary>Validation: the period of the cluster dashboard ends before it starts.</summary>
        public const string ClusterDashboardDateRangeInvalid = "To Date Must Be On Or After From Date.";

        /// <summary>Validation: the period of the cluster dashboard is longer than ClusterDashboardLimits.MaxPeriodDays.</summary>
        public const string ClusterDashboardDateRangeTooLong = "The Period Must Be At Most Ten Years.";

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

        /// <summary>User Rights: the role is a system role (added in the Acutis system for every parish), so its rights cannot be changed here.</summary>
        public const string RightSystemRole = "A System Role Is Common To Every Parish And Can Only Be Changed In The Acutis Portal.";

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

        /// <summary>A system or diocese newsletter category is read only in the parish.</summary>
        public const string SystemRecordReadOnly = "A System Or Diocese Record Is Read Only And Cannot Be Renamed Or Deleted.";

        /// <summary>A role that users or rights hold cannot be deleted.</summary>
        public const string RoleInUse = "This Role Is In Use And Cannot Be Deleted.";

        /// <summary>The study level of a program does not belong to the parish.</summary>
        public const string StudyLevelInvalid = "The Selected Study Level Is Not Valid.";

        /// <summary>Validation: a Family, Member or Staff id prefix is longer than 15 characters.</summary>
        public const string ProfilePrefixTooLong = "An Id Prefix Must Be 15 Characters Or Fewer.";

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
        public const string NoVicariate = "The Parish Has No Deanery.";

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

        /// <summary>Validation: the notes of a parish or mission parish are longer than ParishPlaceLimits.NotesMaxLength.</summary>
        public const string ParishNotesTooLong = "Notes Must Be 4000 Characters Or Fewer.";

        /// <summary>Validation: the history of a parish or mission parish is longer than ParishPlaceLimits.HistoryMaxLength.</summary>
        public const string ParishHistoryTooLong = "History Must Be 20000 Characters Or Fewer.";

        /// <summary>Validation: the landmark is longer than 255 characters.</summary>
        public const string LandmarkTooLong = "Landmark Must Be 255 Characters Or Fewer.";

        /// <summary>Validation: the vicariate or pastor identifier is not positive.</summary>
        public const string ParishSelectionInvalid = "The Selected Value Is Not Valid.";

        /// <summary>Validation: a priest was chosen more than once in the Pastors, Associate Pastors and Assistant Pastors lists.</summary>
        public const string ClergyDuplicate = "A Priest Can Be Chosen Only Once.";

        /// <summary>Validation: the parish priest was also chosen as a pastor, associate pastor or assistant pastor.</summary>
        public const string ParishPriestInClergy = "The Parish Priest Cannot Also Be A Pastor, Associate Pastor Or Assistant Pastor.";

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
        public const string ParishVicariateInvalid = "The Selected Deanery Is Not Valid For This Diocese.";

        /// <summary>The parish priest, a pastor or a clergy member is not a valid priest of the diocese, or the parish priest or a pastor serves another parish.</summary>
        public const string ParishClergyInvalid = "The Selected Parish Priest, Pastors, Associate Pastors Or Assistant Pastors Are Not Valid For This Parish.";

        /// <summary>The parish of the token is not a main parish.</summary>
        public const string MainParishInvalid = "Mission Parishes Can Only Be Added To A Parish.";

        /// <summary>Users are attached to the mission parish.</summary>
        public const string MissionParishInUse = "This Mission Parish Has Users And Cannot Be Deleted.";

        /// <summary>Live families point at the mission parish.</summary>
        public const string MissionParishHasFamilies = "This Mission Parish Has Families And Cannot Be Deleted.";

        /// <summary>The mission parish owns or houses an institution of the register.</summary>
        public const string MissionParishHasInstitutions = "This Mission Parish Has Institutions And Cannot Be Deleted.";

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

        /// <summary>The Change Head Of Family dialog was sent without a new head.</summary>
        public const string NewHeadRequired = "New Head Of Family Is Required.";

        /// <summary>The chosen member may not be the Head of Family (not live, inactive, archived, under 18, or a relationship that is not head-eligible).</summary>
        public const string HeadNotEligible = "The Selected Member Is Not Eligible To Be The Head Of The Family.";

        /// <summary>The chosen member is already the Head of Family.</summary>
        public const string HeadAlreadySet = "The Selected Member Is Already The Head Of The Family.";

        /// <summary>The Change Head Of Family dialog was sent without an effective date.</summary>
        public const string HeadEffectiveOnRequired = "Effective Date Is Required.";

        /// <summary>The effective date of a head change is after today.</summary>
        public const string HeadEffectiveOnInFuture = "Effective Date Cannot Be In The Future.";

        /// <summary>The Change Head Of Family dialog was sent without a reason.</summary>
        public const string HeadChangeReasonRequired = "Reason Is Required.";

        /// <summary>The reason of a head change is longer than FamilyLimits.HeadChangeReasonMaxLength.</summary>
        public const string HeadChangeReasonTooLong = "Reason Must Be 500 Characters Or Fewer.";

        /// <summary>The issue filter of the Head Of Family Report is not one of the known issues.</summary>
        public const string HeadIssueTypeInvalid = "The Selected Issue Is Not Valid.";

        /// <summary>The household form was sent without a name.</summary>
        public const string HouseholdNameRequired = "Household Name Is Required.";

        /// <summary>The household name is longer than HouseholdLimits.NameMaxLength.</summary>
        public const string HouseholdNameTooLong = "Household Name Must Be 100 Characters Or Fewer.";

        /// <summary>The household add form was sent without a family.</summary>
        public const string HouseholdFamiliesRequired = "Select At Least One Family.";

        /// <summary>The household add form names more families than HouseholdLimits.NewHouseholdMaxFamilies.</summary>
        public const string HouseholdTooManyFamilies = "A New Household Can Have At Most 20 Families.";

        /// <summary>The household add form was sent without a Head of Household.</summary>
        public const string HouseholdHeadRequired = "Head Of Household Is Required.";

        /// <summary>The household of an action is not a valid identifier.</summary>
        public const string HouseholdInvalid = "The Selected Household Is Not Valid.";

        /// <summary>A family of a household save is not a live family of the parish or already belongs to a household.</summary>
        public const string HouseholdFamilyUnavailable = "The Selected Family Is Not Available Or Already Belongs To A Household.";

        /// <summary>The chosen member may not be the Head of Household (rule F17).</summary>
        public const string HouseholdHeadNotEligible = "The Selected Member Is Not Eligible To Be The Head Of Household.";

        /// <summary>The chosen member is already the Head of Household.</summary>
        public const string HouseholdHeadAlreadySet = "The Selected Member Is Already The Head Of Household.";

        /// <summary>An inactive household was edited, given a family or a new head (F18).</summary>
        public const string HouseholdInactive = "This Household Is Inactive. Activate It Before Making Changes.";

        /// <summary>A household with current families was to be deleted (F19).</summary>
        public const string HouseholdHasFamilies = "This Household Has Families And Cannot Be Deleted.";

        /// <summary>A household with current families was to be made inactive (owner request 2026-12-14, script 907).</summary>
        public const string HouseholdHasFamiliesDeactivate = "This Household Has Families And Cannot Be Made Inactive.";

        /// <summary>The family of the Head of Household was to be removed.</summary>
        public const string HouseholdHeadFamily = "Choose Another Head Of Household Before Removing The Family Of The Current Head.";

        /// <summary>The Remove Family Association dialog was sent without a reason.</summary>
        public const string HouseholdRemoveReasonRequired = "Reason Is Required.";

        /// <summary>The reason of a removed family is longer than HouseholdLimits.RemoveReasonMaxLength.</summary>
        public const string HouseholdRemoveReasonTooLong = "Reason Must Be 500 Characters Or Fewer.";

        /// <summary>A certificate request was sent without a purpose.</summary>
        public const string CertificatePurposeRequired = "Purpose Is Required.";

        /// <summary>The purpose of a certificate request is longer than CertificateRequestLimits.PurposeMaxLength.</summary>
        public const string CertificatePurposeTooLong = "Purpose Must Be 200 Characters Or Fewer.";

        /// <summary>The remarks of a certificate request are longer than CertificateRequestLimits.RemarksMaxLength.</summary>
        public const string CertificateRemarksTooLong = "Remarks Must Be 500 Characters Or Fewer.";

        /// <summary>A certificate request was sent without a certificate.</summary>
        public const string CertificateItemsRequired = "Select At Least One Certificate.";

        /// <summary>A certificate request asks for more than CertificateRequestLimits.MaxItems certificates.</summary>
        public const string CertificateTooManyItems = "A Request Can Ask For At Most 10 Certificates.";

        /// <summary>A certificate of a request names an unknown kind or entry, or the same entry twice.</summary>
        public const string CertificateItemInvalid = "A Selected Certificate Is Not Valid.";

        /// <summary>A certificate (item) identifier is not a positive number.</summary>
        public const string CertificateRequestItemInvalid = "The Selected Certificate Request Is Not Valid.";

        /// <summary>The status filter of a certificate list is not a known status.</summary>
        public const string CertificateStatusInvalid = "The Selected Status Is Not Valid.";

        /// <summary>A rejection or a reissue was sent without a reason.</summary>
        public const string CertificateNoteRequired = "Reason Is Required.";

        /// <summary>The note of a decision or a reissue is longer than CertificateRequestLimits.NoteMaxLength.</summary>
        public const string CertificateNoteTooLong = "Note Must Be 500 Characters Or Fewer.";

        /// <summary>A selected entry is not one the member may ask a certificate for (F4, G9).</summary>
        public const string CertificateNotEligible = "A Selected Certificate Is Not Available To You.";

        /// <summary>A selected entry already has a pending or approved certificate request.</summary>
        public const string CertificateAlreadyRequested = "A Certificate Is Already Requested For A Selected Entry.";

        /// <summary>A cancel, approval or rejection of a certificate that is no longer pending.</summary>
        public const string CertificateNotPending = "This Certificate Request Is No Longer Pending.";

        /// <summary>A resubmit named a certificate that is not returned for correction (script 859).</summary>
        public const string CertificateNotReturned = "This Certificate Is Not Returned For Correction.";

        /// <summary>A reissue by a user who is not an Admin or Pastor of the issuing parish (F10).</summary>
        public const string CertificateReissueNotAllowed = "Only The Pastor Or An Administrator Of The Issuing Parish Can Reissue A Certificate.";

        /// <summary>A reissue of a certificate that has not been viewed.</summary>
        public const string CertificateNotViewed = "Only A Certificate That Was Already Viewed Can Be Reissued.";

        /// <summary>A view of a certificate that is not approved or was already viewed (F9).</summary>
        public const string CertificateNotApproved = "This Certificate Is Not Available To View. It Was Already Downloaded Or Is Not Approved.";

        /// <summary>A new Sacramental Request asked for a certificate, which is now asked through Certificate Requests (F8).</summary>
        public const string SacramentRequestCertificateRetired = "Certificates Are Requested Through My Family > Certificate Requests.";

        /// <summary>A transfer request was sent without a destination parish.</summary>
        public const string FamilyTransferDestinationRequired = "Destination Parish Is Required.";

        /// <summary>The destination of a transfer is not a live main parish.</summary>
        public const string FamilyTransferDestinationInvalid = "The Selected Destination Parish Is Not Valid.";

        /// <summary>The destination of a transfer is the family's own parish.</summary>
        public const string FamilyTransferSameParish = "A Family Cannot Be Transferred To Its Own Parish.";

        /// <summary>A staff transfer request was sent without a family.</summary>
        public const string FamilyTransferFamilyRequired = "Family Is Required.";

        /// <summary>A transfer request was sent without a reason.</summary>
        public const string FamilyTransferReasonRequired = "Transfer Reason Is Required.";

        /// <summary>The reason of a transfer request is longer than FamilyTransferLimits.ReasonMaxLength.</summary>
        public const string FamilyTransferReasonTooLong = "Transfer Reason Must Be 500 Characters Or Fewer.";

        /// <summary>The remarks of a transfer request are longer than FamilyTransferLimits.RemarksMaxLength.</summary>
        public const string FamilyTransferRemarksTooLong = "Remarks Must Be 500 Characters Or Fewer.";

        /// <summary>The proposed transfer date is in the past.</summary>
        public const string FamilyTransferProposedDatePast = "Proposed Transfer Date Cannot Be In The Past.";

        /// <summary>A return or a rejection was sent without a reason.</summary>
        public const string FamilyTransferNoteRequired = "Reason Is Required.";

        /// <summary>The note of a decision is longer than FamilyTransferLimits.NoteMaxLength.</summary>
        public const string FamilyTransferNoteTooLong = "Note Must Be 500 Characters Or Fewer.";

        /// <summary>A transfer request identifier is not a positive number.</summary>
        public const string FamilyTransferInvalid = "The Selected Transfer Request Is Not Valid.";

        /// <summary>The box of the transfer list is not outgoing or incoming.</summary>
        public const string FamilyTransferBoxInvalid = "The Selected List Is Not Valid.";

        /// <summary>The status filter of the transfer list is not a known status.</summary>
        public const string FamilyTransferStatusInvalid = "The Selected Status Is Not Valid.";

        /// <summary>The family already has a transfer request that is pending or returned.</summary>
        public const string FamilyTransferAlreadyActive = "This Family Already Has An Active Transfer Request.";

        /// <summary>A member who is not the Head of Family asked for a family transfer.</summary>
        public const string FamilyTransferNotHead = "Only The Head Of Family Can Request A Family Transfer.";

        /// <summary>A moving member's sign-in holds a staff role: only Member sign-ins move with a family (script 858).</summary>
        public const string FamilyTransferStaffAccount = "A Member's Sign-In Holds A Staff Role: Remove The Staff Role Before The Family Is Transferred.";

        /// <summary>The transfer request is not in the state the action needs.</summary>
        public const string FamilyTransferNotInState = "This Transfer Request Can No Longer Be Changed This Way.";
        /// <summary>A family formation request has no member.</summary>
        public const string FamilyFormationMembersRequired = "Add At Least One Member To The New Family.";

        /// <summary>A family formation request has more than FamilyFormationLimits.MaxMembers members.</summary>
        public const string FamilyFormationTooManyMembers = "A New Family Can Have At Most 20 Members.";

        /// <summary>A member row of a family formation request names no member.</summary>
        public const string FamilyFormationMemberRequired = "Member Is Required.";

        /// <summary>The same member was added twice.</summary>
        public const string FamilyFormationSameMember = "Each Member Can Be Added Only Once.";

        /// <summary>A relationship in the new family was not chosen.</summary>
        public const string FamilyFormationRelationshipRequired = "Relationship Is Required.";

        /// <summary>The Head of Family of the new family is not one of its members.</summary>
        public const string FamilyFormationHeadRequired = "Head Of Family Must Be One Of The Members.";

        /// <summary>The parish of the new family was not chosen.</summary>
        public const string FamilyFormationDestinationRequired = "Parish Of The New Family Is Required.";

        /// <summary>The remarks of a formation request are longer than FamilyFormationLimits.RemarksMaxLength.</summary>
        public const string FamilyFormationRemarksTooLong = "Remarks Must Be 500 Characters Or Fewer.";

        /// <summary>The proposed effective date of a formation is in the past.</summary>
        public const string FamilyFormationProposedDatePast = "Proposed Effective Date Cannot Be In The Past.";

        /// <summary>The partner lookup has no parish.</summary>
        public const string FamilyFormationPartnerParishRequired = "Parish Is Required.";

        /// <summary>The reason of a rejection is missing.</summary>
        public const string FamilyFormationNoteRequired = "Reason Is Required.";

        /// <summary>The note of a decision is longer than FamilyFormationLimits.NoteMaxLength.</summary>
        public const string FamilyFormationNoteTooLong = "Note Must Be 500 Characters Or Fewer.";

        /// <summary>The new family's code typed at the approval is longer than FamilyLimits.CodeMaxLength.</summary>
        public const string FamilyFormationFamilyCodeTooLong = "Family Id Must Be 20 Characters Or Fewer.";

        /// <summary>The destination parish uses manual codes and the approval carries no family code.</summary>
        public const string FamilyFormationFamilyCodeRequired = "Family Id Is Required: This Parish Uses Manual Family Ids.";

        /// <summary>The household of the approval is not a positive identifier.</summary>
        public const string FamilyFormationHouseholdInvalid = "The Selected Household Is Not Valid.";

        /// <summary>The formation request named by an action is not a positive identifier.</summary>
        public const string FamilyFormationInvalid = "The Selected Family Formation Request Is Not Valid.";

        /// <summary>The list of the Family Formations grid is not known.</summary>
        public const string FamilyFormationBoxInvalid = "The Selected List Is Not Valid.";

        /// <summary>The status filter of the Family Formations grid is not known.</summary>
        public const string FamilyFormationStatusInvalid = "The Selected Status Is Not Valid.";

        /// <summary>A member is not a live, active, unarchived adult of the parish named, or changed family or parish since the request.</summary>
        public const string FamilyFormationMemberInvalid = "A Selected Member Is Not Eligible Or Has Changed Since The Request.";

        /// <summary>A relationship is not active, or the head is not an adult whose relationship can head a family (F2, script 895).</summary>
        public const string FamilyFormationRelationshipInvalid = "The Selected Relationships Are Not Valid, Or The Head Of Family Is Not An Adult Who Can Head A Family.";

        /// <summary>The parish of the new family is not one of the two members' parishes, or the household is not an active one of that parish.</summary>
        public const string FamilyFormationDestinationInvalid = "The Selected Parish Or Household Is Not Valid For The New Family.";

        /// <summary>A member already takes part in an active formation, or a member's family has an active transfer request.</summary>
        public const string FamilyFormationAlreadyActive = "A Member Already Has An Active Family Formation Or Family Transfer Request.";

        /// <summary>A leaving member heads a family that keeps other members (F25).</summary>
        public const string FamilyFormationHeadMustChange = "A Member Is Head Of A Family That Keeps Other Members: Change The Head Of That Family First.";

        /// <summary>A moving member's sign-in holds a staff role: only Member sign-ins move with a formation.</summary>
        public const string FamilyFormationStaffAccount = "A Member's Sign-In Holds A Staff Role: Remove The Staff Role Before The Family Is Formed.";

        /// <summary>The formation request is not in the state the action needs.</summary>
        public const string FamilyFormationNotInState = "This Family Formation Request Can No Longer Be Changed This Way.";

        /// <summary>A Member Portal page (Family Profile, Sacramental Records) was opened by an account that is not linked to a live member of the parish.</summary>
        public const string MemberPortalNotAMember = "Your Account Is Not Linked To A Member Of The Parish.";

        /// <summary>The Head of Family tried to update the family from the Family Profile while General Settings does not allow it (script 885).</summary>
        public const string FamilyProfileUpdateNotAllowed = "Your Parish Does Not Allow The Family Information To Be Updated From The Member Portal.";

        /// <summary>The Head of Family chose an e-mail that may not be used (another family's, or another user's sign-in e-mail; script 886). Neutral on purpose:
        /// it does not tell which rule refused it.</summary>
        public const string FamilyProfileEmailNotAllowed = "This Email Cannot Be Used For The Family. Please Enter Another Email.";

        /// <summary>A member who is not the Head of Family tried to update the family from the Family Profile (script 885).</summary>
        public const string FamilyProfileNotHead = "Only The Head Of Family Can Update The Family Information.";

        /// <summary>A member tried to change the own contact or photo while General Settings does not allow it (script 885).</summary>
        public const string MemberContactUpdateNotAllowed = "Your Parish Does Not Allow Members To Update Their Contact Details.";

        /// <summary>The family still has live members and cannot be deleted.</summary>
        public const string FamilyHasMembers = "This Family Has Members And Cannot Be Deleted.";

        /// <summary>The family of a member save is not one of the parish.</summary>
        public const string FamilyInvalid = "The Selected Family Is Not Valid.";

        /// <summary>The family of a member save is inactive.</summary>
        public const string FamilyInactive = "The Family Is Inactive.";

        /// <summary>The mission parish of a family is not one of the parish.</summary>
        public const string FamilyMissionParishInvalid = "The Selected Mission Parish Is Not Valid For This Parish.";

        /// <summary>Create As Household was unticked on the Add Family form and no household was chosen.</summary>
        public const string FamilyHouseholdRequired = "Household Is Required.";

        /// <summary>A household was chosen on the Add Family form while Create As Household was ticked.</summary>
        public const string FamilyHouseholdNotExpected = "Choose A Household Only When Create As Household Is Not Ticked.";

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

        /// <summary>The sign-in e-mail was changed; it is also the address the next sign-in uses.</summary>
        public const string EmailChanged = "Email Changed Successfully. Use The New Email The Next Time You Sign In.";

        /// <summary>The password does not meet the policy.</summary>
        public const string PasswordInvalid = "Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>The password and its confirmation differ.</summary>
        public const string ConfirmPasswordMismatch = "Password And Confirm Password Do Not Match.";

        /// <summary>The member is the head of a live family.</summary>
        public const string MemberIsHead = "The Head Of A Family Cannot Be Deleted Or Disabled.";

        /// <summary>A member was archived.</summary>
        public const string ArchivedSuccessfully = "Disabled Successfully.";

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
        public const string StaffOwnAccount = "You Cannot Change The Roles Or Status Of Your Own Account, Or Delete Or Disable It.";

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

        /// <summary>The vision is longer than its column.</summary>
        public const string VisionTooLong = "Vision Must Be 500 Characters Or Fewer.";

        /// <summary>The mission is longer than its column.</summary>
        public const string MissionTooLong = "Mission Must Be 500 Characters Or Fewer.";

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

        /// <summary>No file was sent with an attachment upload.</summary>
        public const string ConversationAttachmentRequired = "Select A File To Attach.";

        /// <summary>The attached file is larger than 10 MB.</summary>
        public const string ConversationAttachmentTooLarge = "Each File Must Be At Most 10 MB.";

        /// <summary>The name of the attached file is too long.</summary>
        public const string ConversationAttachmentNameTooLong = "The File Name Must Be At Most 255 Characters.";

        /// <summary>The attached file is not one of the accepted types (checked from its content).</summary>
        public const string ConversationAttachmentTypeInvalid = "Attach A PDF, JPG, PNG Or WebP File.";

        /// <summary>The message already has the most files allowed.</summary>
        public const string ConversationAttachmentLimit = "A Message Can Have At Most 5 Files.";

        /// <summary>The kind of a pastor post is not a letter or a bulletin.</summary>
        public const string PastorPostTypeInvalid = "Choose A Pastor Letter Or A Parish Bulletin.";

        /// <summary>A pastor post has no title.</summary>
        public const string PastorPostTitleRequired = "Enter A Title.";

        /// <summary>The title of a pastor post is too long.</summary>
        public const string PastorPostTitleTooLong = "The Title Must Be At Most 150 Characters.";

        /// <summary>The summary of a pastor post is too long.</summary>
        public const string PastorPostSummaryTooLong = "The Summary Must Be At Most 300 Characters.";

        /// <summary>A pastor post has no text.</summary>
        public const string PastorPostBodyRequired = "Enter The Text.";

        /// <summary>The text of a pastor post is too long.</summary>
        public const string PastorPostBodyTooLong = "The Text Must Be At Most 4000 Characters.";

        /// <summary>The identifier of a prayer request or a conversation is not valid.</summary>
        public const string CommunicationIdInvalid = "The Selected Item Is Not Valid.";

        /// <summary>The subject of a new conversation is empty.</summary>
        public const string CommunicationSubjectRequired = "Subject Is Required.";

        /// <summary>The subject of a new conversation is too long.</summary>
        public const string CommunicationSubjectTooLong = "Subject Must Be At Most 150 Characters.";

        /// <summary>A message is empty.</summary>
        public const string CommunicationMessageRequired = "Message Is Required.";

        /// <summary>A message is too long.</summary>
        public const string CommunicationMessageTooLong = "Message Must Be At Most 2000 Characters.";

        /// <summary>The chosen recipient is not the parish office, the pastor or an associate pastor of the parish.</summary>
        public const string CommunicationRecipientInvalid = "Choose The Parish Office, A Priest Of Your Parish Or A Person Of The Community Directory Who Can Sign In.";

        /// <summary>Whom a prayer request is for is too long.</summary>
        public const string CommunicationPrayForTooLong = "Pray For Must Be At Most 100 Characters.";

        /// <summary>The category of a prayer request is empty.</summary>
        public const string CommunicationPrayerCategoryRequired = "Category Is Required.";

        /// <summary>The category of a prayer request is too long.</summary>
        public const string CommunicationPrayerCategoryTooLong = "Category Must Be At Most 50 Characters.";

        /// <summary>The intention of a prayer request is empty.</summary>
        public const string CommunicationIntentionRequired = "Your Intention Is Required.";

        /// <summary>The intention of a prayer request is too long.</summary>
        public const string CommunicationIntentionTooLong = "Your Intention Must Be At Most 400 Characters.";

        /// <summary>The visibility of a prayer request is not one of the four choices.</summary>
        public const string CommunicationVisibilityInvalid = "Who May See It Is Required.";

        /// <summary>The last day of a prayer request is before today.</summary>
        public const string CommunicationValidUntilPast = "Valid Until Cannot Be Before Today.";

        /// <summary>A quiet hour is not a time of the day.</summary>
        public const string CommunicationQuietHoursInvalid = "Enter The Quiet Hours As HH:mm.";

        /// <summary>Only one of the two quiet hours is given.</summary>
        public const string CommunicationQuietHoursIncomplete = "Enter Both Quiet Hours Or Neither.";

        /// <summary>A news category identifier is not valid.</summary>
        public const string CommunicationNewsCategoryInvalid = "The Selected News Category Is Not Valid.";

        /// <summary>A newsletter publication identifier is not valid.</summary>
        public const string CommunicationPublicationInvalid = "The Selected Newsletter Is Not Valid.";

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
        public const string RequestForInvalid = "Request For Must Be Correction.";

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

        /// <summary>A sacrament application was saved.</summary>
        public const string SacramentApplicationSent = "Application Sent Successfully.";

        /// <summary>A sacrament application was approved.</summary>
        public const string SacramentApplicationApproved = "Application Approved Successfully.";

        /// <summary>A sacrament application was rejected.</summary>
        public const string SacramentApplicationRejected = "Application Rejected Successfully.";

        /// <summary>The member already received the sacrament applied for.</summary>
        public const string SacramentApplicationReceived = "This Member Has Already Received This Sacrament.";

        /// <summary>An application for the member and the sacrament is still open.</summary>
        public const string SacramentApplicationOpen = "An Application For This Member And Sacrament Is Already Open.";

        /// <summary>The application was already approved or rejected.</summary>
        public const string SacramentApplicationDecided = "This Application Was Already Approved Or Rejected.";

        /// <summary>A member who is not the Head of Family tried to apply.</summary>
        public const string SacramentApplicationNotHead = "Only The Head Of Family Can Apply For A Sacrament.";

        /// <summary>The member is not a member of the head's family that may be applied for.</summary>
        public const string SacramentApplicationMemberNotFound = "The Selected Member Is Not A Member Of Your Family.";

        /// <summary>First Holy Communion or Confirmation was applied for before Baptism was received.</summary>
        public const string SacramentApplicationBaptismNeeded = "Baptism Must Be Received Before This Sacrament.";

        /// <summary>Confirmation was applied for before First Holy Communion was received.</summary>
        public const string SacramentApplicationEucharistNeeded = "First Holy Communion Must Be Received Before Confirmation.";

        /// <summary>The member of an application is missing.</summary>
        public const string SacramentApplicationMemberRequired = "Member Is Required.";

        /// <summary>The sacrament of an application, or the sacrament filter, is not 1 to 3.</summary>
        public const string SacramentApplicationKindInvalid = "Sacrament Must Be Baptism, First Holy Communion Or Confirmation.";

        /// <summary>The preferred date of an application is in the past.</summary>
        public const string SacramentApplicationDatePast = "Preferred Date Cannot Be In The Past.";

        /// <summary>The preferred date of an application is more than five years away.</summary>
        public const string SacramentApplicationDateTooFar = "Preferred Date Must Be Within 5 Years.";

        /// <summary>The notes of an application are longer than their column.</summary>
        public const string SacramentApplicationNotesTooLong = "Notes Must Be 500 Characters Or Fewer.";

        /// <summary>The application identifier is not valid.</summary>
        public const string SacramentApplicationInvalid = "The Selected Application Is Not Valid.";

        /// <summary>A member who is not the Head of Household asked for the families of the household.</summary>
        public const string MyHouseholdNotHead = "Only The Head Of Household Can See The Families Of The Household.";

        /// <summary>A Head of Family's request for a new family member was saved (it waits on New Registrations).</summary>
        public const string FamilyMemberRequestSubmitted = "Request Sent Successfully. The Parish Will Review It.";

        /// <summary>A member who is not the Head of Family asked for, or sent, a request for a new family member.</summary>
        public const string FamilyMemberRequestNotHead = "Only The Head Of Family Can Request A New Family Member.";

        /// <summary>The person of a request is a member of the family already, or the family has a waiting request for the same person.</summary>
        public const string FamilyMemberRequestPersonExists = "This Person Is Already A Member Of Your Family Or Has A Waiting Request.";

        /// <summary>The signed-in account is not a member of a live family of the parish.</summary>
        public const string FamilyMemberRequestNoFamily = "Your Account Is Not Linked To A Family Of This Parish.";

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

        /// <summary>Validation: the Enable Registration Link switch value is missing.</summary>
        public const string RegistrationLinkSwitchRequired = "Enable Registration Link Is Required.";

        /// <summary>The generated family or member id of an approval is already used by a typed one.</summary>
        public const string RegistrationCodeTaken = "The Next Generated Id Is Already Used. Approve Again To Use The Following Id.";

        /// <summary>The reason of a rejection is longer than its column.</summary>
        public const string RegistrationReasonTooLong = "The Reason Must Be 500 Characters Or Fewer.";

        /// <summary>The kind filter is not 1 or 2.</summary>
        public const string RegistrationKindInvalid = "The Registration Type Is Not Valid.";

        /// <summary>A member registration sent without an address is approved without a family (a one-person family cannot be made).</summary>
        public const string RegistrationAddressMissing = "This Registration Has No Address. Choose A Family For The Member.";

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

        /// <summary>The list of action items of a meeting is missing (null).</summary>
        public const string MeetingActionItemsRequired = "Action Items Cannot Be Null.";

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

        /// <summary>A change made from Groups by a caller who is not an active office bearer of the ministry (P64).</summary>
        public const string MinistryNotOfficeBearer = "Only An Office Bearer Of This Ministry Can Change It From My Ministries.";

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

        /// <summary>The church of a mass schedule is not valid.</summary>
        public const string MassScheduleChurchInvalid = "The Selected Parish Is Not Valid.";

        /// <summary>The type of a mass schedule is missing or not valid.</summary>
        public const string MassScheduleTypeInvalid = "Type Is Required.";

        /// <summary>The mass schedule identifier is not valid.</summary>
        public const string MassScheduleInvalid = "The Selected Schedule Is Not Valid.";

        /// <summary>A weekly or monthly schedule has no day.</summary>
        public const string MassScheduleDaysRequired = "Days Are Required.";

        /// <summary>A feast or special service has no date.</summary>
        public const string MassScheduleDateRequired = "Date Is Required.";

        /// <summary>A feast or special service has no description.</summary>
        public const string MassScheduleDescriptionRequired = "Description Is Required.";

        /// <summary>The description is longer than its column.</summary>
        public const string MassScheduleDescriptionTooLong = "Description Must Be 150 Characters Or Fewer.";

        /// <summary>A mass schedule has no time.</summary>
        public const string MassScheduleNoTime = "Add At Least One Mass Schedule Time.";

        /// <summary>A mass schedule has too many times.</summary>
        public const string MassScheduleTimesTooMany = "At Most 20 Times Can Be Added.";

        /// <summary>A time row has no start.</summary>
        public const string MassScheduleTimeRequired = "Time Is Required.";

        /// <summary>A time row has no place.</summary>
        public const string MassSchedulePlaceRequired = "Place Is Required.";

        /// <summary>A time row has no language.</summary>
        public const string MassScheduleLanguageRequired = "Language Is Required.";

        /// <summary>A note is longer than its column.</summary>
        public const string MassScheduleNoteTooLong = "Note Must Be 150 Characters Or Fewer.";

        /// <summary>The schedule exists for the church.</summary>
        public const string MassScheduleExists = "This Mass Schedule Already Exists.";

        /// <summary>The days do not fit the schedule type.</summary>
        public const string MassScheduleDaysInvalid = "The Selected Days Do Not Fit The Schedule Type.";

        /// <summary>A place is not a live place of the parish.</summary>
        public const string MassSchedulePlaceInvalid = "A Selected Place Is Not Valid.";

        /// <summary>A language is not active.</summary>
        public const string MassScheduleLanguageInvalid = "A Selected Language Is Not Valid.";

        /// <summary>The place name is missing.</summary>
        public const string MassPlaceNameRequired = "Place Name Is Required.";

        /// <summary>The place name is longer than its column.</summary>
        public const string MassPlaceNameTooLong = "Place Name Must Be 50 Characters Or Fewer.";

        /// <summary>The parish has a place with the name.</summary>
        public const string MassPlaceExists = "Place Name Already Exists.";

        /// <summary>A live schedule uses the place.</summary>
        public const string MassPlaceInUse = "This Place Is Used By A Mass Schedule And Cannot Be Deleted.";

        /// <summary>The requester kind is not Family, Visitor or Member.</summary>
        public const string MassRequestKindInvalid = "Request By Is Not Valid.";

        /// <summary>A family or member request without a member.</summary>
        public const string MassRequestMemberRequired = "Requested By Is Required.";

        /// <summary>The selected parish or mission parish is not valid.</summary>
        public const string MassRequestChurchInvalid = "The Selected Parish Or Mission Parish Is Not Valid.";

        /// <summary>The first name of a visitor is too long.</summary>
        public const string MassRequestFirstNameTooLong = "First Name Must Be 100 Characters Or Fewer.";

        /// <summary>The last name of a visitor is too long.</summary>
        public const string MassRequestLastNameTooLong = "Last Name Must Be 100 Characters Or Fewer.";

        /// <summary>The dedicated to text is too long.</summary>
        public const string MassRequestDedicatedToTooLong = "Dedicated To Must Be 100 Characters Or Fewer.";

        /// <summary>The intention is missing.</summary>
        public const string MassRequestIntentionRequired = "Intention Is Required.";

        /// <summary>The intention is too long.</summary>
        public const string MassRequestIntentionTooLong = "Intention Must Be 100 Characters Or Fewer.";

        /// <summary>The first choice date is missing.</summary>
        public const string MassRequestFirstChoiceDateRequired = "First Choice Date Is Required.";

        /// <summary>The second choice date is not after the first (the legacy form rule).</summary>
        public const string MassRequestSecondChoiceDateInvalid = "Second Choice Date Must Be After The First Choice Date.";

        /// <summary>The additional information is too long.</summary>
        public const string MassRequestAdditionalInformationTooLong = "Additional Information Must Be 255 Characters Or Fewer.";

        /// <summary>The status filter is not Requested, Approved or Rejected.</summary>
        public const string MassRequestStatusInvalid = "The Selected Status Is Not Valid.";

        /// <summary>The selected mass request is not valid.</summary>
        public const string MassRequestInvalid = "The Selected Mass Request Is Not Valid.";

        /// <summary>The amount of an approval is missing.</summary>
        public const string MassRequestAmountRequired = "Amount Is Required.";

        /// <summary>The amount of an approval is negative or has more than two decimals.</summary>
        public const string MassRequestAmountInvalid = "Enter A Valid Amount Of Zero Or More With At Most Two Decimals.";

        /// <summary>The reason of a rejection is missing.</summary>
        public const string MassRequestReasonRequired = "Reason For Rejection Is Required.";

        /// <summary>The reason of a rejection is too long.</summary>
        public const string MassRequestReasonTooLong = "Reason For Rejection Must Be 500 Characters Or Fewer.";

        /// <summary>The member already has a live request for the same first choice date (the legacy -99, "Member name already exists").</summary>
        public const string MassRequestDuplicate = "A Mass Request For This Member On The First Choice Date Already Exists.";

        /// <summary>The request is approved or rejected and can no longer be changed, deleted or decided.</summary>
        public const string MassRequestAlreadyDecided = "This Mass Request Was Already Approved Or Rejected.";

        /// <summary>A visitor without both names, or a family request whose member is not of the family.</summary>
        public const string MassRequestRequesterInvalid = "The Requester Does Not Match The Request By Choice.";

        /// <summary>No e-mail or mobile: none typed and none on the member.</summary>
        public const string MassRequestContactRequired = "Email And Mobile Number Are Required.";

        /// <summary>A parishioner of role 10 whose account is not linked to a member of the parish.</summary>
        public const string MassRequestNotAMember = "Your Account Is Not Linked To A Member Of The Parish.";

        /// <summary>Validation: the "Pray for" text is empty.</summary>
        public const string PrayerPrayForRequired = "Pray for is required.";

        /// <summary>Validation: the "Pray for" text is longer than PrayerLimits.PrayForMaxLength.</summary>
        public const string PrayerPrayForTooLong = "Pray for must be 150 characters or fewer.";

        /// <summary>Validation: the "Posted as" name is longer than PrayerLimits.PostedAsMaxLength.</summary>
        public const string PrayerPostedAsTooLong = "Posted as must be 100 characters or fewer.";

        /// <summary>Validation: the intention is longer than PrayerLimits.IntentionMaxLength.</summary>
        public const string PrayerIntentionTooLong = "Your intention must be 400 characters or fewer.";

        /// <summary>Validation: the category is not one of the six.</summary>
        public const string PrayerCategoryInvalid = "The selected category is not valid.";

        /// <summary>Validation: the audience is not one of the three.</summary>
        public const string PrayerAudienceInvalid = "The selected audience is not valid.";

        /// <summary>Validation: the status is not one of the three.</summary>
        public const string PrayerStatusInvalid = "The selected status is not valid.";

        /// <summary>Validation: the prayer request identifier is missing.</summary>
        public const string PrayerRequestInvalid = "The selected prayer request is not valid.";

        /// <summary>Validation: the member identifier is missing.</summary>
        public const string PrayerMemberInvalid = "The selected member is not valid.";

        /// <summary>Answer to a prayer recorded on the wall.</summary>
        public const string PrayerPrayed = "Thank you for praying.";

        /// <summary>Answer to a prayer withdrawn from the wall (the second press of "I prayed").</summary>
        public const string PrayerWithdrawn = "Your prayer was withdrawn.";

        /// <summary>Not found: the intention is not on the prayer wall (another parish, not shared on the wall, closed, hidden or expired).</summary>
        public const string PrayerNotOnWall = "This intention is not on the prayer wall.";

        /// <summary>Answer to a request closed by its requester.</summary>
        public const string PrayerRequestClosed = "Prayer request closed successfully.";

        /// <summary>Conflict: the member is already in the prayer chain.</summary>
        public const string PrayerChainMemberExists = "This member is already in the prayer chain.";

        /// <summary>Unprocessable: the person is not a live member of the parish.</summary>
        public const string PrayerChainNotAMember = "This person is not a member of the parish.";

        /// <summary>Validation: the novena identifier is missing.</summary>
        public const string NovenaInvalid = "The selected novena is not valid.";

        /// <summary>Validation: the day of the novena is not a positive number.</summary>
        public const string NovenaDayInvalid = "The selected day is not valid.";

        /// <summary>Validation: the reminder time is not a time of day like 19:00.</summary>
        public const string NovenaReminderInvalid = "The reminder time must be a time of day like 19:00.";

        /// <summary>Validation: the intention is longer than NovenaLimits.IntentionMaxLength.</summary>
        public const string NovenaIntentionTooLong = "Intention must be 200 characters or fewer.";

        /// <summary>Not found: the novena does not exist, is not shown to the parish or has already ended (join), or the caller has not joined it (update, leave).</summary>
        public const string NovenaNotAvailable = "This novena is not available.";

        /// <summary>Conflict: the caller already joined the novena.</summary>
        public const string NovenaAlreadyJoined = "You have already joined this novena.";

        /// <summary>Unprocessable: the caller has not joined the novena, so a day cannot be checked off.</summary>
        public const string NovenaNotJoined = "Join the novena before checking off a day.";

        /// <summary>Not found: the day is not one of the days of the novena.</summary>
        public const string NovenaDayNotInNovena = "This day is not part of the novena.";

        /// <summary>Unprocessable: the day of the novena has not come yet.</summary>
        public const string NovenaDayNotYet = "This day has not come yet.";

        /// <summary>Validation: the reading plan identifier is missing.</summary>
        public const string ReadingPlanInvalid = "The selected reading plan is not valid.";

        /// <summary>Validation: the passage position is not a positive number.</summary>
        public const string ReadingPositionInvalid = "The selected passage is not valid.";

        /// <summary>Not found: the plan is not available to the parish, or the passage is not part of it.</summary>
        public const string ReadingPlanItemNotFound = "This passage is not part of an available reading plan.";

        /// <summary>Validation: the candle intention is longer than PrayerTodayLimits.CandleIntentionMaxLength.</summary>
        public const string CandleIntentionTooLong = "Intention must be 300 characters or fewer.";

        /// <summary>Validation: the journal entry is empty.</summary>
        public const string JournalEntryRequired = "Entry is required.";

        /// <summary>Validation: the journal entry is longer than PrayerTodayLimits.JournalEntryMaxLength.</summary>
        public const string JournalEntryTooLong = "Entry must be 1000 characters or fewer.";

        /// <summary>Conflict: the caller already has a candle burning.</summary>
        public const string CandleAlreadyBurning = "You already have a candle burning.";

        /// <summary>Answer to a candle lit.</summary>
        public const string CandleLit = "Your candle is lit.";

        /// <summary>Not found: the journal entry does not exist or is not the caller's.</summary>
        public const string JournalEntryNotFound = "This journal entry was not found.";

        /// <summary>Not found: the video does not exist.</summary>
        public const string VideoNotFound = "This video was not found.";

        /// <summary>Validation: the video status is not 1 or 2.</summary>
        public const string VideoStatusInvalid = "The video status must be 1 or 2.";

        /// <summary>Not found: the adoration hour does not exist or has passed.</summary>
        public const string AdorationHourNotFound = "This adoration hour was not found.";

        /// <summary>Conflict: the member already keeps this adoration hour.</summary>
        public const string AdorationAlreadySignedUp = "You are already signed up for this hour.";

        /// <summary>Not found: the member is not signed up for this adoration hour.</summary>
        public const string AdorationNotSignedUp = "You are not signed up for this hour.";

        /// <summary>Not found: the livestream event does not exist in the parish.</summary>
        public const string LivestreamEventNotFound = "This livestream event was not found.";

        /// <summary>Not found: the video does not exist in the parish.</summary>
        public const string ParishVideoNotFound = "This video was not found.";

        /// <summary>Conflict: every hour asked for already exists on that day.</summary>
        public const string AdorationHoursExist = "These adoration hours already exist.";

        /// <summary>Conflict: another hour already holds the day and time.</summary>
        public const string AdorationSlotTaken = "Another adoration hour already holds this day and time.";

        /// <summary>Validation: the title is empty.</summary>
        public const string ContentTitleRequired = "Title is required.";

        /// <summary>Validation: the title is longer than PrayerContentLimits.TitleMaxLength.</summary>
        public const string ContentTitleTooLong = "Title must be at most 200 characters.";

        /// <summary>Validation: the presider is longer than PrayerContentLimits.PresiderMaxLength.</summary>
        public const string ContentPresiderTooLong = "Presider must be at most 100 characters.";

        /// <summary>Validation: the schedule text is longer than PrayerContentLimits.WhenTextMaxLength.</summary>
        public const string ContentWhenTextTooLong = "Schedule text must be at most 100 characters.";

        /// <summary>Validation: the tag or the category is longer than PrayerContentLimits.TagMaxLength.</summary>
        public const string ContentTagTooLong = "Tag or category must be at most 50 characters.";

        /// <summary>Validation: a web address is longer than PrayerContentLimits.UrlMaxLength.</summary>
        public const string ContentUrlTooLong = "Address must be at most 500 characters.";

        /// <summary>Validation: the subtitle is longer than PrayerContentLimits.SubtitleMaxLength.</summary>
        public const string ContentSubtitleTooLong = "Subtitle must be at most 200 characters.";

        /// <summary>Validation: the start time of a livestream event is missing.</summary>
        public const string LivestreamStartRequired = "Start time is required.";

        /// <summary>Validation: the end time of a livestream event is missing.</summary>
        public const string LivestreamEndRequired = "End time is required.";

        /// <summary>Validation: the end time is before the start time.</summary>
        public const string LivestreamEndBeforeStart = "End time must not be before the start time.";

        /// <summary>Validation: the video type is not a homily (1) or a faith formation video (2).</summary>
        public const string VideoKindInvalid = "Video type must be a homily or a faith formation video.";

        /// <summary>Validation: the duration is negative.</summary>
        public const string VideoDurationInvalid = "Duration must not be negative.";

        /// <summary>Validation: the published date is missing.</summary>
        public const string VideoPublishedRequired = "Published date is required.";

        /// <summary>Validation: the date of an adoration hour is missing.</summary>
        public const string AdorationDayRequired = "Date is required.";

        /// <summary>Validation: the start hour is not 0 to 23.</summary>
        public const string AdorationHourInvalid = "Start hour must be between 0 and 23.";

        /// <summary>Validation: the end hour is not between the start hour and 23.</summary>
        public const string AdorationEndHourInvalid = "End hour must be between the start hour and 23.";

        /// <summary>Validation: the location is longer than PrayerContentLimits.LocationMaxLength.</summary>
        public const string AdorationLocationTooLong = "Location must be at most 100 characters.";

        /// <summary>Not found: the staff reading does not exist in the parish.</summary>
        public const string ParishDailyReadingNotFound = "This reading was not found.";

        /// <summary>Not found: the reading plan does not exist in the parish.</summary>
        public const string ParishReadingPlanNotFound = "This reading plan was not found.";

        /// <summary>Not found: the novena does not exist in the parish.</summary>
        public const string ParishNovenaNotFound = "This novena was not found.";

        /// <summary>Not found: the rosary gathering does not exist in the parish.</summary>
        public const string ParishRosaryGatheringNotFound = "This rosary gathering was not found.";

        /// <summary>Validation: the schedule of a gathering is too long.</summary>
        public const string GatheringWhenTooLong = "Schedule must be at most 150 characters.";

        /// <summary>Validation: the tag of a gathering is too long.</summary>
        public const string GatheringTagTooLong = "Tag must be at most 30 characters.";

        /// <summary>Validation: the identifier of the novena or adoration hour is missing.</summary>
        public const string PeopleIdRequired = "Choose a novena or an adoration hour.";

        /// <summary>Conflict: members were already notified for the event.</summary>
        public const string LivestreamAlreadyAnnounced = "Members were already notified for this event.";

        /// <summary>Success: members were notified that the event is live.</summary>
        public const string LivestreamAnnounced = "Members who asked for it were notified.";

        /// <summary>Not found: the liturgical day does not exist in the parish.</summary>
        public const string LiturgicalDayNotFound = "This liturgical day was not found.";

        /// <summary>Not found: the resource does not exist in the parish.</summary>
        public const string CatholicResourceNotFound = "This resource was not found.";

        /// <summary>Conflict: the parish already has a reading of that kind on that date.</summary>
        public const string ParishDailyReadingExists = "Your parish already has this kind of reading on that date.";

        /// <summary>Conflict: the parish already has a liturgical day on that date.</summary>
        public const string LiturgicalDayExists = "Your parish already has a liturgical day on that date.";

        /// <summary>Validation: a date is missing.</summary>
        public const string ContentDateRequired = "Date is required.";

        /// <summary>Validation: the reading type is not 1 to 5.</summary>
        public const string ReadingKindInvalid = "Reading type must be one of the five Mass readings.";

        /// <summary>Validation: the scripture reference is empty.</summary>
        public const string ContentReferenceRequired = "Reference is required.";

        /// <summary>Validation: the scripture reference is too long.</summary>
        public const string ContentReferenceTooLong = "Reference must be at most 100 characters.";

        /// <summary>Validation: the summary is too long.</summary>
        public const string ContentSummaryTooLong = "Summary must be at most 300 characters.";

        /// <summary>Validation: the text of a reading is too long.</summary>
        public const string ReadingTextTooLong = "Text must be at most 4000 characters.";

        /// <summary>Validation: the text credit is too long.</summary>
        public const string ReadingTextNoteTooLong = "Text credit must be at most 200 characters.";

        /// <summary>Validation: a title of at most 150 characters is exceeded.</summary>
        public const string ContentShortTitleTooLong = "Title must be at most 150 characters.";

        /// <summary>Validation: a description is too long.</summary>
        public const string ContentDescriptionTooLong = "Description must be at most 300 characters.";

        /// <summary>Validation: the start date is missing.</summary>
        public const string ContentStartDateRequired = "Start date is required.";

        /// <summary>Validation: the end date is missing.</summary>
        public const string ContentEndDateRequired = "End date is required.";

        /// <summary>Validation: the end date is before the start date.</summary>
        public const string ContentEndBeforeStart = "End date must not be before the start date.";

        /// <summary>Validation: a reading plan has no passage.</summary>
        public const string PlanItemsRequired = "A reading plan needs at least one passage.";

        /// <summary>Validation: a reading plan has too many passages.</summary>
        public const string PlanItemsTooMany = "A reading plan can have at most 366 passages.";

        /// <summary>Validation: a passage has no reference.</summary>
        public const string PlanItemReferenceRequired = "Every passage needs a reference.";

        /// <summary>Validation: the title of a passage is too long.</summary>
        public const string PlanItemTitleTooLong = "Passage title must be at most 150 characters.";

        /// <summary>Validation: the prayer of a novena is empty.</summary>
        public const string NovenaPrayerRequired = "Prayer is required.";

        /// <summary>Validation: the prayer of a novena is too long.</summary>
        public const string NovenaPrayerTooLong = "Prayer must be at most 2000 characters.";

        /// <summary>Validation: the note of a novena is too long.</summary>
        public const string NovenaNoteTooLong = "Note must be at most 300 characters.";

        /// <summary>Validation: the feast note of a novena is too long.</summary>
        public const string NovenaFeastNoteTooLong = "Feast note must be at most 200 characters.";

        /// <summary>Validation: a novena lasts 60 days or more.</summary>
        public const string NovenaTooLong = "A novena can last at most 60 days.";

        /// <summary>Validation: the short name of a liturgical day is too long.</summary>
        public const string LiturgicalShortNameTooLong = "Short name must be at most 100 characters.";

        /// <summary>Validation: the season is too long.</summary>
        public const string LiturgicalSeasonTooLong = "Season must be at most 100 characters.";

        /// <summary>Validation: the colour is too long.</summary>
        public const string LiturgicalColourTooLong = "Colour must be at most 30 characters.";

        /// <summary>Validation: the quote is too long.</summary>
        public const string LiturgicalQuoteTooLong = "Quote must be at most 500 characters.";

        /// <summary>Validation: the quote source is too long.</summary>
        public const string LiturgicalQuoteSourceTooLong = "Quote source must be at most 100 characters.";

        /// <summary>Validation: the details are too long.</summary>
        public const string LiturgicalDetailsTooLong = "Details must be at most 500 characters.";

        /// <summary>Validation: the resource type is not a link or a parish item.</summary>
        public const string ResourceKindInvalid = "Resource type must be a link or a parish item.";

        /// <summary>Validation: the resource file upload carries no file.</summary>
        public const string CatholicResourceFileRequired = "File is required.";

        /// <summary>Validation: the resource file is larger than PrayerContentLimits.ResourceFileMaxBytes.</summary>
        public const string CatholicResourceFileTooLarge = "The file must be 10 MB or smaller.";

        /// <summary>Validation: the resource file name is longer than PrayerContentLimits.ResourceFileNameMaxLength.</summary>
        public const string CatholicResourceFileNameTooLong = "The file name must be 260 characters or fewer.";

        /// <summary>Validation (extension) and business rule (signature bytes): the resource file is not a PDF, PNG or JPEG file.</summary>
        public const string CatholicResourceFileInvalid = "Please upload a PDF, PNG or JPEG file of at most 10 MB.";

        /// <summary>Not found: the resource has no file, is not the parish's, or its file is missing from the folder.</summary>
        public const string CatholicResourceFileNotFound = "The file of this resource was not found.";

        /// <summary>Validation: the sort order is outside the column.</summary>
        public const string ContentSortOrderInvalid = "Sort order must be between -32768 and 32767.";

        /// <summary>Answer to a passage marked read.</summary>
        public const string ReadingPlanItemRead = "Marked as read.";

        /// <summary>Answer to a passage marked unread again.</summary>
        public const string ReadingPlanItemUnread = "Marked as unread.";

        /// <summary>Answer to a day checked off.</summary>
        public const string NovenaDayChecked = "Day marked as prayed.";

        /// <summary>Answer to a day taken off again.</summary>
        public const string NovenaDayUnchecked = "Day unmarked.";

        /// <summary>A mass request was approved.</summary>
        public const string MassRequestApproved = "Mass Request Approved Successfully.";

        /// <summary>A mass request was rejected.</summary>
        public const string MassRequestRejected = "Mass Request Rejected Successfully.";

        /// <summary>The liturgy calendar range is missing, reversed or too long.</summary>
        public const string LiturgyCalendarRangeInvalid = "Choose A Date Range Of At Most 62 Days.";

        /// <summary>The Parish Calendar range is missing, reversed or longer than 62 days.</summary>
        public const string ParishCalendarRangeInvalid = "Choose A Date Range Of At Most 62 Days.";

        /// <summary>The calendar item identifier is not positive.</summary>
        public const string CalendarItemInvalid = "The Calendar Item Is Not Valid.";

        /// <summary>The title of a calendar item is empty.</summary>
        public const string CalendarItemTitleRequired = "Title Is Required.";

        /// <summary>The title of a calendar item is longer than its column.</summary>
        public const string CalendarItemTitleTooLong = "Title Must Be At Most 150 Characters.";

        /// <summary>No category was chosen.</summary>
        public const string CalendarItemCategoryRequired = "Category Is Required.";

        /// <summary>The category is not an active one (validator: not a known id; procedure: inactive).</summary>
        public const string CalendarItemCategoryInvalid = "Choose An Active Category.";

        /// <summary>The category is one of the activity categories, which the Activities page fills (procedure result -6).</summary>
        public const string CalendarItemActivityCategory = "Activities Are Added On The Activities Page.";

        /// <summary>The description is longer than its column.</summary>
        public const string CalendarItemDescriptionTooLong = "Description Must Be At Most 2000 Characters.";

        /// <summary>The location is longer than its column.</summary>
        public const string CalendarItemLocationTooLong = "Location / Venue Must Be At Most 150 Characters.";

        /// <summary>The celebrant or coordinator is longer than its column.</summary>
        public const string CalendarItemCoordinatorTooLong = "Celebrant / Coordinator Must Be At Most 100 Characters.";

        /// <summary>The target audience is longer than its column.</summary>
        public const string CalendarItemAudienceTooLong = "Target Audience Must Be At Most 100 Characters.";

        /// <summary>The start is missing.</summary>
        public const string CalendarItemStartRequired = "Start Date And Time Is Required.";

        /// <summary>The end is missing.</summary>
        public const string CalendarItemEndRequired = "End Date And Time Is Required.";

        /// <summary>The end is before the start (or not after it for a timed item).</summary>
        public const string CalendarItemEndBeforeStart = "End Must Be After The Start.";

        /// <summary>A single item spans more than 31 days.</summary>
        public const string CalendarItemSpanTooLong = "An Item Can Span At Most 31 Days.";

        /// <summary>A recurring item does not start and end on the same day.</summary>
        public const string CalendarItemRecurringSameDay = "A Recurring Item Must Start And End On The Same Day.";

        /// <summary>The recurrence is not one of the five choices.</summary>
        public const string CalendarItemRecurrenceInvalid = "Choose A Valid Recurrence.";

        /// <summary>The last day of a recurrence is before the first day.</summary>
        public const string CalendarItemRecursUntilInvalid = "Repeat Until Must Not Be Before The Start Date.";

        /// <summary>The reminder is not one of the choices.</summary>
        public const string CalendarItemReminderInvalid = "Choose A Valid Reminder.";

        /// <summary>The status is not one of the six statuses.</summary>
        public const string CalendarItemStatusInvalid = "Choose A Valid Status.";

        /// <summary>Another single item of the parish at the same location overlaps the time.</summary>
        public const string CalendarItemConflict = "Another Calendar Item Uses This Location At The Same Time.";

        /// <summary>The end time of a service, a rehearsal or a pair of default times is not after the start.</summary>
        public const string WorshipEndTimeInvalid = "End Time Must Be After Start Time.";

        /// <summary>The office timings of the worship settings are missing (null in the request, script 887).</summary>
        public const string OfficeTimingsRequired = "Office Timings Are Required.";

        /// <summary>The worship settings carry more office timings than a parish may have (three per day).</summary>
        public const string OfficeTimingsTooMany = "At Most 21 Office Timings Can Be Added.";

        /// <summary>The day of an office timing is not a week day.</summary>
        public const string OfficeTimingDayInvalid = "Choose A Valid Day.";

        /// <summary>The opening time of an office timing is missing.</summary>
        public const string OfficeTimingOpensRequired = "Opening Time Is Required.";

        /// <summary>The closing time of an office timing is missing.</summary>
        public const string OfficeTimingClosesRequired = "Closing Time Is Required.";

        /// <summary>The closing time of an office timing is not after its opening time.</summary>
        public const string OfficeTimingClosesInvalid = "Closing Time Must Be After Opening Time.";

        /// <summary>Two office timings of the same day overlap.</summary>
        public const string OfficeTimingOverlap = "Office Timings Of The Same Day Must Not Overlap.";

        /// <summary>The procedure refused an office timing (a day, a time or an overlap the validator did not see).</summary>
        public const string OfficeTimingInvalid = "One Or More Office Timings Are Not Valid.";

        /// <summary>The status of a schedule item or a rehearsal is missing or out of range.</summary>
        public const string WorshipStatusRequired = "Status Is Required.";

        /// <summary>The service title is missing.</summary>
        public const string WorshipServiceTitleRequired = "Service Title Is Required.";

        /// <summary>The service title is longer than its column.</summary>
        public const string WorshipServiceTitleTooLong = "Service Title Must Be 50 Characters Or Fewer.";

        /// <summary>The service date is missing.</summary>
        public const string WorshipServiceDateRequired = "Service Date Is Required.";

        /// <summary>The start time of a service is missing.</summary>
        public const string WorshipServiceStartRequired = "Start Time Is Required.";

        /// <summary>The end time of a service is missing.</summary>
        public const string WorshipServiceEndRequired = "End Time Is Required.";

        /// <summary>The place of a service is missing.</summary>
        public const string WorshipServicePlaceRequired = "Place Is Required.";

        /// <summary>The place of a service is longer than its column.</summary>
        public const string WorshipServicePlaceTooLong = "Place Must Be 50 Characters Or Fewer.";

        /// <summary>The schedule memo is longer than the request bound.</summary>
        public const string WorshipServiceMemoTooLong = "Schedule Memo Must Be 20000 Characters Or Fewer.";

        /// <summary>The worship service (or the source of a clone, or the service of an item, rehearsal or team) is not a valid identifier.</summary>
        public const string WorshipServiceInvalid = "The Selected Worship Service Is Not Valid.";

        /// <summary>The parish has a live service with the title.</summary>
        public const string WorshipServiceTitleExists = "Service Title Already Exists.";

        /// <summary>Another live service of the parish starts at the same date and time (P52).</summary>
        public const string WorshipServiceStartTaken = "Another Worship Service Starts At This Date And Time.";

        /// <summary>The title of a schedule item is missing.</summary>
        public const string WorshipItemTitleRequired = "Title Is Required.";

        /// <summary>The title of a schedule item is longer than its column.</summary>
        public const string WorshipItemTitleTooLong = "Title Must Be 100 Characters Or Fewer.";

        /// <summary>The duration of a schedule item is missing.</summary>
        public const string WorshipItemDurationRequired = "Duration Is Required.";

        /// <summary>The duration of a schedule item is longer than its column.</summary>
        public const string WorshipItemDurationTooLong = "Duration Must Be 50 Characters Or Fewer.";

        /// <summary>The order number of a schedule item is out of range.</summary>
        public const string WorshipItemOrderInvalid = "Order No Must Be Between 1 And 999.";

        /// <summary>The team of a schedule item is missing.</summary>
        public const string WorshipItemTeamRequired = "Team Is Required.";

        /// <summary>Led By of a schedule item is missing.</summary>
        public const string WorshipItemLedByRequired = "Led By Is Required.";

        /// <summary>Led By of a schedule item is longer than its column.</summary>
        public const string WorshipItemLedByTooLong = "Led By Must Be 100 Characters Or Fewer.";

        /// <summary>A schedule item has more songs than allowed.</summary>
        public const string WorshipItemSongsTooMany = "At Most 20 Songs Can Be Added.";

        /// <summary>A song is given twice for a schedule item.</summary>
        public const string WorshipItemSongDuplicate = "A Song Can Be Added Only Once.";

        /// <summary>The schedule item is not a valid identifier.</summary>
        public const string WorshipItemInvalid = "The Selected Schedule Item Is Not Valid.";

        /// <summary>The service has a live item with the order number.</summary>
        public const string WorshipItemOrderExists = "This Order No Already Exists In The Service.";

        /// <summary>The team of a schedule item is not a live team of the item's service.</summary>
        public const string WorshipItemTeamInvalid = "The Selected Team Is Not A Team Of This Service.";

        /// <summary>A song of a schedule item is not a live song of the parish (or not a valid identifier).</summary>
        public const string WorshipItemSongInvalid = "A Selected Song Is Not A Song Of The Parish.";

        /// <summary>A live rehearsal uses the schedule item.</summary>
        public const string WorshipItemInUse = "This Schedule Item Is Used By A Rehearsal And Cannot Be Deleted.";

        /// <summary>The schedule item of a rehearsal is missing.</summary>
        public const string RehearsalItemRequired = "Schedule Is Required.";

        /// <summary>The title of a rehearsal is missing.</summary>
        public const string RehearsalTitleRequired = "Title Is Required.";

        /// <summary>The title of a rehearsal is longer than its column.</summary>
        public const string RehearsalTitleTooLong = "Title Must Be 100 Characters Or Fewer.";

        /// <summary>The date of a rehearsal is missing.</summary>
        public const string RehearsalDateRequired = "Rehearsal Date Is Required.";

        /// <summary>The description of a rehearsal is longer than its column.</summary>
        public const string RehearsalDescriptionTooLong = "Description Must Be 500 Characters Or Fewer.";

        /// <summary>The rehearsal is not a valid identifier.</summary>
        public const string RehearsalInvalid = "The Selected Rehearsal Is Not Valid.";

        /// <summary>The schedule item of a rehearsal is not a live item of the rehearsal's service.</summary>
        public const string RehearsalItemInvalid = "The Selected Schedule Is Not An Item Of This Service.";

        /// <summary>The team name is missing.</summary>
        public const string WorshipTeamNameRequired = "Team Name Is Required.";

        /// <summary>The team name is longer than its column.</summary>
        public const string WorshipTeamNameTooLong = "Team Name Must Be 100 Characters Or Fewer.";

        /// <summary>The description of a team is longer than its column.</summary>
        public const string WorshipTeamDescriptionTooLong = "Description Must Be 500 Characters Or Fewer.";

        /// <summary>A team has more members than allowed.</summary>
        public const string WorshipTeamMembersTooMany = "At Most 100 Members Can Be Added.";

        /// <summary>A user is given twice for a team.</summary>
        public const string WorshipTeamMemberDuplicate = "A Member Can Be Added Only Once.";

        /// <summary>The user of a member row is missing.</summary>
        public const string WorshipTeamMemberRequired = "Member Is Required.";

        /// <summary>The worship role of a member row is missing.</summary>
        public const string WorshipTeamMemberRoleRequired = "Role Is Required.";

        /// <summary>The team is not a valid identifier.</summary>
        public const string WorshipTeamInvalid = "The Selected Team Is Not Valid.";

        /// <summary>The scope has a live team with the name.</summary>
        public const string WorshipTeamExists = "Team Name Already Exists.";

        /// <summary>A member of a team is not an active user of the parish.</summary>
        public const string WorshipTeamMemberInvalid = "A Selected Member Is Not An Active User Of The Parish.";

        /// <summary>The role of a member is not a live worship role of the parish.</summary>
        public const string WorshipTeamRoleInvalid = "A Selected Role Is Not A Worship Role Of The Parish.";

        /// <summary>A live schedule item of a live service uses the team.</summary>
        public const string WorshipTeamInUse = "This Team Is Used By A Schedule Item And Cannot Be Deleted.";

        /// <summary>The worship role name is missing.</summary>
        public const string WorshipRoleNameRequired = "Role Name Is Required.";

        /// <summary>The worship role name is longer than its column.</summary>
        public const string WorshipRoleNameTooLong = "Role Name Must Be 50 Characters Or Fewer.";

        /// <summary>The worship role is not a valid identifier.</summary>
        public const string WorshipRoleInvalid = "The Selected Role Is Not Valid.";

        /// <summary>The parish has a live worship role with the name.</summary>
        public const string WorshipRoleExists = "Role Already Exists.";

        /// <summary>A member of a live team uses the worship role.</summary>
        public const string WorshipRoleInUse = "This Role Is Used By A Team And Cannot Be Deleted.";

        /// <summary>The pastor message is missing.</summary>
        public const string PastorMessageRequired = "Message Is Required.";

        /// <summary>The pastor message is longer than the request bound.</summary>
        public const string PastorMessageTooLong = "Message Must Be 20000 Characters Or Fewer.";

        /// <summary>The title of an announcement is missing.</summary>
        public const string AnnouncementTitleRequired = "Announcement Title Is Required.";

        /// <summary>The title of an announcement is longer than its column.</summary>
        public const string AnnouncementTitleTooLong = "Announcement Title Must Be 200 Characters Or Fewer.";

        /// <summary>The content of an announcement is missing.</summary>
        public const string AnnouncementContentRequired = "Announcement Is Required.";

        /// <summary>The content of an announcement is longer than the request bound.</summary>
        public const string AnnouncementContentTooLong = "Announcement Must Be 20000 Characters Or Fewer.";

        /// <summary>The first day of an announcement is missing.</summary>
        public const string AnnouncementDateFromRequired = "Date From Is Required.";

        /// <summary>The last day of an announcement, or of the list range, is before the first.</summary>
        public const string AnnouncementDateToBeforeDateFrom = "Date To Must Be On Or After Date From.";

        /// <summary>The audience of an announcement is empty.</summary>
        public const string AnnouncementAudienceRequired = "Post To Is Required.";

        /// <summary>An audience of an announcement is not one a parish may address (or the list is too long, repeats one, or holds a zero).</summary>
        public const string AnnouncementAudienceInvalid = "A Selected Audience Is Not Valid.";

        /// <summary>The announcement is not a valid identifier.</summary>
        public const string AnnouncementInvalid = "The Selected Announcement Is Not Valid.";

        /// <summary>The parish has a live announcement with the title.</summary>
        public const string AnnouncementTitleExists = "Announcement Title Already Exists.";

        /// <summary>The caller is neither the author of the announcement nor the Pastor (P66).</summary>
        public const string AnnouncementNotAuthor = "Only The Author Or The Pastor Can Change Or Delete This Announcement.";

        /// <summary>Only one date of the list range is given.</summary>
        public const string AnnouncementRangeIncomplete = "Choose Both Dates Of The Range.";

        /// <summary>The list range is longer than allowed.</summary>
        public const string AnnouncementRangeTooLong = "Choose A Date Range Of At Most One Year.";

        /// <summary>The type of a connect card is missing or not one of the four card types.</summary>
        public const string ConnectCardTypeRequired = "Card Type Is Required.";

        /// <summary>The name of a connect card is empty.</summary>
        public const string ConnectCardNameRequired = "Card Name Is Required.";

        /// <summary>The name of a connect card is longer than its column.</summary>
        public const string ConnectCardNameTooLong = "Card Name Must Be 150 Characters Or Fewer.";

        /// <summary>A connect card is shown to no role.</summary>
        public const string ConnectCardRolesRequired = "Show To Is Required.";

        /// <summary>A connect card is shown to more roles than allowed.</summary>
        public const string ConnectCardRolesTooMany = "At Most 20 Roles Can Be Chosen.";

        /// <summary>A role of a connect card is not one a parish may address (or is repeated, or not positive).</summary>
        public const string ConnectCardRoleInvalid = "A Selected Role Is Not Valid.";

        /// <summary>The first day of a connect card is missing.</summary>
        public const string ConnectCardDateFromRequired = "Date From Is Required.";

        /// <summary>The last day of a connect card is missing.</summary>
        public const string ConnectCardDateToRequired = "Date To Is Required.";

        /// <summary>The last day of a connect card is before the first.</summary>
        public const string ConnectCardDateToBeforeDateFrom = "Date To Must Be On Or After Date From.";

        /// <summary>The link of a connect card is longer than its column.</summary>
        public const string ConnectCardLinkTooLong = "Link Must Be 250 Characters Or Fewer.";

        /// <summary>The link of a connect card is not an absolute http or https address.</summary>
        public const string ConnectCardLinkInvalid = "Please Enter A Valid URL (http://www.example.com/index.html).";

        /// <summary>A Link Card has no link.</summary>
        public const string ConnectCardLinkRequired = "Link Is Required.";

        /// <summary>The content of a connect card is longer than the request bound.</summary>
        public const string ConnectCardContentTooLong = "Content Must Be 20000 Characters Or Fewer.";

        /// <summary>A Page or Quote Card has no content.</summary>
        public const string ConnectCardContentRequired = "Content Is Required.";

        /// <summary>The footer of a connect card is longer than its column.</summary>
        public const string ConnectCardFooterTooLong = "Footer Must Be 50 Characters Or Fewer.";

        /// <summary>A new card of a type other than the Quote Card has no background image.</summary>
        public const string ConnectCardBackgroundRequired = "Background Image Is Required.";

        /// <summary>A connect card image (a background or a gallery image) is larger than ConnectCardLimits.MaxImageBytes.</summary>
        public const string ConnectCardImageTooLarge = "The Image Must Be 2 MB Or Smaller.";

        /// <summary>The client's file name of a connect card image is longer than its column.</summary>
        public const string ConnectCardImageNameTooLong = "The File Name Must Be 255 Characters Or Fewer.";

        /// <summary>A connect card image is not a JPEG or PNG image (by its extension in the validator, by its signature in the service).</summary>
        public const string ConnectCardImageInvalid = "Choose A JPEG Or PNG Image.";

        /// <summary>A gallery image upload has no file, or an empty one.</summary>
        public const string ConnectCardImageRequired = "Image Is Required.";

        /// <summary>The connect card identifier of an update or an image upload is not valid.</summary>
        public const string ConnectCardInvalid = "The Selected Card Is Not Valid.";

        /// <summary>The caller is neither the author of the connect card nor the Pastor (P68).</summary>
        public const string ConnectCardNotAuthor = "Only The Author Or The Pastor Can Change Or Delete This Card.";

        /// <summary>The link, content, footer or background of a connect card do not fit its type.</summary>
        public const string ConnectCardTypeFieldsInvalid = "The Fields Do Not Fit The Card Type.";

        /// <summary>The parish has a live connect card with the name.</summary>
        public const string ConnectCardNameExists = "Card Name Already Exists.";

        /// <summary>The Gallery Card already has the most images.</summary>
        public const string ConnectCardImagesTooMany = "A Gallery Card Can Have At Most 10 Images.";

        /// <summary>The title of a blog or forum post is empty.</summary>
        public const string PostTitleRequired = "Title Is Required.";

        /// <summary>The title of a post is longer than its column.</summary>
        public const string PostTitleTooLong = "Title Must Be 100 Characters Or Fewer.";

        /// <summary>The date of a post is missing.</summary>
        public const string PostDateRequired = "Date Is Required.";

        /// <summary>The category of a post is missing.</summary>
        public const string PostCategoryRequired = "Category Is Required.";

        /// <summary>A post carries more tags than allowed.</summary>
        public const string PostTagsTooMany = "At Most 20 Tags Can Be Chosen.";

        /// <summary>A tag of a post is not one of the parish (or is repeated, or not positive).</summary>
        public const string PostTagInvalid = "A Selected Tag Is Not Valid.";

        /// <summary>The media link of a post is longer than its column.</summary>
        public const string PostMediaLinkTooLong = "Media Link Must Be 250 Characters Or Fewer.";

        /// <summary>The media link of a post is not an absolute http or https address.</summary>
        public const string PostMediaLinkInvalid = "Media Link Must Be A Valid Web Address.";

        /// <summary>The content of a post is empty.</summary>
        public const string PostContentRequired = "Content Is Required.";

        /// <summary>The content of a post is longer than the request bound.</summary>
        public const string PostContentTooLong = "Content Must Be 5000 Characters Or Fewer.";

        /// <summary>The image of a blog post is larger than PostLimits.MaxImageBytes.</summary>
        public const string PostImageTooLarge = "The Image Must Be 2 MB Or Smaller.";

        /// <summary>The client's file name of a post image is longer than its column.</summary>
        public const string PostImageNameTooLong = "The File Name Must Be 255 Characters Or Fewer.";

        /// <summary>The image of a post is not a JPEG or PNG image (by its extension in the validator, by its signature in the service).</summary>
        public const string PostImageInvalid = "Choose A JPEG Or PNG Image.";

        /// <summary>A forum post was sent with an image.</summary>
        public const string PostImageNotAllowed = "A Forum Post Cannot Have An Image.";

        /// <summary>The post identifier of an update, a comment or a reaction is not valid.</summary>
        public const string PostInvalid = "The Selected Post Is Not Valid.";

        /// <summary>The category of a post is not one of the parish.</summary>
        public const string PostCategoryInvalid = "The Selected Category Is Not Valid.";

        /// <summary>The parish has a live post of the kind with the title.</summary>
        public const string PostTitleExists = "Post Title Already Exists.";

        /// <summary>A comment is empty.</summary>
        public const string PostCommentRequired = "Comment Is Required.";

        /// <summary>A comment is longer than its column.</summary>
        public const string PostCommentTooLong = "Comment Must Be 500 Characters Or Fewer.";

        /// <summary>The comment identifier of an update is not valid.</summary>
        public const string PostCommentInvalid = "The Selected Comment Is Not Valid.";

        /// <summary>The caller is not the author of the comment to change.</summary>
        public const string PostCommentNotAuthor = "Only The Author Can Change This Comment.";

        /// <summary>The caller is not the author of the comment to delete, nor the Admin or the Pastor.</summary>
        public const string PostCommentCannotDelete = "Only The Author, The Admin Or The Pastor Can Delete This Comment.";

        /// <summary>The name of a survey is empty.</summary>
        public const string SurveyNameRequired = "Survey Name Is Required.";

        /// <summary>The name of a survey is longer than its column.</summary>
        public const string SurveyNameTooLong = "Survey Name Must Be 100 Characters Or Fewer.";

        /// <summary>The description of a survey is longer than its column.</summary>
        public const string SurveyDescriptionTooLong = "Description Must Be 500 Characters Or Fewer.";

        /// <summary>The survey identifier of an update or of a question is not valid.</summary>
        public const string SurveyInvalid = "The Selected Survey Is Not Valid.";

        /// <summary>The parish has a live survey with the name.</summary>
        public const string SurveyNameExists = "Survey Name Already Exists.";

        /// <summary>The text of a question is empty.</summary>
        public const string SurveyQuestionRequired = "Question Is Required.";

        /// <summary>The text of a question is longer than its column.</summary>
        public const string SurveyQuestionTooLong = "Question Must Be 200 Characters Or Fewer.";

        /// <summary>The field type of a question is not Text, Single Choice or Multiple Choice.</summary>
        public const string SurveyFieldTypeInvalid = "Field Type Is Required.";

        /// <summary>The order of a question is not a positive number.</summary>
        public const string SurveySortOrderInvalid = "Order Must Be A Positive Number.";

        /// <summary>A choice question has fewer than two options, a text question has options, or two options are the same.</summary>
        public const string SurveyOptionsMisfit = "The Options Do Not Fit The Field Type.";

        /// <summary>A question has more options than the request bound.</summary>
        public const string SurveyOptionsTooMany = "A Question Can Have At Most 20 Options.";

        /// <summary>An option of a question is empty.</summary>
        public const string SurveyOptionRequired = "Option Is Required.";

        /// <summary>An option of a question is longer than its column.</summary>
        public const string SurveyOptionTooLong = "Option Must Be 50 Characters Or Fewer.";

        /// <summary>The survey has a live question with the text.</summary>
        public const string SurveyQuestionExists = "This Question Already Exists In The Survey.";

        /// <summary>The question identifier of an update is not valid.</summary>
        public const string SurveyQuestionInvalid = "The Selected Question Is Not Valid.";

        /// <summary>The survey of the Survey Form is not open (not active, deleted, of another parish, or without questions).</summary>
        public const string SurveyNotOpen = "This Survey Is Not Open For Answers.";

        /// <summary>The caller answered the survey already (one response per user and survey).</summary>
        public const string SurveyAlreadyAnswered = "You Have Already Answered This Survey.";

        /// <summary>The answers do not fit the questions of the survey.</summary>
        public const string SurveyAnswersMisfit = "The Answers Do Not Fit The Questions.";

        /// <summary>A required question has no answer.</summary>
        public const string SurveyRequiredMissing = "Answer Every Required Question.";

        /// <summary>No answer was sent.</summary>
        public const string SurveyNoAnswer = "Answer At Least One Question.";

        /// <summary>A text answer is longer than its column.</summary>
        public const string SurveyAnswerTooLong = "Answer Must Be 1000 Characters Or Fewer.";

        /// <summary>A response has more answer rows than the request bound.</summary>
        public const string SurveyAnswersTooMany = "A Response Can Have At Most 1000 Answers.";

        /// <summary>The first year of the audit report is outside the years a report may cover.</summary>
        public const string AuditReportFromYearInvalid = "From Year Must Be Between 1800 And 2200.";

        /// <summary>The last year of the audit report is outside the years a report may cover.</summary>
        public const string AuditReportToYearInvalid = "To Year Must Be Between 1800 And 2200.";

        /// <summary>The last year of the audit report is before the first.</summary>
        public const string AuditReportToYearBeforeFromYear = "To Year Cannot Be Before From Year.";

        /// <summary>The audit report covers more years than allowed.</summary>
        public const string AuditReportTooManyYears = "The Report Can Cover At Most 50 Years.";

        /// <summary>The category of the audit report is not one of the list.</summary>
        public const string AuditReportCategoryInvalid = "The Selected Category Is Not Valid.";

        /// <summary>A print would hold more rows than ReportLimits.PrintRowsMax (decision P74).</summary>
        public const string ReportTooManyRowsToPrint = "Too Many Rows To Print. Narrow The Filters Or Export To Excel.";

        /// <summary>An export would hold more rows than ReportLimits.ExportRowsMax (decision P74).</summary>
        public const string ReportTooManyRowsToExport = "Too Many Rows To Export. Narrow The Filters.";

        /// <summary>A report range has no first day.</summary>
        public const string ReportFromDateRequired = "Date From Is Required.";

        /// <summary>A report range has no last day.</summary>
        public const string ReportToDateRequired = "Date To Is Required.";

        /// <summary>The last date of birth of the parish member report is before the first.</summary>
        public const string ReportBirthToBeforeBirthFrom = "Date Of Birth To Cannot Be Before Date Of Birth From.";

        /// <summary>The gender filter is neither male (0) nor female (1).</summary>
        public const string ReportGenderInvalid = "The Selected Gender Is Not Valid.";

        /// <summary>The marital status filter is neither single (1) nor married (2).</summary>
        public const string ReportMaritalStatusInvalid = "The Selected Marital Status Is Not Valid.";

        /// <summary>The directory type is not one of the six.</summary>
        public const string DirectoryTypeInvalid = "The Selected Directory Is Not Valid.";

        /// <summary>The year of the family statistics is outside ReportLimits.YearMin to ReportLimits.YearMax.</summary>
        public const string ReportYearInvalid = "Year Must Be Between 1800 And 2200.";

        /// <summary>The church of the family statistics is not an identifier.</summary>
        public const string ReportChurchInvalid = "The Selected Parish Or Mission Parish Is Not Valid.";

        /// <summary>The ministry kind of a ministry report is not association, council or community.</summary>
        public const string ReportMinistryKindInvalid = "The Selected Ministry Type Is Not Valid.";

        /// <summary>The ministry of the ministry members report is not an identifier.</summary>
        public const string ReportMinistryInvalid = "The Selected Ministry Is Not Valid.";

        /// <summary>The mailing label target is not one of the six.</summary>
        public const string MailingLabelTargetInvalid = "The Selected Target Is Not Valid.";

        /// <summary>The mailing label format is not one of the five.</summary>
        public const string MailingLabelFormatInvalid = "The Selected Label Format Is Not Valid.";

        /// <summary>A family format was asked for the staff, the clergy or the religious people, who have no family.</summary>
        public const string MailingLabelFormatNotForTarget = "The Selected Label Format Is Only Available For Families And Members.";

        /// <summary>More labels than ReportLimits.LabelRowsMax (decision P75).</summary>
        public const string MailingLabelTooMany = "Too Many Labels To Print At Once (More Than 3,000). Choose A Smaller Group.";

        /// <summary>The custom report type is not one of the five of a parish.</summary>
        public const string CustomReportTypeInvalid = "The Selected Report Type Is Not Valid.";

        /// <summary>The custom report has no name.</summary>
        public const string CustomReportNameRequired = "Report Name Is Required.";

        /// <summary>The custom report name starts or ends with a space (two names that differ only by a trailing space would pass the unique index).</summary>
        public const string CustomReportNameSpaces = "Report Name Cannot Start Or End With A Space.";

        /// <summary>The custom report name is longer than CustomReportLimits.NameMaxLength.</summary>
        public const string CustomReportNameTooLong = "Report Name Cannot Exceed 50 Characters.";

        /// <summary>The custom report description is longer than CustomReportLimits.DescriptionMaxLength.</summary>
        public const string CustomReportDescriptionTooLong = "Report Description Cannot Exceed 500 Characters.";

        /// <summary>No column was chosen.</summary>
        public const string CustomReportColumnsRequired = "Choose At Least One Column.";

        /// <summary>More columns than CustomReportLimits.ColumnsMax.</summary>
        public const string CustomReportColumnsTooMany = "A Report Can Hold At Most 60 Columns.";

        /// <summary>A column id is not an identifier or is chosen twice.</summary>
        public const string CustomReportColumnRepeated = "Each Column Can Be Chosen Only Once.";

        /// <summary>A chosen column is not a catalogue column of the report type (Parish.usp_CustomReport_Manage -2).</summary>
        public const string CustomReportColumnsInvalid = "A Selected Column Is Not Valid For The Report Type.";

        /// <summary>The custom report of an edit or a run is not an identifier.</summary>
        public const string CustomReportInvalid = "The Selected Report Is Not Valid.";

        /// <summary>The name is used by another live report of the parish (-99).</summary>
        public const string CustomReportNameUsed = "A Report With This Name Already Exists.";

        /// <summary>The Virtual Store category name is missing.</summary>
        public const string StoreCategoryNameRequired = "Category Name Is Required.";

        /// <summary>The Virtual Store category name is longer than StoreLimits.CategoryNameMaxLength.</summary>
        public const string StoreCategoryNameTooLong = "Category Name Must Be 100 Characters Or Fewer.";

        /// <summary>The Virtual Store category description is longer than StoreLimits.CategoryDescriptionMaxLength.</summary>
        public const string StoreCategoryDescriptionTooLong = "Description Must Be 500 Characters Or Fewer.";

        /// <summary>The display order of a category is outside 1 to 999.</summary>
        public const string StoreDisplayOrderInvalid = "Display Order Must Be Between 1 And 999.";

        /// <summary>The Virtual Store category of a request is not an identifier.</summary>
        public const string StoreCategoryInvalid = "The Selected Category Is Not Valid.";

        /// <summary>The category name is used by another live category of the parish (-99).</summary>
        public const string StoreCategoryNameExists = "A Category With This Name Already Exists.";

        /// <summary>The category still holds items, archived ones included, so it cannot be deleted (-4).</summary>
        public const string StoreCategoryHasItems = "This Category Has Items And Cannot Be Deleted. Set In Use To No Instead.";

        /// <summary>Validation: the unit name is empty.</summary>
        public const string StoreUnitNameRequired = "Unit Name Is Required.";

        /// <summary>Validation: the unit name is longer than StoreLimits.UnitNameMaxLength.</summary>
        public const string StoreUnitNameTooLong = "Unit Name Must Be 30 Characters Or Fewer.";

        /// <summary>The unit name is used by a system unit or a unit of the parish (-99).</summary>
        public const string StoreUnitNameExists = "A Unit With This Name Already Exists.";

        /// <summary>Items use the unit, so it cannot be deleted or switched off (-4).</summary>
        public const string StoreUnitInUse = "Items Use This Unit, So It Cannot Be Deleted.";

        /// <summary>A system unit is shared by every parish and cannot be changed or deleted (-5).</summary>
        public const string StoreUnitIsSystem = "A System Unit Cannot Be Changed Or Deleted.";

        /// <summary>The category of an item is missing.</summary>
        public const string StoreItemCategoryRequired = "Category Is Required.";

        /// <summary>The category of an item is not a live category in use of the parish (-4).</summary>
        public const string StoreItemCategoryNotInUse = "The Selected Category Is Not In Use.";

        /// <summary>The item name is missing.</summary>
        public const string StoreItemNameRequired = "Item Name Is Required.";

        /// <summary>The item name is longer than StoreLimits.ItemNameMaxLength.</summary>
        public const string StoreItemNameTooLong = "Item Name Must Be 150 Characters Or Fewer.";

        /// <summary>The item code is longer than StoreLimits.ItemCodeMaxLength.</summary>
        public const string StoreItemCodeTooLong = "Item Code Must Be 30 Characters Or Fewer.";

        /// <summary>The short description is longer than StoreLimits.ShortDescriptionMaxLength.</summary>
        public const string StoreShortDescriptionTooLong = "Short Description Must Be 250 Characters Or Fewer.";

        /// <summary>The full description is longer than StoreLimits.FullDescriptionMaxLength.</summary>
        public const string StoreFullDescriptionTooLong = "Full Description Must Be 2000 Characters Or Fewer.";

        /// <summary>The quantity is negative.</summary>
        public const string StoreQuantityNegative = "Quantity Cannot Be Less Than Zero.";

        /// <summary>The quantity is larger than StoreLimits.QuantityMax.</summary>
        public const string StoreQuantityTooLarge = "Quantity Must Be 99999 Or Fewer.";

        /// <summary>An adjustment would leave the quantity outside 0 to 99,999 (-11).</summary>
        public const string StoreQuantityOutOfRange = "The Quantity Must Stay Between 0 And 99999.";

        /// <summary>The unit is not 1 to 5.</summary>
        public const string StoreUnitInvalid = "The Selected Unit Is Not Valid.";

        /// <summary>The low stock level is outside 0 to 99,998.</summary>
        public const string StoreLowStockLevelInvalid = "Low Stock Level Must Be Between 0 And 99998.";

        /// <summary>The price is outside 0.00 to 999,999.99 or has more than two decimals.</summary>
        public const string StorePriceInvalid = "Price Must Be Between 0.00 And 999999.99.";

        /// <summary>The note of the price is longer than StoreLimits.PriceNoteMaxLength.</summary>
        public const string StorePriceNoteTooLong = "Price Note Must Be 50 Characters Or Fewer.";

        /// <summary>The note for the office is longer than StoreLimits.NotesForOfficeMaxLength.</summary>
        public const string StoreNotesTooLong = "Notes For Office Must Be 1000 Characters Or Fewer.";

        /// <summary>The reason of a quantity change is longer than StoreLimits.ReasonMaxLength.</summary>
        public const string StoreReasonTooLong = "Reason Must Be 100 Characters Or Fewer.";

        /// <summary>The item of a request is not an identifier.</summary>
        public const string StoreItemInvalid = "The Selected Item Is Not Valid.";

        /// <summary>The item name is used by another live item of the category (-99).</summary>
        public const string StoreItemNameExists = "An Item With This Name Already Exists In This Category.";

        /// <summary>The item code is used by another live item of the parish (-98).</summary>
        public const string StoreItemCodeExists = "This Item Code Is Already Used.";

        /// <summary>The item was changed by someone else since the form was read (-8).</summary>
        public const string StoreItemChanged = "This Item Was Changed By Someone Else. Please Reload.";

        /// <summary>The item is not a Draft that was never published, so it cannot be deleted (-9).</summary>
        public const string StoreItemNotDeletable = "Only A Draft That Was Never Published Can Be Deleted. Archive The Item Instead.";

        /// <summary>The item is not in a state that allows the action (-12), for example an archived item is changed before it is restored.</summary>
        public const string StoreItemStatusInvalid = "The Item Is Not In A State That Allows This Action.";

        /// <summary>No item was selected for a status change or the quantity grid.</summary>
        public const string StoreItemsRequired = "Select At Least One Item.";

        /// <summary>More than StoreLimits.BulkMax items were sent, or one item twice.</summary>
        public const string StoreItemsTooMany = "Select At Most 200 Different Items.";

        /// <summary>The status operation is not 1 to 6.</summary>
        public const string StoreOperationInvalid = "The Selected Action Is Not Valid.";

        /// <summary>A status change or the quantity grid changed no item.</summary>
        public const string StoreItemsNotChanged = "No Selected Item Could Be Changed.";

        /// <summary>The count of the items a status change or the quantity grid changed: {0} the number.</summary>
        public static readonly System.Text.CompositeFormat StoreItemsUpdated = System.Text.CompositeFormat.Parse("{0} Items Updated Successfully.");

        /// <summary>A Stock In was posted.</summary>
        public const string StoreStockAdded = "Stock Added Successfully.";

        /// <summary>A Stock Out was posted.</summary>
        public const string StoreStockRemoved = "Stock Removed Successfully.";

        /// <summary>An Adjustment was posted.</summary>
        public const string StoreStockAdjusted = "Stock Adjusted Successfully.";

        /// <summary>An Adjustment to the quantity the item already has: nothing was posted.</summary>
        public const string StoreStockNotChanged = "The Quantity Is Already Correct.";

        /// <summary>A movement was reversed.</summary>
        public const string StoreMovementReversed = "Movement Reversed Successfully.";

        /// <summary>The count of the items a Stock In grid stocked in: {0} the number.</summary>
        public static readonly System.Text.CompositeFormat StoreStockBulkStockedIn = System.Text.CompositeFormat.Parse("{0} Items Stocked In Successfully.");

        /// <summary>The count of the items a bulk adjustment changed: {0} the number.</summary>
        public static readonly System.Text.CompositeFormat StoreStockBulkAdjusted = System.Text.CompositeFormat.Parse("{0} Items Adjusted Successfully.");

        /// <summary>A bulk adjustment changed no item (every counted quantity was the current one).</summary>
        public const string StoreStockNotAdjusted = "No Item Needed An Adjustment.";

        /// <summary>An adjustment, a reversal or a quantity change has no reason (-13).</summary>
        public const string StoreReasonRequired = "A Reason Is Required.";

        /// <summary>A Stock Out or a reversal would take more than the physical stock (-14).</summary>
        public const string StoreQuantityExceedsStock = "Quantity Cannot Exceed Physical Stock.";

        /// <summary>The source of a Stock In or the reason of a Stock Out is not an allowed value (-15).</summary>
        public const string StoreSourceReasonInvalid = "Please Choose A Valid Source Or Reason.";

        /// <summary>The movement is a reversal or was already reversed (-16).</summary>
        public const string StoreMovementNotReversible = "This Movement Cannot Be Reversed.";

        /// <summary>The movement date is in the future or older than five years (-17).</summary>
        public const string StoreMovementDateInvalid = "The Date Cannot Be In The Future Or More Than Five Years Ago.";

        /// <summary>The quantity of a Stock In or a Stock Out is not 1 to 99,999.</summary>
        public const string StoreStockQuantityInvalid = "Quantity Must Be Between 1 And 99999.";

        /// <summary>The counted quantity of an adjustment is not 0 to 99,999.</summary>
        public const string StoreCountedQuantityInvalid = "Counted Quantity Must Be Between 0 And 99999.";

        /// <summary>The reason of a stock movement is longer than StoreLimits.StockReasonMaxLength.</summary>
        public const string StoreStockReasonTooLong = "Reason Must Be 250 Characters Or Fewer.";

        /// <summary>The reference of a stock movement is longer than StoreLimits.StockReferenceMaxLength.</summary>
        public const string StoreReferenceTooLong = "Reference Must Be 100 Characters Or Fewer.";

        /// <summary>The notes of a stock movement are longer than StoreLimits.StockNotesMaxLength.</summary>
        public const string StoreStockNotesTooLong = "Notes Must Be 500 Characters Or Fewer.";

        /// <summary>The key of a submission is empty, too long or has characters other than letters, digits, hyphens and underscores.</summary>
        public const string StoreIdempotencyKeyInvalid = "The Submission Key Is Not Valid.";

        /// <summary>The source of a Stock In is not 1 or 2.</summary>
        public const string StoreSourceInvalid = "Please Choose Where The Stock Came From.";

        /// <summary>The reason code of a Stock Out is not 1 to 4.</summary>
        public const string StoreReasonCodeInvalid = "Please Choose A Reason For Removing The Stock.";

        /// <summary>The movement of a request is not an identifier.</summary>
        public const string StoreMovementInvalid = "The Selected Movement Is Not Valid.";

        /// <summary>A bulk adjustment has no row, more than 200 rows or the same item twice.</summary>
        public const string StoreAdjustmentRowsInvalid = "Choose Between 1 And 200 Different Items.";

        /// <summary>The movement type filter is not 1 to 5.</summary>
        public const string StoreMovementTypeInvalid = "The Selected Movement Type Is Not Valid.";

        /// <summary>The first day of a period is after the last day.</summary>
        public const string StoreDateRangeInvalid = "The Start Date Cannot Be After The End Date.";

        /// <summary>A sale was completed (Phase B, feature 120).</summary>
        public const string StoreSaleSaved = "Sale Completed Successfully.";

        /// <summary>A return and its refund were recorded (feature 121).</summary>
        public const string StoreReturnSaved = "Return Recorded Successfully.";

        /// <summary>The discount is above the limit of the role of the caller (-21).</summary>
        public const string StoreDiscountNotAllowed = "This Discount Is Above The Limit For Your Role.";

        /// <summary>The payments do not cover the total, or the change is not covered by the cash paid (-22).</summary>
        public const string StorePaymentInsufficient = "The Payments Do Not Cover The Total, Or The Change Is Not Covered By Cash.";

        /// <summary>A line of the sale is more than the physical stock (-23).</summary>
        public const string StoreSaleStockShort = "There Is Not Enough Stock For One Of The Items.";

        /// <summary>An item of the sale is archived, has no price or is not an item of the parish (-24).</summary>
        public const string StoreItemNotSellable = "One Of The Items Cannot Be Sold.";

        /// <summary>The return period of the sale has passed (-25).</summary>
        public const string StoreReturnPeriodPassed = "The Return Period For This Sale Has Passed.";

        /// <summary>A return quantity is more than what can still be returned (-26).</summary>
        public const string StoreReturnQuantityTooHigh = "A Return Quantity Is More Than What Can Still Be Returned.";

        /// <summary>The payment method or the refund method is not 1 to 4 (-27).</summary>
        public const string StoreMethodInvalid = "The Payment Or Refund Method Is Not Valid.";

        /// <summary>A sale has no line or more than 100 lines, or the same item twice (-28).</summary>
        public const string StoreSaleLinesInvalid = "A Sale Needs Between 1 And 100 Different Items.";

        /// <summary>The submission key was already used with other values (-29).</summary>
        public const string StoreKeyConflict = "This Submission Key Was Already Used With Different Values.";

        /// <summary>A payment reference looks like a card number (-30).</summary>
        public const string StoreReferenceLooksLikeCard = "A Payment Reference Cannot Look Like A Card Number.";

        /// <summary>The sale of a request is not an identifier, or has neither an identifier nor a receipt number.</summary>
        public const string StoreSaleInvalid = "Enter A Sale Or A Receipt Number.";

        /// <summary>The return of a request is not an identifier.</summary>
        public const string StoreReturnInvalid = "The Selected Return Is Not Valid.";

        /// <summary>The member of a sale is not an identifier.</summary>
        public const string StoreMemberInvalid = "The Selected Member Is Not Valid.";

        /// <summary>The customer name is longer than 150 characters.</summary>
        public const string StoreCustomerNameTooLong = "Customer Name Must Be 150 Characters Or Fewer.";

        /// <summary>The notes of a sale are longer than 500 characters.</summary>
        public const string StoreSaleNotesTooLong = "Notes Must Be 500 Characters Or Fewer.";

        /// <summary>The notes of the hand-over of an order are longer than 250 characters (the note of the receipt and of the status history is nvarchar(250)).</summary>
        public const string StoreOrderCompleteNotesTooLong = "Notes Must Be 250 Characters Or Fewer.";

        /// <summary>The discount type is not 1 (percent) or 2 (amount), or a value is sent without a type.</summary>
        public const string StoreDiscountTypeInvalid = "The Discount Type Is Not Valid.";

        /// <summary>The discount value is negative, above 100 percent or above the amount limit.</summary>
        public const string StoreDiscountValueInvalid = "The Discount Value Is Not Valid.";

        /// <summary>A payment amount is not above 0 or is above the amount limit.</summary>
        public const string StorePaymentAmountInvalid = "Each Payment Amount Must Be Above 0.";

        /// <summary>A payment reference is longer than 50 characters.</summary>
        public const string StorePaymentReferenceTooLong = "Payment Reference Must Be 50 Characters Or Fewer.";

        /// <summary>A sale has more than four payments or the same method twice.</summary>
        public const string StorePaymentsInvalid = "Use Each Payment Method At Most Once.";

        /// <summary>The return reason is longer than 250 characters.</summary>
        public const string StoreReturnReasonTooLong = "Reason Must Be 250 Characters Or Fewer.";

        /// <summary>A return has no line, or the same sale line twice, or a quantity below 1.</summary>
        public const string StoreReturnLinesInvalid = "Choose At Least One Sale Line And A Quantity Of 1 Or More.";

        /// <summary>The sale status filter is not 1 to 3.</summary>
        public const string StoreSaleStatusInvalid = "The Selected Sale Status Is Not Valid.";

        /// <summary>The payment method filter is not 1 to 4.</summary>
        public const string StorePaymentMethodInvalid = "The Selected Payment Method Is Not Valid.";

        /// <summary>The tax rate is not from 0 to 100.</summary>
        public const string StoreTaxRateInvalid = "Tax Rate Must Be Between 0 And 100.";

        /// <summary>The receipt prefix is empty, longer than 10 characters or has a character other than a letter or a digit.</summary>
        public const string StoreReceiptPrefixInvalid = "Receipt Prefix Must Be 1 To 10 Letters Or Digits.";

        /// <summary>The receipt footer is longer than 250 characters.</summary>
        public const string StoreReceiptFooterTooLong = "Receipt Footer Must Be 250 Characters Or Fewer.";

        /// <summary>The return period is not from 0 to 3650 days.</summary>
        public const string StoreReturnPeriodInvalid = "Return Period Must Be Between 0 And 3650 Days.";

        /// <summary>The staff discount limit is not from 0 to 100 percent.</summary>
        public const string StoreStaffDiscountInvalid = "Staff Discount Limit Must Be Between 0 And 100.";

        /// <summary>A report period covers more than 366 days.</summary>
        public const string StoreReportPeriodTooLong = "The Period Cannot Be Longer Than 366 Days.";

        /// <summary>An order was placed from the cart (the reservation is held for the hold time).</summary>
        public const string StoreOrderPlaced = "Order Placed Successfully.";

        /// <summary>The status of an order was changed by the parish office.</summary>
        public const string StoreOrderStatusChanged = "Order Status Updated Successfully.";

        /// <summary>An order was completed at pickup and the receipt was created.</summary>
        public const string StoreOrderCompleted = "Order Completed Successfully.";

        /// <summary>An order was cancelled.</summary>
        public const string StoreOrderCancelled = "Order Cancelled Successfully.";

        /// <summary>The hold of an order was extended.</summary>
        public const string StoreOrderExtended = "Hold Extended Successfully.";

        /// <summary>A cart line was added, changed or removed.</summary>
        public const string StoreCartUpdated = "Cart Updated Successfully.";

        /// <summary>The cart was emptied.</summary>
        public const string StoreCartCleared = "Cart Cleared Successfully.";

        /// <summary>Ordering is not enabled for the store (refusal -31).</summary>
        public const string StoreOrderingDisabled = "Ordering Is Not Available At The Moment.";

        /// <summary>The signed-in user has no member profile in the parish (refusal -32).</summary>
        public const string StoreNoMemberProfile = "No Member Profile Was Found For Your Account In This Parish.";

        /// <summary>The cart is empty or has more lines than allowed (refusal -33).</summary>
        public const string StoreCartInvalid = "Your Cart Is Empty Or Has Too Many Items.";

        /// <summary>The stock is not enough for a line of the order (refusal -34).</summary>
        public const string StoreOrderStockShort = "There Is Not Enough Available Stock For One Of The Items.";

        /// <summary>An item cannot be ordered (refusal -35).</summary>
        public const string StoreItemNotOrderable = "One Of The Items Cannot Be Ordered Right Now.";

        /// <summary>The order cannot move to that status (refusal -36).</summary>
        public const string StoreOrderStatusMoveInvalid = "The Order Cannot Move To That Status.";

        /// <summary>The member has too many open orders (refusal -37).</summary>
        public const string StoreTooManyOpenOrders = "You Have Reached The Limit Of Open Orders.";

        /// <summary>The order is cancelled or its hold has expired (refusal -38).</summary>
        public const string StoreOrderClosed = "The Order Is Already Cancelled Or Has Expired.";

        /// <summary>The order identifier is missing or not above 0.</summary>
        public const string StoreOrderInvalid = "The Selected Order Is Not Valid.";

        /// <summary>The order status filter is not from 1 to 6.</summary>
        public const string StoreOrderStatusInvalid = "The Selected Order Status Is Not Valid.";

        /// <summary>The status an order is moved to is not Confirmed, Packed or Ready For Pickup.</summary>
        public const string StoreOrderToStatusInvalid = "Choose Confirmed, Packed Or Ready For Pickup.";

        /// <summary>The reason of a cancellation is missing.</summary>
        public const string StoreOrderReasonRequired = "A Reason Is Required.";

        /// <summary>The reason of a cancellation is longer than 250 characters.</summary>
        public const string StoreOrderReasonTooLong = "Reason Must Be 250 Characters Or Fewer.";

        /// <summary>The note of a status change is longer than 250 characters.</summary>
        public const string StoreOrderNoteTooLong = "Note Must Be 250 Characters Or Fewer.";

        /// <summary>The hours added to a hold are not from 1 to 720.</summary>
        public const string StoreOrderHoursInvalid = "Hours Must Be Between 1 And 720.";

        /// <summary>A delivery order was packed.</summary>
        public const string StoreDeliveryPacked = "Delivery Order Packed Successfully.";

        /// <summary>A delivery order was shipped (the stock was deducted).</summary>
        public const string StoreDeliveryShipped = "Delivery Order Shipped Successfully.";

        /// <summary>A delivery order is out for delivery.</summary>
        public const string StoreDeliveryOutForDelivery = "Delivery Order Is Out For Delivery.";

        /// <summary>A delivery order was delivered and the receipt was created.</summary>
        public const string StoreDeliveryDelivered = "Delivery Order Delivered Successfully.";

        /// <summary>A failed delivery was recorded.</summary>
        public const string StoreDeliveryFailed = "Delivery Failure Recorded Successfully.";

        /// <summary>A delivery order was returned to the parish.</summary>
        public const string StoreDeliveryReturned = "Delivery Order Returned To The Parish Successfully.";

        /// <summary>Delivery is not enabled: the setting is off, or the store or ordering is off (refusal -39).</summary>
        public const string StoreDeliveryDisabled = "Delivery Is Not Available At The Moment.";

        /// <summary>No active delivery zone covers the ZIP code (refusal -40).</summary>
        public const string StoreDeliveryNoZone = "The Parish Does Not Deliver To That ZIP Code.";

        /// <summary>The order is a delivery order and the step is a pickup step (refusal -41).</summary>
        public const string StoreDeliveryOrderPickupStep = "This Is A Delivery Order. Use The Delivery Steps.";

        /// <summary>The order is a pickup order and the step is a delivery step (refusal -42).</summary>
        public const string StoreNotADeliveryOrder = "This Is A Pickup Order And Has No Delivery Steps.";

        /// <summary>A ZIP prefix already belongs to another delivery zone (refusal -43).</summary>
        public const string StoreZonePrefixConflict = "A ZIP Prefix Already Belongs To Another Delivery Zone.";

        /// <summary>The delivery zone is used by an open delivery order (refusal -44).</summary>
        public const string StoreZoneInUse = "The Delivery Zone Is Used By An Open Delivery Order.";

        /// <summary>The payment on delivery is not allowed (refusal -45).</summary>
        public const string StoreCashOnDeliveryNotAllowed = "This Payment Option Is Not Available. Please Choose Online Payment.";

        /// <summary>The delivery zone name is used by another live zone (refusal -46).</summary>
        public const string StoreZoneNameExists = "A Delivery Zone With This Name Already Exists.";

        /// <summary>A delivery value (the fulfilment type, the address, the carrier, a zone value or a damaged item) is out of range (refusal -11 of the delivery actions).</summary>
        public const string StoreDeliveryValuesInvalid = "One Of The Delivery Values Is Not Valid.";

        /// <summary>The delivery zone identifier is missing or not above 0.</summary>
        public const string StoreZoneInvalid = "The Selected Delivery Zone Is Not Valid.";

        /// <summary>The zone name is missing.</summary>
        public const string StoreZoneNameRequired = "Zone Name Is Required.";

        /// <summary>The zone name is longer than 80 characters.</summary>
        public const string StoreZoneNameTooLong = "Zone Name Must Be 80 Characters Or Fewer.";

        /// <summary>The ZIP prefixes of a zone are missing, too many, too short, too long or hold other characters than letters, digits and hyphens.</summary>
        public const string StoreZipPrefixesInvalid = "Enter 1 To 40 ZIP Prefixes Of 3 To 10 Letters Or Digits, Separated By Commas.";

        /// <summary>The ZIP prefixes of a zone are longer than 200 characters.</summary>
        public const string StoreZipPrefixesTooLong = "ZIP Prefixes Must Be 200 Characters Or Fewer.";

        /// <summary>The fee of a zone is not from 0 to 99,999,999.99.</summary>
        public const string StoreZoneFeeInvalid = "Fee Must Be Between 0 And 99999999.99.";

        /// <summary>The free-above amount of a zone is not from 0 to 99,999,999.99.</summary>
        public const string StoreZoneFreeAboveInvalid = "Free Above Amount Must Be Above 0 And At Most 99999999.99.";

        /// <summary>The fulfilment type is not Pickup or Delivery.</summary>
        public const string StoreFulfilmentInvalid = "Choose Pickup Or Delivery.";

        /// <summary>A delivery order has no address.</summary>
        public const string StoreDeliveryAddressRequired = "A Delivery Address Is Required.";

        /// <summary>The recipient name is missing.</summary>
        public const string StoreRecipientNameRequired = "Recipient Name Is Required.";

        /// <summary>The recipient name is longer than 100 characters.</summary>
        public const string StoreRecipientNameTooLong = "Recipient Name Must Be 100 Characters Or Fewer.";

        /// <summary>The phone number of a delivery is not 5 to 30 characters of digits and + ( ) . / - and spaces.</summary>
        public const string StoreDeliveryPhoneInvalid = "Phone Must Be 5 To 30 Characters Of Digits And + ( ) . / - And Spaces.";

        /// <summary>The first address line is missing.</summary>
        public const string StoreAddressLine1Required = "Address Line 1 Is Required.";

        /// <summary>An address line is longer than 120 characters.</summary>
        public const string StoreAddressLineTooLong = "Address Lines Must Be 120 Characters Or Fewer.";

        /// <summary>The city is missing.</summary>
        public const string StoreDeliveryCityRequired = "City Is Required.";

        /// <summary>The city is longer than 80 characters.</summary>
        public const string StoreDeliveryCityTooLong = "City Must Be 80 Characters Or Fewer.";

        /// <summary>The state is missing.</summary>
        public const string StoreDeliveryStateRequired = "State Is Required.";

        /// <summary>The state is longer than 50 characters.</summary>
        public const string StoreDeliveryStateTooLong = "State Must Be 50 Characters Or Fewer.";

        /// <summary>The ZIP code is not 3 to 10 letters, digits, spaces or hyphens.</summary>
        public const string StoreZipInvalid = "ZIP Code Must Be 3 To 10 Letters, Digits, Spaces Or Hyphens.";

        /// <summary>The delivery instructions are longer than 300 characters.</summary>
        public const string StoreDeliveryInstructionsTooLong = "Delivery Instructions Must Be 300 Characters Or Fewer.";

        /// <summary>The carrier of a shipment is missing.</summary>
        public const string StoreCarrierRequired = "Carrier Is Required.";

        /// <summary>The carrier is longer than 60 characters.</summary>
        public const string StoreCarrierTooLong = "Carrier Must Be 60 Characters Or Fewer.";

        /// <summary>The tracking number is longer than 80 characters.</summary>
        public const string StoreTrackingNumberTooLong = "Tracking Number Must Be 80 Characters Or Fewer.";

        /// <summary>The note of a delivery step is longer than 300 characters.</summary>
        public const string StoreDeliveryNoteTooLong = "Note Must Be 300 Characters Or Fewer.";

        /// <summary>The reason of a failed delivery is longer than 300 characters.</summary>
        public const string StoreDeliveryReasonTooLong = "Reason Must Be 300 Characters Or Fewer.";

        /// <summary>The damaged items of a return are repeated, not above 0 or more than 100.</summary>
        public const string StoreDamagedItemsInvalid = "The Damaged Items Are Not Valid.";

        /// <summary>A return with a damaged item has no note.</summary>
        public const string StoreDamagedNoteRequired = "A Note Is Required When An Item Is Damaged.";

        /// <summary>The delivery note of the delivery setting is longer than 500 characters.</summary>
        public const string StoreDeliverySettingNoteTooLong = "Delivery Note Must Be 500 Characters Or Fewer.";

        /// <summary>The delivery setting is given without the choice about payment on delivery.</summary>
        public const string StoreCashOnDeliveryRequired = "Choose Whether Payment On Delivery Is Allowed.";

        /// <summary>The expiring hours filter is not from 1 to 720.</summary>
        public const string StoreExpiringHoursInvalid = "Expiring Hours Must Be Between 1 And 720.";

        /// <summary>The quantity of a cart line is not from 0 to 99999.</summary>
        public const string StoreCartQuantityInvalid = "Quantity Must Be Between 0 And 99999.";

        /// <summary>The hold time of the order settings is not from 1 to 720 hours.</summary>
        public const string StoreReservationHoursInvalid = "Hold Time Must Be Between 1 And 720 Hours.";

        /// <summary>The open orders limit of the order settings is not from 1 to 50.</summary>
        public const string StoreMaxOpenOrdersInvalid = "Open Orders Per Member Must Be Between 1 And 50.";

        /// <summary>The lines limit of the order settings is not from 1 to 100.</summary>
        public const string StoreMaxLinesInvalid = "Lines Per Order Must Be Between 1 And 100.";

        /// <summary>The pickup instructions are longer than 500 characters.</summary>
        public const string StorePickupInstructionsTooLong = "Pickup Instructions Must Be 500 Characters Or Fewer.";

        /// <summary>An item was published (the Activate action of the Items tab and the Dashboard).</summary>
        public const string StoreItemPublished = "Activated Successfully.";

        /// <summary>An item was unpublished (the Deactivate action of the Items tab and the Dashboard).</summary>
        public const string StoreItemUnpublished = "Deactivated Successfully.";

        /// <summary>A master record (a category or a unit) was switched on with Change Status.</summary>
        public const string StoreMasterActivated = "Activated Successfully.";

        /// <summary>A master record (a category or a unit) was switched off with Change Status.</summary>
        public const string StoreMasterDeactivated = "Deactivated Successfully.";

        /// <summary>An item was archived.</summary>
        public const string StoreItemArchived = "Item Archived Successfully.";

        /// <summary>An item was restored.</summary>
        public const string StoreItemRestored = "Item Restored Successfully.";

        /// <summary>The item photo is missing from the upload.</summary>
        public const string StoreImageRequired = "Image Is Required.";

        /// <summary>The item photo is larger than StoreLimits.MaxImageBytes.</summary>
        public const string StoreImageTooLarge = "The Image Must Be 2 MB Or Smaller.";

        /// <summary>The file name of an item photo is longer than StoreLimits.OriginalFileNameMaxLength.</summary>
        public const string StoreImageNameTooLong = "The File Name Must Be 255 Characters Or Fewer.";

        /// <summary>The item photo is not a JPEG or PNG image (by its extension or its content).</summary>
        public const string StoreImageInvalid = "Please Upload A JPEG Or PNG Image Under 2 MB.";

        /// <summary>The item already has the most photos (-3).</summary>
        public const string StoreImagesTooMany = "An Item Can Have At Most 5 Photos.";

        /// <summary>The photo of a request is not an identifier.</summary>
        public const string StoreImageIdInvalid = "The Selected Photo Is Not Valid.";

        /// <summary>The availability filter is not 1 to 3.</summary>
        public const string StoreAvailabilityInvalid = "The Selected Availability Is Not Valid.";

        /// <summary>The publish status filter is not 1 to 4.</summary>
        public const string StorePublishStatusInvalid = "The Selected Status Is Not Valid.";

        /// <summary>The text of the announcement of an item: {0} the item name, {1} the store name.</summary>
        public static readonly System.Text.CompositeFormat StoreAnnouncementText = System.Text.CompositeFormat.Parse("{0} Is Available At {1}.");

        /// <summary>The store name is missing.</summary>
        public const string StoreNameRequired = "Store Name Is Required.";

        /// <summary>The store name is longer than StoreLimits.StoreNameMaxLength.</summary>
        public const string StoreNameTooLong = "Store Name Must Be 100 Characters Or Fewer.";

        /// <summary>The about text is longer than StoreLimits.AboutMaxLength.</summary>
        public const string StoreAboutTooLong = "About The Store Must Be 1000 Characters Or Fewer.";

        /// <summary>The location is longer than StoreLimits.LocationMaxLength.</summary>
        public const string StoreLocationTooLong = "Location Must Be 250 Characters Or Fewer.";

        /// <summary>The map link is longer than StoreLimits.MapLinkMaxLength.</summary>
        public const string StoreMapLinkTooLong = "Map Link Must Be 250 Characters Or Fewer.";

        /// <summary>The map link is not an absolute https address.</summary>
        public const string StoreMapLinkInvalid = "Please Enter A Valid Web Address That Starts With Https.";

        /// <summary>The contact phone is longer than StoreLimits.ContactPhoneMaxLength.</summary>
        public const string StorePhoneTooLong = "Contact Phone Must Be 30 Characters Or Fewer.";

        /// <summary>The contact e-mail address is longer than StoreLimits.ContactEmailMaxLength.</summary>
        public const string StoreEmailTooLong = "Contact Email Must Be 150 Characters Or Fewer.";

        /// <summary>The contact e-mail address is not an e-mail address.</summary>
        public const string StoreEmailInvalid = "Please Enter A Valid Email Address.";

        /// <summary>The note under the hours is longer than StoreLimits.HoursNoteMaxLength.</summary>
        public const string StoreHoursNoteTooLong = "Hours Note Must Be 250 Characters Or Fewer.";

        /// <summary>The temporary notice is longer than StoreLimits.NoticeTextMaxLength.</summary>
        public const string StoreNoticeTooLong = "Temporary Notice Must Be 250 Characters Or Fewer.";

        /// <summary>The last day of the notice is before the first day.</summary>
        public const string StoreNoticeToBeforeFrom = "Notice To Must Be On Or After Notice From.";

        /// <summary>The currency is not a three-letter code.</summary>
        public const string StoreCurrencyInvalid = "Currency Must Be A 3-Letter Code.";

        /// <summary>Show Prices is set without a currency (-4).</summary>
        public const string StoreCurrencyRequired = "Currency Is Required To Show Prices.";

        /// <summary>Stale After Days is outside 1 to 365.</summary>
        public const string StoreStaleAfterDaysInvalid = "Stale After Days Must Be Between 1 And 365.";

        /// <summary>A weekday of the hours is outside 1 to 7 or sent twice.</summary>
        public const string StoreHoursDayInvalid = "Each Weekday Must Be A Number From 1 To 7, Once.";

        /// <summary>An open day has no opening or no closing time.</summary>
        public const string StoreHoursTimeRequired = "Opening And Closing Times Are Required For An Open Day.";

        /// <summary>The closing time of a day is not after the opening time.</summary>
        public const string StoreHoursTimeOrder = "Closing Time Must Be After Opening Time.";

        /// <summary>The ministry kind of a Community Directory list is not 1, 2 or 4.</summary>
        public const string CommunityDirectoryKindInvalid = "The Selected Ministry Type Is Not Valid.";

        /// <summary>The letter filter of the Community Directory families list is not one letter A to Z.</summary>
        public const string CommunityDirectoryLetterInvalid = "The Selected Letter Is Not Valid.";

        /// <summary>The signed-in user belongs to no family of the parish, so there is no household listing to change (script 866).</summary>
        public const string CommunityDirectoryListingNoFamily = "Only A Member Of A Family Of This Parish Can Change Its Directory Listing.";

        /// <summary>The key of a "Who to contact for..." topic is not a positive id (script 868).</summary>
        public const string DirectoryContactInvalid = "The Selected Topic Is Not Valid.";

        /// <summary>The topic of a "Who to contact for..." row is empty.</summary>
        public const string DirectoryContactTopicRequired = "Topic Is Required.";

        /// <summary>The topic is longer than CommunityDirectoryLimits.ContactTopicMaxLength.</summary>
        public const string DirectoryContactTopicTooLong = "Topic Must Be At Most 100 Characters.";

        /// <summary>The contact name of a "Who to contact for..." row is empty.</summary>
        public const string DirectoryContactNameRequired = "Contact Name Is Required.";

        /// <summary>The contact name is longer than CommunityDirectoryLimits.ContactNameMaxLength.</summary>
        public const string DirectoryContactNameTooLong = "Contact Name Must Be At Most 150 Characters.";

        /// <summary>The phone is longer than CommunityDirectoryLimits.ContactPhoneMaxLength.</summary>
        public const string DirectoryContactPhoneTooLong = "Phone Must Be At Most 50 Characters.";

        /// <summary>The e-mail is longer than CommunityDirectoryLimits.ContactEmailMaxLength.</summary>
        public const string DirectoryContactEmailTooLong = "Email Must Be At Most 255 Characters.";

        /// <summary>The display order is outside 0 to CommunityDirectoryLimits.ContactSortOrderMax.</summary>
        public const string DirectoryContactSortOrderInvalid = "Display Order Must Be Between 0 And 999.";

        /// <summary>The message person is not a priest or staff member of the parish with an active sign-in (procedure Result -3, or a non-positive id).</summary>
        public const string DirectoryContactMessageUserInvalid = "Choose A Priest Or Staff Member Of This Parish Who Can Sign In.";

        /// <summary>The topic is already in the parish's list (procedure Result -1).</summary>
        public const string DirectoryContactTopicExists = "This Topic Is Already In The List.";

        /// <summary>The parish's list already has 50 topics (procedure Result -2).</summary>
        public const string DirectoryContactLimitReached = "The List Already Has 50 Topics.";

        /// <summary>The date of a readings request is not a valid yyyy-MM-dd date.</summary>
        public const string ReadingDateInvalid = "Enter A Valid Date As Year-Month-Day.";

        /// <summary>Only the parish Admin and the Pastor may change the Document Library (decision D1).</summary>
        public const string DocumentLibraryRoleForbidden = "Only The Parish Admin Or The Pastor Can Change The Document Library.";

        /// <summary>The category name is empty.</summary>
        public const string DocumentCategoryNameRequired = "Category Name Is Required.";

        /// <summary>The category name is longer than DocumentLimits.CategoryNameMaxLength.</summary>
        public const string DocumentCategoryNameTooLong = "Category Name Must Be 100 Characters Or Fewer.";

        /// <summary>The category description is longer than DocumentLimits.CategoryDescriptionMaxLength.</summary>
        public const string DocumentCategoryDescriptionTooLong = "Description Must Be 250 Characters Or Fewer.";

        /// <summary>The display order is outside 0 to DocumentLimits.CategorySortOrderMax.</summary>
        public const string DocumentCategorySortOrderInvalid = "Display Order Must Be Between 0 And 999.";

        /// <summary>The category is not a live, active category of the parish (procedure Result -2, or a non-positive id).</summary>
        public const string DocumentCategoryInvalid = "The Selected Category Is Not Valid.";

        /// <summary>The parish has a live category with the name (procedure Result -99).</summary>
        public const string DocumentCategoryNameExists = "Category Name Already Exists.";

        /// <summary>The category still holds documents (procedure Result -4).</summary>
        public const string DocumentCategoryInUse = "This Category Has Documents. Deactivate It Instead Of Deleting It.";

        /// <summary>The document title is empty.</summary>
        public const string DocumentTitleRequired = "Title Is Required.";

        /// <summary>The document title is longer than DocumentLimits.TitleMaxLength.</summary>
        public const string DocumentTitleTooLong = "Title Must Be 150 Characters Or Fewer.";

        /// <summary>The document description is longer than DocumentLimits.DescriptionMaxLength.</summary>
        public const string DocumentDescriptionTooLong = "Description Must Be 500 Characters Or Fewer.";

        /// <summary>The access mode is not 1 View Only, 2 View And Download or 3 Link.</summary>
        public const string DocumentAccessModeInvalid = "Choose An Access Mode.";

        /// <summary>A Link document has no link.</summary>
        public const string DocumentLinkRequired = "Link Is Required.";

        /// <summary>The link is longer than DocumentLimits.LinkUrlMaxLength.</summary>
        public const string DocumentLinkTooLong = "Link Must Be 500 Characters Or Fewer.";

        /// <summary>The link starts neither with / (a portal page) nor with https://.</summary>
        public const string DocumentLinkInvalid = "The Link Must Start With / For A Portal Page Or With https:// For Another Site.";

        /// <summary>A document that is not a Link document has a link.</summary>
        public const string DocumentLinkNotAllowed = "A Link Is Only Allowed For A Link Document.";

        /// <summary>The keywords are longer than DocumentLimits.KeywordsMaxLength.</summary>
        public const string DocumentKeywordsTooLong = "Keywords Must Be 300 Characters Or Fewer.";

        /// <summary>The tag is longer than DocumentLimits.TagTextMaxLength.</summary>
        public const string DocumentTagTooLong = "Tag Must Be 50 Characters Or Fewer.";

        /// <summary>A tag date was given without a tag.</summary>
        public const string DocumentTagDateWithoutTag = "Enter A Tag Before Its Show Until Date.";

        /// <summary>The expiry day is before the publish day.</summary>
        public const string DocumentExpireBeforePublish = "Expire On Must Be On Or After Publish From.";

        /// <summary>The status is not 1 Draft or 2 Published.</summary>
        public const string DocumentStatusInvalid = "Choose A Valid Status.";

        /// <summary>The document identifier is not positive.</summary>
        public const string DocumentInvalid = "The Selected Document Is Not Valid.";

        /// <summary>A View Only or View And Download document is added without a file.</summary>
        public const string DocumentFileRequired = "File Is Required.";

        /// <summary>A Link document is sent with a file.</summary>
        public const string DocumentFileNotAllowedForLink = "A Link Document Cannot Have A File.";

        /// <summary>The file is larger than DocumentLimits.MaxFileBytes.</summary>
        public const string DocumentFileTooLarge = "The File Must Be 10 MB Or Smaller.";

        /// <summary>The file name is longer than DocumentLimits.OriginalFileNameMaxLength.</summary>
        public const string DocumentFileNameTooLong = "The File Name Must Be 260 Characters Or Fewer.";

        /// <summary>The extension is not one a View And Download document accepts.</summary>
        public const string DocumentFileTypeNotAllowed = "Choose A PDF, DOCX, XLSX, DOC, XLS, JPG Or PNG File.";

        /// <summary>A View Only document is sent a file that is not a PDF, JPG or PNG file.</summary>
        public const string DocumentViewOnlyFileTypeNotAllowed = "A View Only Document Accepts Only PDF, JPG Or PNG Files.";

        /// <summary>The first bytes of the file are not those of a PDF, Word, Excel, JPEG or PNG file.</summary>
        public const string DocumentFileInvalid = "The File Is Not A Valid PDF, Word, Excel, JPG Or PNG File.";

        /// <summary>The content of the file does not agree with its extension.</summary>
        public const string DocumentFileTypeMismatch = "The File Content Does Not Match Its Extension.";

        /// <summary>A file is sent without its language.</summary>
        public const string DocumentLanguageRequired = "Language Is Required.";

        /// <summary>The language is not an active language (procedure Result -3, or a non-positive id).</summary>
        public const string DocumentLanguageInvalid = "The Selected Language Is Not Valid.";

        /// <summary>The parish has a live document with the title (procedure Result -99).</summary>
        public const string DocumentTitleExists = "A Document With This Title Already Exists.";

        /// <summary>The parish already has DocumentLimits.MaxFeatured featured published documents (procedure Result -5).</summary>
        public const string DocumentFeaturedLimit = "At Most 4 Published Documents Can Be Featured.";

        /// <summary>The files do not fit the access mode: a file sent with a Link document, no file left for a file document, or a file a View Only document does not accept (procedure Result -6).</summary>
        public const string DocumentFilesDoNotFitMode = "The Files Do Not Fit The Access Mode Of The Document.";

        /// <summary>The only current file of a View Only or View And Download document cannot be removed (procedure Result -7).</summary>
        public const string DocumentLastFile = "A Document Must Keep At Least One File.";

        /// <summary>The file type filter of the Documents Center is not pdf, word, excel or image.</summary>
        public const string DocumentFileTypeFilterInvalid = "Choose A Valid File Type.";

        /// <summary>A View Only document is asked for as a download (procedure Result -7 of the file lookup).</summary>
        public const string DocumentDownloadNotAllowed = "This Document Can Only Be Viewed.";

        /// <summary>A Link document is asked for as a preview or a download (procedure Result -6 of the file lookup).</summary>
        public const string DocumentLinkHasNoFile = "A Link Document Has No File To Open.";

        /// <summary>A link that starts with / is not one of the portal pages every parishioner can open (procedure Result -8).</summary>
        public const string DocumentLinkPageInvalid = "Choose A Portal Page From The List Or Enter An https:// Address.";

        /// <summary>The due-date reminder is asked for without a tag and its date (the due date).</summary>
        public const string DocumentRemindDueNeedsTagDate = "Enter A Tag And Its Show Until Date Before Turning On The Due Date Reminder.";

        /// <summary>A document was added published and the parishioners were notified: {0} the number of parishioners notified. Extends the shared "Saved successfully.".</summary>
        public static readonly System.Text.CompositeFormat DocumentSavedNotified = System.Text.CompositeFormat.Parse("Saved successfully. Parishioners notified: {0}.");

        /// <summary>A document was published and the parishioners were notified: {0} the number of parishioners notified. Extends the shared "Updated successfully.".</summary>
        public static readonly System.Text.CompositeFormat DocumentPublishedNotified = System.Text.CompositeFormat.Parse("Updated successfully. Parishioners notified: {0}.");

        /// <summary>The activity type filter of the who-viewed list is not 1 (Preview) or 2 (Download).</summary>
        public const string DocumentActivityTypeInvalid = "Choose A Valid Activity Type.";

        /// <summary>The start date of the activity report is missing.</summary>
        public const string DocumentReportStartRequired = "Start Date Is Required.";

        /// <summary>The end date of the activity report is missing.</summary>
        public const string DocumentReportEndRequired = "End Date Is Required.";

        /// <summary>The end date of the activity report is before its start date.</summary>
        public const string DocumentReportEndBeforeStart = "End Date Must Be On Or After Start Date.";

        /// <summary>The period of the activity report is longer than DocumentLimits.ReportMaxDays.</summary>
        public const string DocumentReportRangeTooLong = "The Period Must Be 366 Days Or Shorter.";

        /// <summary>A document was added to the user's saved list (the star).</summary>
        public const string DocumentSavedToList = "Document Added To Saved.";

        /// <summary>A document was removed from the user's saved list.</summary>
        public const string DocumentRemovedFromSaved = "Document Removed From Saved.";

        /// <summary>The Documents Center list is empty and the parish has no office phone.</summary>
        public const string DocumentCenterNoMatch = "No Documents Match Your Search. Try Another Word Or Contact The Parish Office.";

        /// <summary>The Documents Center list is empty: {0} the office phone of the parish.</summary>
        public static readonly System.Text.CompositeFormat DocumentCenterNoMatchWithPhone = System.Text.CompositeFormat.Parse("No Documents Match Your Search. Try Another Word Or Contact The Parish Office At {0}.");

        /// <summary>The Saved filter of the Documents Center is on and the user has saved no live document.</summary>
        public const string DocumentCenterNoSaved = "You Have No Saved Documents.";

        /// <summary>My Downloads of the Documents Center is empty: the user downloaded no document in the last 90 days.</summary>
        public const string DocumentCenterNoDownloads = "You Have No Downloads In The Last 90 Days.";

        /// <summary>The audience is not 1 All Parishioners or 2 Selected Families (phase DC3).</summary>
        public const string DocumentAudienceInvalid = "Choose Who Can See The Document.";

        /// <summary>A Selected Families document names no family.</summary>
        public const string DocumentAudienceFamiliesRequired = "Choose At Least One Family.";

        /// <summary>A Selected Families document names more than DocumentLimits.MaxAudienceFamilies families.</summary>
        public const string DocumentAudienceFamiliesTooMany = "Choose At Most 500 Families.";

        /// <summary>A family of the audience is not a live family of the parish (procedure Result -9).</summary>
        public const string DocumentAudienceFamilyInvalid = "The Selected Families Are Not Valid.";

        /// <summary>Only a View Only or View And Download document can be personalised.</summary>
        public const string DocumentPersonalisedModeInvalid = "Only A View Only Or View And Download Document Can Be Personalized.";

        /// <summary>A personalised document has a file that is not a PDF, or the field map names a document that is not personalised (procedure Result -10).</summary>
        public const string DocumentPersonalisedNeedsPdf = "A Personalized Document Accepts Only PDF Files.";

        /// <summary>The PDF of a personalised document has no form field to fill.</summary>
        public const string DocumentPersonalisedNoFields = "The PDF Has No Form Fields To Fill.";

        /// <summary>The PDF file could not be read.</summary>
        public const string DocumentPdfUnreadable = "The PDF File Could Not Be Read.";

        /// <summary>The watermark of a View Only preview (phase DC4): {0} the viewer's name, {1} the date and time of the view (server UTC, ConversionHelper.FormatDateTime).</summary>
        public static readonly System.Text.CompositeFormat DocumentWatermarkText = System.Text.CompositeFormat.Parse("Viewed by {0} \u00B7 {1} UTC");

        /// <summary>The file asked for the form fields is not a PDF.</summary>
        public const string DocumentFileNotPdf = "This File Is Not A PDF.";

        /// <summary>An Online Form document was sent a file.</summary>
        public const string DocumentFileNotAllowedForOnlineForm = "An Online Form Cannot Have A File.";

        /// <summary>An online form is published, or stays published, without an active field (procedure Result -11).</summary>
        public const string DocumentOnlineFormNoField = "Add At Least One Active Field Before Publishing The Online Form.";

        /// <summary>A file of an Online Form document was asked for in the Documents Center (procedure Result -8).</summary>
        public const string DocumentOnlineFormHasNoFile = "An Online Form Has No File. Open It To Fill It In.";

        /// <summary>A field map row has no field name.</summary>
        public const string DocumentFieldNameRequired = "Field Name Is Required.";

        /// <summary>A field name is longer than DocumentLimits.FieldNameMaxLength.</summary>
        public const string DocumentFieldNameTooLong = "Field Name Must Be 200 Characters Or Fewer.";

        /// <summary>A data key is not one of DocumentPersonalisationKeys.</summary>
        public const string DocumentDataKeyInvalid = "Choose A Valid Data Key.";

        /// <summary>A field map has more than DocumentLimits.MaxMappedFields rows.</summary>
        public const string DocumentFieldMapTooMany = "A Field Map Can Fill At Most 200 Fields.";

        /// <summary>A field name appears twice in a field map.</summary>
        public const string DocumentFieldMapDuplicate = "Each Field Can Be Mapped Only Once.";

        /// <summary>A form sends more than DocumentFormLimits.MaxFieldRows fields.</summary>
        public const string DocumentFormFieldRowsTooMany = "A Form Can Send At Most 80 Fields.";

        /// <summary>A form has more than DocumentFormLimits.MaxFields active fields (also procedure Result -4).</summary>
        public const string DocumentFormFieldsTooMany = "A Form Can Have At Most 40 Active Fields.";

        /// <summary>A form field has no label.</summary>
        public const string DocumentFormLabelRequired = "Field Label Is Required.";

        /// <summary>A form field label is longer than DocumentFormLimits.LabelMaxLength.</summary>
        public const string DocumentFormLabelTooLong = "Field Label Must Be 150 Characters Or Fewer.";

        /// <summary>A form field type is not 1 to 9.</summary>
        public const string DocumentFormFieldTypeInvalid = "Choose A Valid Field Type.";

        /// <summary>A choice field has fewer than DocumentFormLimits.MinOptions or more than DocumentFormLimits.MaxOptions options.</summary>
        public const string DocumentFormOptionsRequired = "A Choice Field Needs 2 To 20 Options.";

        /// <summary>An option is empty or longer than DocumentFormLimits.OptionMaxLength.</summary>
        public const string DocumentFormOptionInvalid = "Each Option Must Be 1 To 100 Characters.";

        /// <summary>Two options of a choice field are the same.</summary>
        public const string DocumentFormOptionsDuplicate = "The Options Of A Field Must Be Different.";

        /// <summary>A field that is not a choice field has options.</summary>
        public const string DocumentFormOptionsNotAllowed = "Only A Choice Field Can Have Options.";

        /// <summary>A help text is longer than DocumentFormLimits.HelpTextMaxLength.</summary>
        public const string DocumentFormHelpTextTooLong = "Help Text Must Be 300 Characters Or Fewer.";

        /// <summary>A field display order is outside 0 to DocumentFormLimits.SortOrderMax.</summary>
        public const string DocumentFormSortOrderInvalid = "Display Order Must Be Between 0 And 999.";

        /// <summary>A field identifier is sent twice, or is not positive.</summary>
        public const string DocumentFormFieldDuplicate = "Each Field Can Be Sent Only Once.";

        /// <summary>A field of the save is not a field of this form (procedure Result -2).</summary>
        public const string DocumentFormFieldInvalid = "A Field Is Not A Field Of This Form. Reload The Form And Try Again.";

        /// <summary>The type of a field with answers was changed (procedure Result -3).</summary>
        public const string DocumentFormTypeLocked = "The Type Of A Field That Has Answers Cannot Change.";

        /// <summary>A submission sends more than DocumentFormLimits.MaxAnswers answers.</summary>
        public const string DocumentFormAnswersTooMany = "A Submission Can Have At Most 80 Answers.";

        /// <summary>A submission answers the same field twice.</summary>
        public const string DocumentFormAnswerDuplicate = "Each Field Can Be Answered Only Once.";

        /// <summary>An answer names no valid field.</summary>
        public const string DocumentFormAnswerFieldRequired = "Choose A Valid Field.";

        /// <summary>An answer names a field that is not an active field of the form, or a required field lost its answer (procedure Result -2 or -5).</summary>
        public const string DocumentFormChanged = "The Form Has Changed. Reload It And Try Again.";

        /// <summary>An online form was submitted.</summary>
        public const string DocumentFormSubmitted = "Form Submitted Successfully.";

        /// <summary>A submission was marked reviewed.</summary>
        public const string DocumentFormReviewed = "Submission Marked As Reviewed.";

        /// <summary>My Form Submissions is empty.</summary>
        public const string DocumentCenterNoFormSubmissions = "You Have Not Submitted Any Forms.";

        /// <summary>Only the parish Admin and the Pastor may see the online forms and their submissions, the audience families and the PDF fields (decision D1, phase DC3).</summary>
        public const string DocumentFormRoleForbidden = "Only The Parish Admin Or The Pastor Can Manage Online Forms And Their Submissions.";

        /// <summary>A file identifier that is not positive (phase DC3).</summary>
        public const string DocumentFileChoiceInvalid = "The Selected File Is Not Valid.";

        /// <summary>A submission identifier that is not positive (phase DC3).</summary>
        public const string DocumentFormSubmissionInvalid = "The Selected Submission Is Not Valid.";

        /// <summary>A submission status filter other than 1 New or 2 Reviewed (phase DC3).</summary>
        public const string DocumentFormStatusInvalid = "Choose A Valid Submission Status.";

        /// <summary>The PDF has no text field of the field map: {0} the field name.</summary>
        public static readonly System.Text.CompositeFormat DocumentFieldMapFieldUnknown = System.Text.CompositeFormat.Parse("The PDF Has No Text Field Named {0}.");

        /// <summary>A required field has no answer: {0} the field label.</summary>
        public static readonly System.Text.CompositeFormat DocumentFormAnswerRequired = System.Text.CompositeFormat.Parse("{0} Is Required.");

        /// <summary>An answer is too long: {0} the field label, {1} the most characters.</summary>
        public static readonly System.Text.CompositeFormat DocumentFormAnswerTooLong = System.Text.CompositeFormat.Parse("{0} Must Be {1} Characters Or Fewer.");

        /// <summary>A Number answer is not a number: {0} the field label.</summary>
        public static readonly System.Text.CompositeFormat DocumentFormAnswerNumber = System.Text.CompositeFormat.Parse("{0} Must Be A Number.");

        /// <summary>A Date answer is not a yyyy-MM-dd date: {0} the field label.</summary>
        public static readonly System.Text.CompositeFormat DocumentFormAnswerDate = System.Text.CompositeFormat.Parse("{0} Must Be A Valid Date.");

        /// <summary>An Email answer is not an e-mail address: {0} the field label.</summary>
        public static readonly System.Text.CompositeFormat DocumentFormAnswerEmail = System.Text.CompositeFormat.Parse("{0} Must Be A Valid Email Address.");

        /// <summary>A Phone answer is not a phone number: {0} the field label.</summary>
        public static readonly System.Text.CompositeFormat DocumentFormAnswerPhone = System.Text.CompositeFormat.Parse("{0} Must Be A Valid Phone Number.");

        /// <summary>A choice answer is not one of the options: {0} the field label.</summary>
        public static readonly System.Text.CompositeFormat DocumentFormAnswerChoice = System.Text.CompositeFormat.Parse("{0} Must Be One Of The Listed Options.");

        /// <summary>A Yes/No answer is not Yes or No: {0} the field label.</summary>
        public static readonly System.Text.CompositeFormat DocumentFormAnswerYesNo = System.Text.CompositeFormat.Parse("{0} Must Be Yes Or No.");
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

        /// <summary>A parish switch failed with an exception.</summary>
        public const string SwitchParishFailed = "Error while switching user {UserId} to parish {ParishId}";

        /// <summary>A parish switch was refused (not a parish of the user's cluster, or no Read/Write on the Cluster Dashboard).</summary>
        public const string SwitchParishRefused = "Parish switch of user {UserId} to parish {ParishId} refused";

        /// <summary>Reading the cluster dashboard failed with an exception.</summary>
        public const string GetClusterDashboardFailed = "Error while reading the cluster dashboard of parish {ParishId}";

        /// <summary>Loading the session failed with an exception.</summary>
        public const string GetSessionFailed = "Error while loading the session of user {UserId}";

        /// <summary>A password change failed with an exception.</summary>
        public const string ChangePasswordFailed = "Error while changing the password of user {UserId}";

        /// <summary>Consuming a sign-in-as transfer failed with an exception.</summary>
        public const string ConsumeLoginTransferFailed = "Error while signing in with a sign-in transfer";

        /// <summary>A sign-in from a CFR launch failed with an exception.</summary>
        public const string LaunchSignInFailed = "Error while signing in from a CFR launch";

        /// <summary>A user signed in from a CFR launch (the audit line; no code or e-mail is logged).</summary>
        public const string LaunchSignedIn = "User {UserId} signed in from a CFR launch for parish {EntityId}";

        /// <summary>A CFR launch was refused (code refused, wrong kind of entity, no account, or the account cannot sign in); the reason is the status code.</summary>
        public const string LaunchRefused = "A CFR launch was refused with status {StatusCode}";

        /// <summary>A sign-in-as transfer was refused (unknown, used, expired, for another portal, or its account cannot sign in); neither the transfer id nor the reason is logged.</summary>
        public const string LoginTransferRefused = "A sign-in transfer was refused";

        /// <summary>A user signed in through a sign-in-as transfer (the audit line; the creator is in dbo.LoginTransfer).</summary>
        public const string LoginTransferSignedIn = "User {UserId} signed in through a sign-in transfer";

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

        /// <summary>Reading the certificate templates of Report Settings failed with an exception.</summary>
        public const string GetCertificateTemplatesFailed = "Error while reading the certificate templates of parish {ParishId}";

        /// <summary>Reading the certificate template choices of the certificate pages failed with an exception.</summary>
        public const string GetCertificateTemplateOptionsFailed = "Error while reading the certificate template options of parish {ParishId}";

        /// <summary>Saving a certificate template of Report Settings failed with an exception.</summary>
        public const string SaveCertificateTemplateFailed = "Error while saving the certificate template of sacrament {SacramentType} of parish {ParishId} by user {UserId}";

        /// <summary>Creating a parish certificate template failed with an exception.</summary>
        public const string CreateCertificateTemplateFailed = "Error while creating a certificate template of sacrament {SacramentType} of parish {ParishId} by user {UserId}";

        /// <summary>Renaming a parish certificate template failed with an exception.</summary>
        public const string UpdateCertificateTemplateFailed = "Error while updating certificate template {TemplateId} of parish {ParishId} by user {UserId}";

        /// <summary>Deleting a parish certificate template failed with an exception.</summary>
        public const string DeleteCertificateTemplateFailed = "Error while deleting certificate template {TemplateId} of parish {ParishId} by user {UserId}";

        /// <summary>Reading the banner of a certificate template failed.</summary>
        public const string GetCertificateBannerFailed = "Error while reading the banner of certificate template {TemplateId} of parish {ParishId}";

        /// <summary>Uploading the banner of a certificate template failed.</summary>
        public const string UploadCertificateBannerFailed = "Error while uploading the banner of certificate template {TemplateId} of parish {ParishId} by user {UserId}";

        /// <summary>Removing the banner of a certificate template failed.</summary>
        public const string RemoveCertificateBannerFailed = "Error while removing the banner of certificate template {TemplateId} of parish {ParishId} by user {UserId}";

        /// <summary>A certificate template names a banner file that is not in the file folder.</summary>
        public const string CertificateBannerFileMissing = "The banner file of certificate template {TemplateId} is missing from the file folder";

        /// <summary>An old or orphaned certificate template banner file could not be removed (the change itself was already answered).</summary>
        public const string CertificateBannerCleanupFailed = "The certificate template banner file {FileName} could not be removed";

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

        /// <summary>Changing the sign-in e-mail failed with an exception.</summary>
        public const string ChangeEmailFailed = "Error while changing the sign-in email of user {UserId}";

        /// <summary>Saving the mobile number failed with an exception.</summary>
        public const string UpdateMobileFailed = "Error while saving the mobile number of user {UserId}";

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

        /// <summary>The stored signature file of the parish priest is missing from the file folder (the certificate is printed without it).</summary>
        public const string PastorSignatureFileMissing = "The signature file of the parish priest of parish {ParishId} is missing from the file folder";

        /// <summary>Reading the pastors failed with an exception.</summary>
        public const string GetPastorsFailed = "Error while reading the pastors of parish {ParishId}";

        /// <summary>Reading the cluster card of the parish failed with an exception.</summary>
        public const string GetParishClusterFailed = "Error while reading the cluster of parish {ParishId}";

        /// <summary>Reading the pastor history failed with an exception.</summary>
        public const string GetPastorHistoryFailed = "Error while reading the pastor history of parish {ParishId}";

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

        /// <summary>The household choices of the Add Family form could not be read.</summary>
        public const string GetFamilyHouseholdsFailed = "Error while reading the household choices of the family form of parish {ParishId}";

        /// <summary>A family could not be added.</summary>
        public const string SaveFamilyFailed = "Error while adding a family to parish {ParishId} by user {UserId}";

        /// <summary>A family could not be updated.</summary>
        public const string UpdateFamilyFailed = "Error while updating family {Id} by user {UserId}";

        /// <summary>A family could not be deleted.</summary>
        public const string DeleteFamilyFailed = "Error while deleting family {Id} by user {UserId}";

        /// <summary>A bulk update of families failed.</summary>
        public const string BulkUpdateFamiliesFailed = "Error while bulk updating families of parish {ParishId} by user {UserId}";

        /// <summary>The members who may become the head of a family could not be read.</summary>
        public const string GetFamilyHeadCandidatesFailed = "Error while reading the head candidates of family {FamilyId} of parish {ParishId}";

        /// <summary>The head history of a family could not be read.</summary>
        public const string GetFamilyHeadHistoryFailed = "Error while reading the head history of family {FamilyId} of parish {ParishId}";

        /// <summary>The Head Of Family Report could not be read.</summary>
        public const string GetFamilyHeadIssuesFailed = "Error while reading the head of family report of parish {ParishId}";

        /// <summary>The head of a family could not be changed.</summary>
        public const string ChangeFamilyHeadFailed = "Error while changing the head of family {FamilyId} by user {UserId}";

        /// <summary>The household list could not be read.</summary>
        public const string GetHouseholdsFailed = "Error while reading the households of parish {ParishId}";

        /// <summary>A household could not be read.</summary>
        public const string GetHouseholdFailed = "Error while reading household {HouseholdId} of parish {ParishId}";

        /// <summary>The lists of the household form could not be read.</summary>
        public const string GetHouseholdOptionsFailed = "Error while reading the household options of parish {ParishId}";

        /// <summary>The families that may join a household could not be read.</summary>
        public const string GetHouseholdFamilyChoicesFailed = "Error while reading the household family choices of parish {ParishId}";

        /// <summary>The Head of Household choices could not be read.</summary>
        public const string GetHouseholdHeadCandidatesFailed = "Error while reading the head of household candidates of parish {ParishId}";

        /// <summary>A household could not be added.</summary>
        public const string SaveHouseholdFailed = "Error while adding a household to parish {ParishId} by user {UserId}";

        /// <summary>A household could not be updated.</summary>
        public const string UpdateHouseholdFailed = "Error while updating household {HouseholdId} by user {UserId}";

        /// <summary>A household could not be deleted.</summary>
        public const string DeleteHouseholdFailed = "Error while deleting household {HouseholdId} by user {UserId}";

        /// <summary>A family could not be added to a household.</summary>
        public const string AssociateHouseholdFamilyFailed = "Error while adding family {FamilyId} to household {HouseholdId} by user {UserId}";

        /// <summary>A family could not be removed from a household.</summary>
        public const string RemoveHouseholdFamilyFailed = "Error while removing family {FamilyId} from household {HouseholdId} by user {UserId}";

        /// <summary>The Head of Household could not be changed.</summary>
        public const string ChangeHouseholdHeadFailed = "Error while changing the head of household {HouseholdId} by user {UserId}";

        /// <summary>The status of a household could not be changed.</summary>
        public const string SetHouseholdStatusFailed = "Error while changing the status of household {HouseholdId} by user {UserId}";

        /// <summary>The eligible certificate entries of a member could not be read.</summary>
        public const string GetCertificateEntriesFailed = "Error while reading the certificate entries of user {UserId} in parish {ParishId}";

        /// <summary>The certificate requests of a member could not be read.</summary>
        public const string GetMyCertificateRequestsFailed = "Error while reading the certificate requests of user {UserId}";

        /// <summary>The certificate approvals of a parish could not be read.</summary>
        public const string GetCertificateApprovalsFailed = "Error while reading the certificate approvals of parish {ParishId}";

        /// <summary>The history of a certificate could not be read.</summary>
        public const string GetCertificateHistoryFailed = "Error while reading the history of certificate {ItemId} for user {UserId}";

        /// <summary>A certificate request could not be saved.</summary>
        public const string SaveCertificateRequestFailed = "Error while adding a certificate request of user {UserId} in parish {ParishId}";

        /// <summary>A view ticket could not be issued.</summary>
        public const string IssueCertificateTicketFailed = "Error while issuing a view ticket for certificate {ItemId} to user {UserId}";

        /// <summary>A certificate could not be cancelled.</summary>
        public const string CancelCertificateRequestFailed = "Error while cancelling certificate {ItemId} by user {UserId}";

        /// <summary>A certificate could not be approved, rejected or reissued.</summary>
        public const string DecideCertificateRequestFailed = "Error while deciding certificate {ItemId} by user {UserId}";

        /// <summary>A certificate returned for correction could not be resubmitted.</summary>
        public const string ResubmitCertificateRequestFailed = "Error while resubmitting certificate {ItemId} by user {UserId}";

        /// <summary>The transfer requests of a parish could not be read.</summary>
        public const string GetFamilyTransfersFailed = "Error while reading the family transfer requests of parish {ParishId}";

        /// <summary>A transfer request could not be read.</summary>
        public const string GetFamilyTransferFailed = "Error while reading family transfer request {RequestId} for user {UserId}";

        /// <summary>The transfer requests of a member's family could not be read.</summary>
        public const string GetMyFamilyTransfersFailed = "Error while reading the family transfer requests of user {UserId}";

        /// <summary>The destination parishes could not be read.</summary>
        public const string GetFamilyTransferDestinationsFailed = "Error while reading the transfer destinations of parish {ParishId}";

        /// <summary>The Transfer History of a family could not be read.</summary>
        public const string GetFamilyTransferHistoryFailed = "Error while reading the transfer history of family {FamilyId} in parish {ParishId}";

        /// <summary>A transfer request could not be saved.</summary>
        public const string SaveFamilyTransferFailed = "Error while adding a family transfer request of user {UserId} in parish {ParishId}";

        /// <summary>A transfer request could not be corrected.</summary>
        public const string UpdateFamilyTransferFailed = "Error while correcting family transfer request {RequestId} by user {UserId}";

        /// <summary>A transfer request could not be canceled.</summary>
        public const string CancelFamilyTransferFailed = "Error while canceling family transfer request {RequestId} by user {UserId}";

        /// <summary>A transfer request could not be approved, returned, rejected or accepted.</summary>
        public const string DecideFamilyTransferFailed = "Error while deciding family transfer request {RequestId} by user {UserId}";
        /// <summary>The Family Formations grid could not be read.</summary>
        public const string GetFamilyFormationsFailed = "Error while reading the family formation requests of parish {ParishId}";

        /// <summary>A family formation request could not be read.</summary>
        public const string GetFamilyFormationFailed = "Error while reading family formation request {RequestId} for user {UserId}";

        /// <summary>The members who may form a family could not be read.</summary>
        public const string GetFamilyFormationCandidatesFailed = "Error while reading the family formation candidates of parish {ParishId}";

        /// <summary>The members of the partner parish who may form a family could not be read.</summary>
        public const string GetFamilyFormationPartnerCandidatesFailed = "Error while reading the family formation candidates of partner parish {PartnerParishId} for user {UserId}";

        /// <summary>The parishes of the partner picker could not be read.</summary>
        public const string GetFamilyFormationParishesFailed = "Error while reading the family formation parishes for parish {ParishId}";

        /// <summary>The households of the approval dialog could not be read.</summary>
        public const string GetFamilyFormationHouseholdsFailed = "Error while reading the family formation households of parish {ParishId}";

        /// <summary>The lists of the family formation request form could not be read.</summary>
        public const string GetFamilyFormationOptionsFailed = "Error while reading the family formation options of parish {ParishId}";

        /// <summary>The formations of a family could not be read.</summary>
        public const string GetFamilyFormationHistoryFailed = "Error while reading the family formations of family {FamilyId} in parish {ParishId}";

        /// <summary>A family formation request could not be added.</summary>
        public const string SaveFamilyFormationFailed = "Error while adding a family formation request of user {UserId} in parish {ParishId}";

        /// <summary>A family formation request could not be canceled.</summary>
        public const string CancelFamilyFormationFailed = "Error while canceling family formation request {RequestId} by user {UserId}";

        /// <summary>A family formation request could not be approved or rejected.</summary>
        public const string DecideFamilyFormationFailed = "Error while deciding family formation request {RequestId} by user {UserId}";

        /// <summary>The Family Profile of the Member Portal could not be read.</summary>
        public const string GetFamilyProfileFailed = "Error while reading the family profile of user {UserId} in parish {ParishId}";

        /// <summary>The members of the Sacramental Records filter could not be read.</summary>
        public const string GetSacramentalRecordMembersFailed = "Error while reading the sacramental record members of user {UserId} in parish {ParishId}";

        /// <summary>The Sacramental Records of the Member Portal could not be read.</summary>
        public const string GetSacramentalRecordsFailed = "Error while reading the sacramental records of user {UserId} in parish {ParishId}";

        /// <summary>The sacrament status of the Member Portal could not be read.</summary>
        public const string GetSacramentStatusFailed = "Error while reading the sacrament status of user {UserId} in parish {ParishId}";

        /// <summary>The Head of Family's update from the Family Profile could not be saved.</summary>
        public const string UpdateFamilyProfileFailed = "Error while updating the family profile of user {UserId} in parish {ParishId}";

        /// <summary>My Profile of a member could not be read.</summary>
        public const string GetMemberProfileFailed = "Error while reading the member profile of user {UserId} in parish {ParishId}";

        /// <summary>A member's own contact could not be saved.</summary>
        public const string UpdateMemberContactFailed = "Error while updating the member contact of user {UserId} in parish {ParishId}";

        /// <summary>A photo of the Member Portal could not be read.</summary>
        public const string GetMemberProfilePhotoFailed = "Error while reading the photo of member {MemberId} for user {UserId}";

        /// <summary>The stored photo file of a member of the Member Portal is missing.</summary>
        public const string MemberProfilePhotoMissing = "The photo file {FileName} of a member of the family of user {UserId} is missing from the file folder";

        /// <summary>A member's own photo could not be uploaded.</summary>
        public const string UploadMemberProfilePhotoFailed = "Error while uploading the member photo of user {UserId}";

        /// <summary>A member's own photo could not be removed.</summary>
        public const string RemoveMemberProfilePhotoFailed = "Error while removing the member photo of user {UserId}";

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

        /// <summary>Log text: the person picker could not be read.</summary>
        public const string SearchPeopleFailed = "Error while searching people of type {PersonType} of parish {ParishId}";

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

        /// <summary>Log text: a part of the Communication Center could not be read. {Part} names it (preferences, prayer requests, conversations, newsletters).</summary>
        public const string GetCommunicationCenterFailed = "Error while reading the communication center {Part} of user {UserId} of parish {ParishId}";

        /// <summary>Log text: a change of the Communication Center could not be saved. {Part} names it.</summary>
        public const string SaveCommunicationCenterFailed = "Error while saving the communication center {Part} of user {UserId} of parish {ParishId}";

        /// <summary>Log text: the file of a message attachment is in the database but not in the file folder.</summary>
        public const string ConversationAttachmentMissing = "The file of conversation attachment {AttachmentId} of parish {ParishId} is missing from the file folder";

        /// <summary>Log text: a stored attachment file could not be removed after its row was refused.</summary>
        public const string ConversationAttachmentCleanupFailed = "Could not remove the conversation attachment file {StoredFileName}";

        /// <summary>Log text: CFR could not be asked whether the parish holds Arc Alerts, or could not pass the SMS and Email choices on (the local save is kept).</summary>
        public const string ArcAlertsSyncFailed = "Arc Alerts {Part} through CFR failed for user {UserId} of parish {ParishId}";

        /// <summary>Log text: CFR refused to pass the SMS and Email choices on to Arc Alerts. {Reason} is CFR's message.</summary>
        public const string ArcAlertsSyncRefused = "Arc Alerts refused the SMS and Email choices of user {UserId} of parish {ParishId}: {Reason}";

        /// <summary>Log text: the register requests could not be read.</summary>
        public const string GetSacramentRequestsFailed = "Error while reading the register requests of parish {ParishId}";

        /// <summary>Log text: the signed-in user's own register requests could not be read.</summary>
        public const string GetMySacramentRequestsFailed = "Error while reading the register requests of user {UserId}";

        /// <summary>Log text: a register request could not be saved.</summary>
        public const string SaveSacramentRequestFailed = "Error while saving a request about entry {EntryId} by user {UserId}";

        /// <summary>Log text: a register request could not be decided.</summary>
        public const string DecideSacramentRequestFailed = "Error while deciding request {Id} by user {UserId}";

        /// <summary>Log text: the sacrament applications of the parish could not be read.</summary>
        public const string GetSacramentApplicationsFailed = "Error while reading the sacrament applications of parish {ParishId}";

        /// <summary>Log text: the signed-in member's sacrament applications could not be read.</summary>
        public const string GetMySacramentApplicationsFailed = "Error while reading the sacrament applications of user {UserId}";

        /// <summary>Log text: the sacrament application form options could not be read.</summary>
        public const string GetSacramentApplicationOptionsFailed = "Error while reading the sacrament application options of user {UserId}";

        /// <summary>Log text: a sacrament application could not be saved.</summary>
        public const string SaveSacramentApplicationFailed = "Error while saving a sacrament application for member {MemberId} by user {UserId}";

        /// <summary>Log text: a sacrament application could not be decided.</summary>
        public const string DecideSacramentApplicationFailed = "Error while deciding sacrament application {Id} by user {UserId}";

        /// <summary>Log text: the household of the signed-in member's family could not be read.</summary>
        public const string GetMyHouseholdFailed = "Error while reading the household of user {UserId}";

        /// <summary>Log text: the families of the signed-in Head of Household's household could not be read.</summary>
        public const string GetMyHouseholdFamiliesFailed = "Error while reading the household families of user {UserId}";

        /// <summary>Log text: the family member requests of the signed-in Head of Family, or the lists of the request dialog, could not be read.</summary>
        public const string GetFamilyMemberRequestsFailed = "Error while reading the family member requests of user {UserId}";

        /// <summary>Log text: a Head of Family's request for a new family member could not be saved.</summary>
        public const string AddFamilyMemberRequestFailed = "Error while saving a family member request of user {UserId}";

        /// <summary>Log text: the public registration page could not be read.</summary>
        public const string GetRegistrationFormFailed = "Error while reading the public registration page of a key";

        /// <summary>Log text: a public registration could not be saved.</summary>
        public const string SubmitRegistrationFailed = "Error while saving a public registration of kind {Kind}";

        /// <summary>Log text: the registrations of a parish could not be read.</summary>
        public const string GetRegistrationsFailed = "Error while reading the registrations of parish {ParishId}";

        /// <summary>Log text: a registration could not be decided.</summary>
        public const string DecideRegistrationFailed = "Error while deciding registration {Id} by user {UserId}";

        /// <summary>Log text: the registration link switch of a parish could not be saved.</summary>
        public const string SetRegistrationLinkFailed = "Error while saving the registration link switch of parish {ParishId} by user {UserId}";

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

        /// <summary>Log text: the edit right of a ministry (or of the ministry of a member row) could not be read for a change made from Groups.</summary>
        public const string GetMyMinistryEditRightFailed = "Error while reading the edit right of ministry {MinistryId} or member row {MinistryMemberId} for user {UserId}";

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

        /// <summary>Log text: the churches, a schedule, the options or the places could not be read.</summary>
        public const string GetMassScheduleFailed = "Error while reading the mass schedule of parish {ParishId}";

        /// <summary>Log text: a mass schedule or a place could not be saved.</summary>
        public const string SaveMassScheduleFailed = "Error while saving the mass schedule of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a mass schedule or a place could not be deleted.</summary>
        public const string DeleteMassScheduleFailed = "Error while deleting mass schedule item {Id} by user {UserId}";

        /// <summary>Log text: the mass requests, one request, the options or the member lookup could not be read.</summary>
        public const string GetMassRequestsFailed = "Error while reading the mass requests of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a mass request could not be saved.</summary>
        public const string SaveMassRequestFailed = "Error while saving mass request {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a mass request could not be deleted.</summary>
        public const string DeleteMassRequestFailed = "Error while deleting mass request {Id} by user {UserId}";

        /// <summary>Log text: the prayer wall, its summary or the caller's own prayer requests could not be read.</summary>
        public const string GetPrayerWallFailed = "Error while reading the prayer wall of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a prayer request could not be saved, prayed for or closed by the member.</summary>
        public const string ChangePrayerWallFailed = "Error while changing prayer request {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the prayer requests or the prayer chain could not be read by staff.</summary>
        public const string GetPrayerRequestsFailed = "Error while reading the prayer requests of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a prayer request or the prayer chain could not be changed by staff.</summary>
        public const string ChangePrayerRequestFailed = "Error while changing prayer request or chain row {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the Rosary could not be read.</summary>
        public const string GetRosaryFailed = "Error while reading the Rosary for user {UserId}";

        /// <summary>Log text: the novenas could not be read.</summary>
        public const string GetNovenasFailed = "Error while reading the novenas of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the Today tab could not be read.</summary>
        public const string GetTodayFailed = "Error while reading the Today tab of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a candle could not be lit.</summary>
        public const string LightCandleFailed = "Error while lighting a candle of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the prayer journal could not be read.</summary>
        public const string GetJournalFailed = "Error while reading the prayer journal of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a prayer journal entry could not be saved or deleted.</summary>
        public const string ChangeJournalFailed = "Error while changing prayer journal entry {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the Catholic resources could not be read.</summary>
        public const string GetResourcesFailed = "Error while reading the Catholic resources of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the Livestream tab could not be read.</summary>
        public const string GetLivestreamFailed = "Error while reading the livestream of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the video progress could not be saved.</summary>
        public const string SaveVideoProgressFailed = "Error while saving the progress of video {Id} of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the adoration hours could not be read.</summary>
        public const string GetAdorationFailed = "Error while reading the adoration hours of parish {ParishId} for user {UserId}";

        /// <summary>Log text: an adoration sign-up could not be changed.</summary>
        public const string ChangeAdorationFailed = "Error while changing adoration hour {Id} of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the livestream events of the staff list could not be read.</summary>
        public const string GetLivestreamEventsFailed = "Error while reading the livestream events of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a livestream event could not be saved.</summary>
        public const string SaveLivestreamEventFailed = "Error while saving livestream event {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a livestream event could not be deleted.</summary>
        public const string DeleteLivestreamEventFailed = "Error while deleting livestream event {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the videos of the staff list could not be read.</summary>
        public const string GetParishVideosFailed = "Error while reading the videos of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a video could not be saved.</summary>
        public const string SaveParishVideoFailed = "Error while saving video {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a video could not be deleted.</summary>
        public const string DeleteParishVideoFailed = "Error while deleting video {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the adoration hours of the staff list could not be read.</summary>
        public const string GetAdorationHoursFailed = "Error while reading the adoration hours of parish {ParishId} for user {UserId}";

        /// <summary>Log text: an adoration hour could not be saved.</summary>
        public const string SaveAdorationHourFailed = "Error while saving adoration hour {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: an adoration hour could not be deleted.</summary>
        public const string DeleteAdorationHourFailed = "Error while deleting adoration hour {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the staff list of readings could not be read.</summary>
        public const string GetParishDailyReadingsFailed = "Error while reading the readings of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a reading could not be saved.</summary>
        public const string SaveParishDailyReadingFailed = "Error while saving reading {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a reading could not be deleted.</summary>
        public const string DeleteParishDailyReadingFailed = "Error while deleting reading {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the staff list of reading plans could not be read.</summary>
        public const string GetParishReadingPlansFailed = "Error while reading the reading plans of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a reading plan could not be saved.</summary>
        public const string SaveParishReadingPlanFailed = "Error while saving reading plan {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a reading plan could not be deleted.</summary>
        public const string DeleteParishReadingPlanFailed = "Error while deleting reading plan {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the staff list of novenas could not be read.</summary>
        public const string GetParishNovenasFailed = "Error while reading the novenas of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a novena could not be saved.</summary>
        public const string SaveParishNovenaFailed = "Error while saving novena {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a novena could not be deleted.</summary>
        public const string DeleteParishNovenaFailed = "Error while deleting novena {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the staff list of liturgical days could not be read.</summary>
        public const string GetLiturgicalDaysFailed = "Error while reading the liturgical days of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a liturgical day could not be saved.</summary>
        public const string SaveLiturgicalDayFailed = "Error while saving liturgical day {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a liturgical day could not be deleted.</summary>
        public const string DeleteLiturgicalDayFailed = "Error while deleting liturgical day {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the staff list of resources could not be read.</summary>
        public const string GetCatholicResourcesFailed = "Error while reading the resources of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a resource could not be saved.</summary>
        public const string SaveCatholicResourceFailed = "Error while saving resource {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a resource could not be deleted.</summary>
        public const string DeleteCatholicResourceFailed = "Error while deleting resource {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the file of a resource could not be stored or recorded.</summary>
        public const string UploadCatholicResourceFileFailed = "Error while uploading the file of resource {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the file of a resource could not be removed.</summary>
        public const string DeleteCatholicResourceFileFailed = "Error while removing the file of resource {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the file of a resource could not be read for a member.</summary>
        public const string GetResourceFileFailed = "Error while reading the file of resource {Id} of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the row of a resource names a file that is missing from the file folder.</summary>
        public const string ResourceFileMissing = "The file of resource {Id} of parish {ParishId} is missing from the file folder";

        /// <summary>Log text: a replaced, removed or unrecorded resource file could not be deleted from the file folder.</summary>
        public const string ResourceFileCleanupFailed = "The resource file {FileName} could not be removed";

        /// <summary>Log text: one reading plan with its passages could not be read.</summary>
        public const string GetParishReadingPlanFailed = "Error while reading reading plan {Id} of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the staff list of rosary gatherings could not be read.</summary>
        public const string GetParishRosaryGatheringsFailed = "Error while reading the rosary gatherings of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a rosary gathering could not be saved.</summary>
        public const string SaveParishRosaryGatheringFailed = "Error while saving rosary gathering {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a rosary gathering could not be deleted.</summary>
        public const string DeleteParishRosaryGatheringFailed = "Error while deleting rosary gathering {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the rosary gatherings for the member page could not be read.</summary>
        public const string GetRosaryGatheringsFailed = "Error while reading the rosary gatherings of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the going-live notice setting could not be read.</summary>
        public const string GetLivestreamReminderFailed = "Error while reading the going-live notice of user {UserId} in parish {ParishId}";

        /// <summary>Log text: the going-live notice setting could not be saved.</summary>
        public const string SaveLivestreamReminderFailed = "Error while saving the going-live notice of user {UserId} in parish {ParishId}";

        /// <summary>Log text: the going-live notice could not be sent.</summary>
        public const string GoLiveLivestreamFailed = "Error while announcing livestream event {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the members of a novena could not be read.</summary>
        public const string GetNovenaMembersFailed = "Error while reading the members of novena {Id} of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the adorers of an adoration hour could not be read.</summary>
        public const string GetAdorationAdorersFailed = "Error while reading the adorers of hour {Id} of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the readings of today could not be read.</summary>
        public const string GetReadingsFailed = "Error while reading the Mass readings of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the USCCB page of a day could not be downloaded or read.</summary>
        public const string ReadingFeedFetchFailed = "The USCCB readings page of {Date} could not be fetched";

        /// <summary>Log text: the USCCB page of a day is not in the expected shape.</summary>
        public const string ReadingFeedPageUnexpected = "The USCCB readings page of {Date} has no title, first reading or Gospel";

        /// <summary>Log text: a day was copied from the USCCB page.</summary>
        public const string ReadingFeedDaySaved = "The readings of {Date} were copied from USCCB ({Written} rows written)";

        /// <summary>Log text: the reading sync failed for a day.</summary>
        public const string ReadingFeedSyncFailed = "Error while copying the Mass readings of {Date}";

        /// <summary>Log text: the reading plan could not be read.</summary>
        public const string GetReadingPlanFailed = "Error while reading the reading plan of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a passage of the reading plan could not be marked.</summary>
        public const string ChangeReadingPlanFailed = "Error while marking passage of reading plan {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a novena could not be joined, changed, left or checked off.</summary>
        public const string ChangeNovenaFailed = "Error while changing novena {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a mass request could not be approved or rejected.</summary>
        public const string DecideMassRequestFailed = "Error while deciding mass request {Id} by user {UserId}";

        /// <summary>Log text: the decision mail of a mass request was not sent (no address or body is logged, legacy defect MR-4).</summary>
        public const string MassRequestMailNotSent = "The decision mail of mass request {Id} was not sent";

        /// <summary>Log text: the mass request report could not be read, printed or exported.</summary>
        public const string MassRequestReportFailed = "Error while reading the mass request report of parish {ParishId}";

        /// <summary>Log text: the liturgy calendar could not be read.</summary>
        public const string GetLiturgyCalendarFailed = "Error while reading the liturgy calendar for parish {ParishId}";

        /// <summary>Log text: the Parish Calendar, a calendar item or the categories could not be read.</summary>
        public const string GetParishCalendarFailed = "Error while reading the parish calendar of parish {ParishId}";

        /// <summary>Log text: a calendar item could not be saved.</summary>
        public const string SaveCalendarItemFailed = "Error while saving a calendar item of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a calendar item could not be deleted.</summary>
        public const string DeleteCalendarItemFailed = "Error while deleting calendar item {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a list, a row or the options of the worship planner (services, templates, settings, items, rehearsals, teams, roles) could not be read.</summary>
        public const string GetWorshipPlannerFailed = "Error while reading the worship planner of parish {ParishId}";

        /// <summary>Log text: a worship service, template, setting, item, rehearsal, team or role could not be saved.</summary>
        public const string SaveWorshipPlannerFailed = "Error while saving the worship planner of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a worship service, template, item, rehearsal, team or role could not be deleted or removed.</summary>
        public const string DeleteWorshipPlannerFailed = "Error while deleting worship planner item {Id} by user {UserId}";

        /// <summary>Log text: the pastor message could not be read.</summary>
        public const string GetPastorMessageFailed = "Error while reading the pastor message of parish {ParishId}";

        /// <summary>Log text: the pastor message could not be saved.</summary>
        public const string SavePastorMessageFailed = "Error while saving the pastor message of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the announcements, one announcement or the audiences could not be read.</summary>
        public const string GetAnnouncementsFailed = "Error while reading the announcements of parish {ParishId}";

        /// <summary>Log text: an announcement could not be saved.</summary>
        public const string SaveAnnouncementFailed = "Error while saving an announcement of parish {ParishId} by user {UserId}";

        /// <summary>Log text: an announcement could not be deleted.</summary>
        public const string DeleteAnnouncementFailed = "Error while deleting announcement {Id} by user {UserId}";

        /// <summary>Log text: the connect cards, one card or the options could not be read.</summary>
        public const string GetConnectCardsFailed = "Error while reading the connect cards of parish {ParishId}";

        /// <summary>Log text: the background or a gallery image of a connect card could not be read.</summary>
        public const string GetConnectCardFileFailed = "Error while reading an image of connect card {Id}";

        /// <summary>Log text: the background or a gallery image of a live connect card is missing from the file folder.</summary>
        public const string ConnectCardFileMissing = "An image of connect card {Id} is missing from the file folder";

        /// <summary>Log text: a connect card could not be saved.</summary>
        public const string SaveConnectCardFailed = "Error while saving a connect card of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a connect card could not be deleted.</summary>
        public const string DeleteConnectCardFailed = "Error while deleting connect card {Id} by user {UserId}";

        /// <summary>Log text: an image could not be added to a Gallery Card.</summary>
        public const string SaveConnectCardImageFailed = "Error while adding an image to connect card {Id} by user {UserId}";

        /// <summary>Log text: an image of a Gallery Card could not be removed.</summary>
        public const string DeleteConnectCardImageFailed = "Error while removing image {ImageId} of connect card {Id} by user {UserId}";

        /// <summary>Log text: a stored connect card image (a refused or failed save, a replaced background or a removed image) could not be removed.</summary>
        public const string ConnectCardFileCleanupFailed = "The connect card file {FileName} could not be removed";

        /// <summary>Log text: the posts, one post or the options of a kind could not be read.</summary>
        public const string GetPostsFailed = "Error while reading the {Kind} posts of parish {ParishId}";

        /// <summary>Log text: the image of a post could not be read.</summary>
        public const string GetPostImageFailed = "Error while reading the image of {Kind} post {Id}";

        /// <summary>Log text: the image of a live post is missing from the file folder.</summary>
        public const string PostImageMissing = "The image of {Kind} post {Id} is missing from the file folder";

        /// <summary>Log text: a post could not be saved.</summary>
        public const string SavePostFailed = "Error while saving a {Kind} post of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a post could not be deleted.</summary>
        public const string DeletePostFailed = "Error while deleting {Kind} post {Id} by user {UserId}";

        /// <summary>Log text: a stored post image (a refused or failed save, or a replaced or removed image) could not be removed.</summary>
        public const string PostFileCleanupFailed = "The post image {FileName} could not be removed";

        /// <summary>Log text: a comment could not be added to a post.</summary>
        public const string SavePostCommentFailed = "Error while adding a comment to {Kind} post {PostId} by user {UserId}";

        /// <summary>Log text: a comment of a post could not be changed.</summary>
        public const string UpdatePostCommentFailed = "Error while changing comment {Id} of a {Kind} post by user {UserId}";

        /// <summary>Log text: a comment of a post could not be deleted.</summary>
        public const string DeletePostCommentFailed = "Error while deleting comment {Id} of a {Kind} post by user {UserId}";

        /// <summary>Log text: the reaction of a user to a post could not be saved.</summary>
        public const string SavePostReactionFailed = "Error while saving the reaction of user {UserId} to {Kind} post {PostId}";

        /// <summary>Log text: the reaction of a user to a post could not be removed.</summary>
        public const string DeletePostReactionFailed = "Error while removing the reaction of user {UserId} to {Kind} post {PostId}";

        /// <summary>Log text: the surveys or the questions of a survey could not be read.</summary>
        public const string GetSurveysFailed = "Error while reading the surveys of parish {ParishId}";

        /// <summary>Log text: a survey could not be saved.</summary>
        public const string SaveSurveyFailed = "Error while saving a survey of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a survey could not be deleted.</summary>
        public const string DeleteSurveyFailed = "Error while deleting survey {Id} by user {UserId}";

        /// <summary>Log text: a question of a survey could not be saved.</summary>
        public const string SaveSurveyQuestionFailed = "Error while saving a survey question of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a question of a survey could not be deleted.</summary>
        public const string DeleteSurveyQuestionFailed = "Error while deleting survey question {Id} by user {UserId}";

        /// <summary>Log text: the open surveys or the form of a survey could not be read for a user.</summary>
        public const string GetSurveyFormFailed = "Error while reading the survey form of parish {ParishId} for user {UserId}";

        /// <summary>Log text: the answers of a user to a survey could not be saved.</summary>
        public const string SaveSurveyResponseFailed = "Error while saving the answers of user {UserId} to survey {SurveyId}";

        /// <summary>Log text: the results of a survey could not be read.</summary>
        public const string GetSurveyResultsFailed = "Error while reading the results of a survey of parish {ParishId}";

        /// <summary>Log text: the audit report could not be read.</summary>
        public const string GetAuditReportFailed = "Error while reading the audit report of parish {ParishId}";

        /// <summary>Log text: the dashboard could not be read.</summary>
        public const string GetDashboardFailed = "Error while reading the dashboard of parish {ParishId}";

        /// <summary>Log text: a banner of the dashboard could not be read.</summary>
        public const string GetDashboardBannerFailed = "Error while reading banner {BannerId} of parish {ParishId} for the dashboard";

        /// <summary>Log text: the Parish 360 View could not be read.</summary>
        public const string GetParish360Failed = "Error while reading the Parish 360 View of parish {ParishId}";

        /// <summary>Log text: a member report could not be read, printed or exported.</summary>
        public const string MemberReportFailed = "Error while reading the {Report} member report of parish {ParishId}";

        /// <summary>Log text: the member directory could not be read, printed or exported.</summary>
        public const string DirectoryReportFailed = "Error while reading member directory {DirectoryType} of parish {ParishId}";

        /// <summary>Log text: a family of the member directory could not be read.</summary>
        public const string DirectoryFamilyFailed = "Error while reading family {FamilyId} of parish {ParishId} for the member directory";

        /// <summary>Log text: the lists of the family statistics filters could not be read.</summary>
        public const string FamilyStatisticsOptionsFailed = "Error while reading the family statistics filters of parish {ParishId}";

        /// <summary>Log text: the family statistics could not be read, printed or exported.</summary>
        public const string FamilyStatisticsFailed = "Error while reading the family statistics of year {Year} of parish {ParishId}";

        /// <summary>Log text: a ministry report or its ministry list could not be read, printed or exported.</summary>
        public const string MinistryReportFailed = "Error while reading the {Report} of parish {ParishId}";

        /// <summary>Log text: a sacramental report could not be read, printed or exported.</summary>
        public const string SacramentReportFailed = "Error while reading the sacramental report {Report} of parish {ParishId}";

        /// <summary>Log text: the mailing labels could not be read.</summary>
        public const string MailingLabelFailed = "Error while reading the mailing labels of target {Target} in format {Format} of parish {ParishId}";

        /// <summary>Log text: a custom report could not be read, saved, run, printed or exported (report 0 for the list, a new report or a preview).</summary>
        public const string CustomReportFailed = "Error while working on custom report {ReportId} of parish {ParishId}";

        /// <summary>Log text: the Virtual Store categories could not be read.</summary>
        public const string GetStoreCategoriesFailed = "Error while reading the Virtual Store categories of parish {ParishId}";

        /// <summary>Log text: a Virtual Store category could not be saved.</summary>
        public const string SaveStoreCategoryFailed = "Error while saving a Virtual Store category of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a Virtual Store category could not be deleted.</summary>
        public const string DeleteStoreCategoryFailed = "Error while deleting Virtual Store category {Id} by user {UserId}";

        /// <summary>Log text: the Virtual Store units could not be read.</summary>
        public const string GetStoreUnitsFailed = "Error while reading the Virtual Store units of parish {ParishId}";

        /// <summary>Log text: a Virtual Store unit could not be saved.</summary>
        public const string SaveStoreUnitFailed = "Error while saving a Virtual Store unit of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a Virtual Store unit could not be deleted.</summary>
        public const string DeleteStoreUnitFailed = "Error while deleting Virtual Store unit {Id} by user {UserId}";

        /// <summary>Log text: the Virtual Store items could not be read.</summary>
        public const string GetStoreItemsFailed = "Error while reading the Virtual Store items of parish {ParishId}";

        /// <summary>Log text: a Virtual Store item could not be saved or changed.</summary>
        public const string SaveStoreItemFailed = "Error while changing a Virtual Store item of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a Virtual Store item could not be deleted.</summary>
        public const string DeleteStoreItemFailed = "Error while deleting Virtual Store item {Id} by user {UserId}";

        /// <summary>Log text: a photo of a Virtual Store item could not be read.</summary>
        public const string GetStoreItemFileFailed = "Error while reading a photo of Virtual Store item {Id}";

        /// <summary>Log text: the photo of a live Virtual Store item is missing from the file folder.</summary>
        public const string StoreItemFileMissing = "A photo of Virtual Store item {Id} is missing from the file folder";

        /// <summary>Log text: a photo of a Virtual Store item could not be added or removed.</summary>
        public const string SaveStoreItemImageFailed = "Error while changing a photo of Virtual Store item {Id} by user {UserId}";

        /// <summary>Log text: a stored Virtual Store photo (a refused or failed save, or a removed photo) could not be removed.</summary>
        public const string StoreItemFileCleanupFailed = "The Virtual Store photo {FileName} could not be removed";

        /// <summary>Log text: the Virtual Store items could not be printed or exported.</summary>
        public const string StoreItemReportFailed = "Error while printing or exporting the Virtual Store items of parish {ParishId}";

        /// <summary>Log text: the stock ledger of the Virtual Store could not be read.</summary>
        public const string GetStoreInventoryFailed = "Error while reading the Virtual Store stock of parish {ParishId}";

        /// <summary>Log text: a stock movement of the Virtual Store could not be posted.</summary>
        public const string SaveStoreInventoryFailed = "Error while posting a Virtual Store stock movement of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the Virtual Store stock lists could not be printed or exported.</summary>
        public const string StoreInventoryReportFailed = "Error while printing or exporting the Virtual Store stock of parish {ParishId}";

        /// <summary>Log text: the member catalogue of the Virtual Store could not be read.</summary>
        public const string GetStoreCatalogFailed = "Error while reading the Virtual Store catalogue of parish {ParishId}";

        /// <summary>Log text: the store settings could not be read.</summary>
        public const string GetStoreSettingFailed = "Error while reading the Virtual Store settings of parish {ParishId}";

        /// <summary>Log text: the store settings could not be saved.</summary>
        public const string SaveStoreSettingFailed = "Error while saving the Virtual Store settings of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the Virtual Store sales could not be read.</summary>
        public const string GetStoreSaleFailed = "Error while reading the Virtual Store sales of parish {ParishId}";

        /// <summary>Log text: a Virtual Store sale could not be saved.</summary>
        public const string SaveStoreSaleFailed = "Error while saving a Virtual Store sale of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the Virtual Store sales settings could not be read.</summary>
        public const string GetStoreSalesSettingFailed = "Error while reading the Virtual Store sales settings of parish {ParishId}";

        /// <summary>Log text: the Virtual Store sales settings could not be saved.</summary>
        public const string SaveStoreSalesSettingFailed = "Error while saving the Virtual Store sales settings of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the Virtual Store returns could not be read.</summary>
        public const string GetStoreReturnFailed = "Error while reading the Virtual Store returns of parish {ParishId}";

        /// <summary>Log text: a Virtual Store return could not be saved.</summary>
        public const string SaveStoreReturnFailed = "Error while saving a Virtual Store return of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the Virtual Store sales reports could not be read, printed or exported.</summary>
        public const string StoreSalesReportFailed = "Error while reading or exporting the Virtual Store sales of parish {ParishId}";

        /// <summary>Log text: the Virtual Store cart, orders, receipts or returns of a member could not be read.</summary>
        public const string GetStoreShopFailed = "Error while reading the Virtual Store shop of parish {ParishId} for user {UserId}";

        /// <summary>Log text: a Virtual Store cart change, order or cancellation of a member could not be saved.</summary>
        public const string SaveStoreShopFailed = "Error while saving a Virtual Store cart or order of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the Virtual Store order queue could not be read or exported.</summary>
        public const string GetStoreOrderFailed = "Error while reading the Virtual Store orders of parish {ParishId}";

        /// <summary>Log text: a Virtual Store order could not be changed, completed or cancelled.</summary>
        public const string SaveStoreOrderFailed = "Error while changing a Virtual Store order of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the Virtual Store order settings could not be read.</summary>
        public const string GetStoreOrderSettingFailed = "Error while reading the Virtual Store order settings of parish {ParishId}";

        /// <summary>Log text: the Virtual Store order settings could not be saved.</summary>
        public const string SaveStoreOrderSettingFailed = "Error while saving the Virtual Store order settings of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the expiry job closed orders whose hold had ended; {Expired} is the number of orders.</summary>
        public const string StoreOrdersExpired = "The Virtual Store expiry job closed {Expired} orders whose hold had ended";

        /// <summary>Log text: the notifications about orders could not be written; the change itself was saved. {Count} is the number of notifications.</summary>
        public const string StoreOrderNotifyFailed = "The Virtual Store could not write {Count} order notifications";

        /// <summary>Log text: the expiry job failed; the next tick tries again.</summary>
        public const string StoreOrderExpiryFailed = "The Virtual Store expiry job failed";

        /// <summary>Log text: the Virtual Store delivery zones, queue or a delivery could not be read (the address and the phone number are never logged).</summary>
        public const string GetStoreDeliveryFailed = "Error while reading the Virtual Store deliveries of parish {ParishId}";

        /// <summary>Log text: a Virtual Store delivery zone or delivery step could not be saved (the address and the phone number are never logged).</summary>
        public const string SaveStoreDeliveryFailed = "Error while changing a Virtual Store delivery of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the counts of the Community Directory could not be read.</summary>
        public const string GetCommunityDirectorySummaryFailed = "Error while reading the Community Directory counts of parish {ParishId}";

        /// <summary>Log text: a list of the Community Directory could not be read.</summary>
        public const string GetCommunityDirectoryListFailed = "Error while reading the Community Directory list {List} of parish {ParishId}";

        /// <summary>Log text: the household listing of the Community Directory could not be saved.</summary>
        public const string SaveCommunityDirectoryListingFailed = "Error while saving the directory listing of user {UserId} in parish {ParishId}";

        /// <summary>Log text: the "Who to contact for..." list, a topic or the message people could not be read.</summary>
        public const string GetDirectoryContactFailed = "Error while reading the directory contacts ({List}) of parish {ParishId}";

        /// <summary>Log text: a "Who to contact for..." topic could not be added, updated or deleted.</summary>
        public const string SaveDirectoryContactFailed = "Error while changing a directory contact of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the document categories or the form options of the Document Library could not be read.</summary>
        public const string GetDocumentCategoriesFailed = "Error while reading the document categories of parish {ParishId}";

        /// <summary>Log text: a document category could not be added, updated or deleted.</summary>
        public const string SaveDocumentCategoryFailed = "Error while changing a document category of parish {ParishId} by user {UserId}";

        /// <summary>Log text: the documents of the Document Library could not be read.</summary>
        public const string GetLibraryDocumentsFailed = "Error while reading the Document Library of parish {ParishId}";

        /// <summary>Log text: a document could not be added, updated, published, unpublished or deleted, or a file removed.</summary>
        public const string SaveDocumentFailed = "Error while changing a document of parish {ParishId} by user {UserId}";

        /// <summary>Log text: a file of a document could not be read (staff preview, parishioner preview or download).</summary>
        public const string GetDocumentFileFailed = "Error while reading a file of document {Id} for user {UserId}";

        /// <summary>Log text: the row of a document file names a file that is not in the file folder.</summary>
        public const string DocumentFileMissing = "A file of document {Id} is missing from the file folder";

        /// <summary>Log text: a stored document file could not be removed after a refused or failed save.</summary>
        public const string DocumentFileCleanupFailed = "The document file {FileName} could not be removed";

        /// <summary>Log text: the summary or the list of the Documents Center could not be read.</summary>
        public const string GetDocumentCenterFailed = "Error while reading the Documents Center of parish {ParishId}";

        /// <summary>Log text: a document could not be added to or removed from the saved list of a user.</summary>
        public const string SaveCenterDocumentFailed = "Error while changing the saved document {Id} of user {UserId}";

        /// <summary>Log text: the downloads of a user could not be read.</summary>
        public const string GetMyDownloadsFailed = "Error while reading the document downloads of user {UserId} in parish {ParishId}";

        /// <summary>Log text: the who-viewed list or a report of the Document Library could not be read.</summary>
        public const string GetDocumentReportFailed = "Error while reading the document activity of parish {ParishId}";

        /// <summary>Log text: a round of the document due-date reminder job finished.</summary>
        public const string DocumentRemindersSent = "Document due-date reminders: {Documents} documents, {Notifications} notifications";

        /// <summary>Log text: a round of the document due-date reminder job failed.</summary>
        public const string DocumentRemindersFailed = "Error while sending the document due-date reminders";

        /// <summary>Log text: an online form or its submissions could not be read.</summary>
        public const string GetDocumentFormFailed = "Error while reading the online form {Id} of parish {ParishId}";

        /// <summary>Log text: the fields of an online form or a submission could not be changed.</summary>
        public const string SaveDocumentFormFailed = "Error while changing the online form {Id} of parish {ParishId} by user {UserId}";

        /// <summary>Log text: an online form could not be submitted.</summary>
        public const string SubmitDocumentFormFailed = "Error while submitting the online form {Id} by user {UserId}";

        /// <summary>Log text: the form submissions of a user could not be read.</summary>
        public const string GetMyFormSubmissionsFailed = "Error while reading the form submissions of user {UserId} in parish {ParishId}";

        /// <summary>Log text: the families of the audience picker, the PDF fields or the field map of a document could not be read or saved.</summary>
        public const string DocumentPersonalisationFailed = "Error while reading or saving the audience or the personalisation of document {Id} of parish {ParishId}";

        /// <summary>Log text: a PDF could not be read or filled; the file is served or refused without the personal data.</summary>
        public const string DocumentPdfUnreadable = "The PDF of document {Id} could not be read or filled";

        /// <summary>The watermark of a View Only preview could not be drawn (phase DC4; the preview is answered 500, the file is not served).</summary>
        public const string DocumentWatermarkFailed = "The watermark of the preview of document {Id} for user {UserId} could not be drawn";
    }

    /// <summary>
    /// Mail content of the Parish service (not a message catalog entry: the HTML of a mail is content). The service fills the placeholders with string.Format and
    /// HTML-encodes every value typed by a user.
    /// </summary>
    public static class ParishMailContents
    {
        /// <summary>The subject of the mail of an approved mass request: {0} the encoded church name.</summary>
        public static readonly System.Text.CompositeFormat MassRequestApprovedSubject = System.Text.CompositeFormat.Parse("Your Mass Request At {0} Is Approved");

        /// <summary>The subject of the mail of a rejected mass request: {0} the encoded church name.</summary>
        public static readonly System.Text.CompositeFormat MassRequestRejectedSubject = System.Text.CompositeFormat.Parse("Your Mass Request At {0} Is Rejected");

        /// <summary>The body of the mail of an approved mass request: {0} the encoded name, {1} the encoded intention, {2} the first choice date, {3} the encoded
        /// church name, {4} the amount.</summary>
        public static readonly System.Text.CompositeFormat MassRequestApprovedBody = System.Text.CompositeFormat.Parse("<p>Dear {0},</p><p>Your mass request for the intention \"{1}\" on {2} at {3} is approved. Amount: {4}.</p>");

        /// <summary>The body of the mail of a rejected mass request: {0} the encoded name, {1} the encoded intention, {2} the first choice date, {3} the encoded
        /// church name, {4} the encoded reason.</summary>
        public static readonly System.Text.CompositeFormat MassRequestRejectedBody = System.Text.CompositeFormat.Parse("<p>Dear {0},</p><p>Your mass request for the intention \"{1}\" on {2} at {3} is rejected. Reason: {4}</p>");
    }

    /// <summary>
    /// Text of the notifications the Virtual Store writes to a member about an order (the feed of Parish.Notification; content, not a message of the API). The service fills the
    /// placeholders with string.Format.
    /// </summary>
    public static class ParishNotificationContents
    {
        /// <summary>The title of the notification of a confirmed order.</summary>
        public const string StoreOrderConfirmedTitle = "Order Confirmed";

        /// <summary>The text of the notification of a confirmed order: {0} the order number.</summary>
        public static readonly System.Text.CompositeFormat StoreOrderConfirmedText = System.Text.CompositeFormat.Parse("Your Order {0} Has Been Confirmed By The Parish Store.");

        /// <summary>The title of the notification of an order that is ready for pickup.</summary>
        public const string StoreOrderReadyTitle = "Order Ready For Pickup";

        /// <summary>The text of the notification of an order that is ready for pickup: {0} the order number.</summary>
        public static readonly System.Text.CompositeFormat StoreOrderReadyText = System.Text.CompositeFormat.Parse("Your Order {0} Is Ready For Pickup At The Parish Store.");

        /// <summary>The title of the notification of an order cancelled by the parish office.</summary>
        public const string StoreOrderCancelledTitle = "Order Cancelled";

        /// <summary>The text of the notification of an order cancelled by the parish office: {0} the order number, {1} the reason.</summary>
        public static readonly System.Text.CompositeFormat StoreOrderCancelledText = System.Text.CompositeFormat.Parse("Your Order {0} Was Cancelled By The Parish Store. Reason: {1}");

        /// <summary>The title of the notification of an order that expired.</summary>
        public const string StoreOrderExpiredTitle = "Order Expired";

        /// <summary>The text of the notification of an order that expired: {0} the order number.</summary>
        public static readonly System.Text.CompositeFormat StoreOrderExpiredText = System.Text.CompositeFormat.Parse("Your Order {0} Expired Because It Was Not Collected In Time.");

        /// <summary>The title of the notification of a shipped delivery order.</summary>
        public const string StoreOrderShippedTitle = "Order Shipped";

        /// <summary>The text of the notification of a shipped delivery order: {0} the order number.</summary>
        public static readonly System.Text.CompositeFormat StoreOrderShippedText = System.Text.CompositeFormat.Parse("Your Order {0} Has Been Shipped. Open My Orders For The Carrier And The Tracking Number.");

        /// <summary>The title of the notification of a delivered order.</summary>
        public const string StoreOrderDeliveredTitle = "Order Delivered";

        /// <summary>The text of the notification of a delivered order: {0} the order number.</summary>
        public static readonly System.Text.CompositeFormat StoreOrderDeliveredText = System.Text.CompositeFormat.Parse("Your Order {0} Has Been Delivered. Thank You For Shopping At The Parish Store.");

        /// <summary>The title of the notification of a newly published document (the content is the document title; the link opens the Documents Center).</summary>
        public const string DocumentPublishedTitle = "New Document Published";

        /// <summary>The title of the due-date reminder of a document (the content is the document title and its tag).</summary>
        public const string DocumentDueTitle = "Document Due Soon";

        /// <summary>The title of the notification of a new online form submission sent to the parish Admins and Pastor (the content is the form title; the link opens /document-form-submissions; phase DC3).</summary>
        public const string DocumentFormSubmittedTitle = "New Form Submission";
    }
}
