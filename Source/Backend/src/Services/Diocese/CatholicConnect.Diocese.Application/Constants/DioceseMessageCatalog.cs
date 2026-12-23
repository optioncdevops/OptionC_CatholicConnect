namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// Diocese-specific status codes returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// Most outcomes map to a shared code (409 for a duplicate, 422 for a rule, 403 for a right); the codes below are the exceptions.
    /// </summary>
    public static class DioceseErrorCodes
    {
        /// <summary>The legacy OptionC Diocese API did not answer (connection refused, timeout): HTTP 503 Service Unavailable.</summary>
        public const int LegacyApiUnavailable = 503;
    }

    /// <summary>
    /// Diocese-specific user-facing messages returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages.
    /// Title Case, a complete sentence ending with a period (backend-api-standards rule 0.27).
    /// </summary>
    public static class DioceseMessages
    {
        /// <summary>Sign-in refused: the same text for an unknown e-mail and a wrong password, so an e-mail cannot be probed.</summary>
        public const string SignInFailed = "Invalid Email Or Password.";

        /// <summary>Sign-in succeeded.</summary>
        public const string SignedInSuccessfully = "Signed In Successfully.";

        /// <summary>The sign-out of a Diocese app session (the sign-in cookies were removed).</summary>
        public const string SignedOutSuccessfully = "Signed Out Successfully.";

        /// <summary>The transfer id of a sign-in-as request is missing.</summary>
        public const string TransferIdRequired = "Transfer Id Is Required.";

        /// <summary>The CFR launch could not be verified (CFR refused the code).</summary>
        public const string LaunchFailed = "Sign In From CFR Failed. Open The App From CFR Again.";

        /// <summary>No Diocese portal account matches the CFR e-mail.</summary>
        public const string LaunchAccountNotFound = "No Diocese Portal Account Matches Your CFR Email. Contact Your Administrator.";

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

        /// <summary>The current password given for a change is wrong.</summary>
        public const string CurrentPasswordIncorrect = "The Current Password Is Incorrect.";

        /// <summary>The password was changed.</summary>
        public const string PasswordChanged = "Password Changed Successfully.";

        /// <summary>A person chosen on the diocese form is not an active member of the diocese with the expected role.</summary>
        public const string DiocesePersonInvalid = "The Selected Bishop, Secretary, Vicar General Or Administrator Is Not Valid For This Diocese.";

        /// <summary>Another diocese already has the name typed on the diocese form.</summary>
        public const string DioceseNameExists = "A Diocese With This Name Already Exists.";

        /// <summary>The state does not belong to the country.</summary>
        public const string StateNotInCountry = "The Selected State Does Not Belong To The Selected Country.";

        /// <summary>A vicariate with the same code exists in the diocese.</summary>
        public const string VicariateCodeExists = "A Deanery With This Id Already Exists.";

        /// <summary>A vicariate with the same name exists in the diocese.</summary>
        public const string VicariateNameExists = "A Deanery With This Name Already Exists.";

        /// <summary>A vicariate with the same e-mail exists in the diocese.</summary>
        public const string VicariateEmailExists = "A Deanery With This Email Already Exists.";

        /// <summary>The vicar chosen is not an active pastor of the diocese.</summary>
        public const string VicarInvalid = "The Selected Vicar General Is Not An Active Pastor Of This Diocese.";

        /// <summary>The vicariate code is required because the diocese does not generate codes.</summary>
        public const string VicariateCodeRequired = "Id Is Required.";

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

        /// <summary>Validation: diocese name missing.</summary>
        public const string DioceseNameRequired = "Diocese Name Is Required.";

        /// <summary>Validation: diocese name too long.</summary>
        public const string DioceseNameTooLong = "Diocese Name Is Too Long.";

        /// <summary>Validation: motto too long.</summary>
        public const string MottoTooLong = "Motto Is Too Long.";

        /// <summary>Validation: the history has more text than the limit.</summary>
        public const string HistoryTooLong = "History Must Be 1000 Characters Or Fewer.";

        /// <summary>Validation: the notes have more text than the limit.</summary>
        public const string NotesTooLong = "Notes Must Be 1000 Characters Or Fewer.";

        /// <summary>Validation: the bishop is missing on the diocese form.</summary>
        public const string BishopRequired = "Bishop Is Required.";

        /// <summary>Validation: start date missing.</summary>
        public const string StartDateRequired = "Start Date Is Required.";

        /// <summary>Validation: start date in the future.</summary>
        public const string StartDateInFuture = "Start Date Cannot Be In The Future.";

        /// <summary>Validation: establishment date missing.</summary>
        public const string EstablishmentDateRequired = "Establishment Date Is Required.";

        /// <summary>Validation: establishment date in the future.</summary>
        public const string EstablishmentDateInFuture = "Establishment Date Cannot Be In The Future.";

        /// <summary>Validation: establishment date before the start date.</summary>
        public const string EstablishmentDateBeforeStart = "Establishment Date Cannot Be Before The Start Date.";

        /// <summary>Validation: address line 1 missing.</summary>
        public const string AddressLine1Required = "Address Line 1 Is Required.";

        /// <summary>Validation: an address line too long.</summary>
        public const string AddressTooLong = "Address Is Too Long.";

        /// <summary>Validation: city missing.</summary>
        public const string CityRequired = "City Is Required.";

        /// <summary>Validation: city too long.</summary>
        public const string CityTooLong = "City Is Too Long.";

        /// <summary>Validation: state missing.</summary>
        public const string StateRequired = "State Is Required.";

        /// <summary>Validation: country missing.</summary>
        public const string CountryRequired = "Country Is Required.";

        /// <summary>Validation: zip code missing.</summary>
        public const string ZipCodeRequired = "Zip Code Is Required.";

        /// <summary>Validation: a zip code that cannot exist (five zeros, or a ZIP+4 add-on of four zeros).</summary>
        public const string ZipCodeImpossible = "Enter A Valid Zip Code, For Example 45202.";

        /// <summary>Validation: zip code not valid.</summary>
        public const string ZipCodeInvalid = "Enter A Valid Zip Code.";

        /// <summary>Validation: mobile number missing.</summary>
        public const string MobileRequired = "Mobile Number Is Required.";

        /// <summary>Validation: mobile number not valid.</summary>
        public const string MobileInvalid = "Please Enter Minimum 10 Digits.";

        /// <summary>Validation: landline not valid.</summary>
        public const string PhoneInvalid = "Phone (Landline) Must Have At Least 10 Digits.";

        /// <summary>Validation: the landline country calling code is not a plus sign and one to four digits.</summary>
        public const string LandlineCountryCodeInvalid = "Select A Valid Landline Country Code.";

        /// <summary>Validation: a landline with the code +1 is not a valid US number (ten digits, area code and exchange code starting with 2 to 9).</summary>
        public const string PhoneUsInvalid = "Enter A Valid US Landline Number, For Example (202) 555-0123.";

        /// <summary>Validation: a landline of another country does not hold four to fourteen digits.</summary>
        public const string PhoneInternationalInvalid = "Enter A Valid Landline Number With 4 To 14 Digits.";

        /// <summary>Validation: fax not valid.</summary>
        public const string FaxInvalid = "Fax Must Contain Digits Only.";

        /// <summary>Validation: website not valid.</summary>
        public const string WebsiteInvalid = "Enter A Valid Website Address.";

        /// <summary>Validation: a phone, mobile or fax number that cannot exist (shared by every Diocese form; {PropertyName} is the field).</summary>
        public const string PhoneNumberImpossible = "{PropertyName} Must Be A Valid US Phone Number, For Example (202) 555-0123.";

        /// <summary>Validation: a city that is not made of letters, spaces, periods, apostrophes and hyphens (shared by every Diocese form; {PropertyName} is the field).</summary>
        public const string CityNameInvalid = "{PropertyName} Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.";

        /// <summary>Validation: an id or code that is not made of letters, digits, periods, underscores and hyphens (shared by every Diocese id field; {PropertyName} is the field).</summary>
        public const string CodeTextInvalid = "{PropertyName} Must Start With A Letter Or Digit And Contain Only Letters, Digits, Periods, Underscores And Hyphens.";

        /// <summary>Validation: a name that is not made of letters, spaces, periods, apostrophes and hyphens (the Diocese name; {PropertyName} is the field).</summary>
        public const string NameTextInvalid = "{PropertyName} Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.";

        /// <summary>Validation: a website that is not a full web address with a domain (shared by every Diocese form; {PropertyName} is the field).</summary>
        public const string WebsiteAddressInvalid = "{PropertyName} Must Be A Full Web Address, For Example https://www.example.org.";

        /// <summary>Validation: a plain-text field that carries an HTML tag (shared by every Diocese form; {PropertyName} is the field).</summary>
        public const string HtmlTagNotAllowed = "{PropertyName} Must Not Contain HTML Tags.";

        /// <summary>Validation: a person id is not a valid identifier.</summary>
        public const string PersonInvalid = "Select A Valid Person.";

        /// <summary>Validation: the bishop's secretary of the diocese details is missing.</summary>
        public const string BishopSecretaryRequired = "Bishop's Secretary Is Required.";

        /// <summary>Validation: the administrator of the diocese details is missing.</summary>
        public const string AdministratorRequired = "Administrator Is Required.";

        /// <summary>Validation: vicariate code too long.</summary>
        public const string VicariateCodeTooLong = "Id Is Too Long.";

        /// <summary>Validation: vicariate name missing.</summary>
        public const string VicariateNameRequired = "Name Is Required.";

        /// <summary>Validation: vicariate name too long.</summary>
        public const string VicariateNameTooLong = "Name Is Too Long.";

        /// <summary>Validation: vicar missing.</summary>
        public const string VicarRequired = "Vicar General Is Required.";

        /// <summary>Validation: vicariate identifier missing.</summary>
        public const string VicariateIdRequired = "Deanery Is Required.";

        /// <summary>A vicariate used by parishes cannot be deleted (the legacy "Record referred").</summary>
        public const string VicariateInUse = "This Deanery Is Used By Parishes And Cannot Be Deleted.";

        /// <summary>Validation: Add Parish To The Vicariate was sent without a parish.</summary>
        public const string VicariateParishesRequired = "Select At Least One Parish.";

        /// <summary>Validation: a parish id of Add Parish To The Vicariate is not a valid identifier.</summary>
        public const string VicariateParishIdInvalid = "Select A Valid Parish.";

        /// <summary>Add Parish To The Vicariate: a chosen parish is not a live main parish of the diocese (procedure result -5).</summary>
        public const string VicariateParishInvalid = "A Selected Parish Is Not A Parish Of This Diocese.";

        /// <summary>Add Parish To The Vicariate: a chosen parish already belongs to another vicariate and is not moved (procedure result -6).</summary>
        public const string VicariateParishInOtherVicariate = "A Selected Parish Already Belongs To Another Deanery.";

        /// <summary>An institute with the same code exists in the diocese.</summary>
        public const string InstituteCodeExists = "Institute Id Already Exists.";

        /// <summary>An institute with the same name exists in the diocese.</summary>
        public const string InstituteNameExists = "Institute Name Already Exists.";

        /// <summary>Validation: institute code missing.</summary>
        public const string InstituteCodeRequired = "Institute Id Is Required.";

        /// <summary>Validation: institute code too long.</summary>
        public const string InstituteCodeTooLong = "Institute Id Is Too Long.";

        /// <summary>Validation: institute name missing.</summary>
        public const string InstituteNameRequired = "Institute Name Is Required.";

        /// <summary>Validation: institute name too long.</summary>
        public const string InstituteNameTooLong = "Institute Name Is Too Long.";

        /// <summary>Validation: institute name holds a digit (the legacy form blocked digits).</summary>
        public const string InstituteNameInvalid = "Institute Name Cannot Contain Digits.";

        /// <summary>Validation: who manages the institute is missing or not Religious Men or Religious Women.</summary>
        public const string InstituteManageByInvalid = "Manage By Is Required.";

        /// <summary>Validation: institute identifier missing.</summary>
        public const string InstituteIdRequired = "Institute Is Required.";

        /// <summary>Validation: the office of a leadership history row is not one of the four offices.</summary>
        public const string LeadershipRoleInvalid = "Select A Valid Office.";

        /// <summary>Validation: the name of a past holder is missing.</summary>
        public const string LeadershipNameRequired = "Name Is Required.";

        /// <summary>Validation: the name of a past holder is longer than the column.</summary>
        public const string LeadershipNameTooLong = "Name Is Too Long.";

        /// <summary>Validation: the joined on date of a past holder is missing.</summary>
        public const string LeadershipJoinedOnRequired = "Joined On Date Is Required.";

        /// <summary>Validation: a joined on date (history row or Diocese Details form) is in the future.</summary>
        public const string LeadershipJoinedOnInFuture = "Joined On Date Cannot Be In The Future.";

        /// <summary>Validation: a joined on date (history row or Diocese Details form) is before 1 January 1500.</summary>
        public const string LeadershipJoinedOnTooEarly = "Joined On Date Cannot Be Before 1500.";

        /// <summary>Validation: the ended on date of a past holder is missing.</summary>
        public const string LeadershipEndedOnRequired = "Ended On Date Is Required.";

        /// <summary>Validation: the ended on date is in the future.</summary>
        public const string LeadershipEndedOnInFuture = "Ended On Date Cannot Be In The Future.";

        /// <summary>Validation: the ended on date is before 1 January 1500.</summary>
        public const string LeadershipEndedOnTooEarly = "Ended On Date Cannot Be Before 1500.";

        /// <summary>Validation: the ended on date is before the joined on date.</summary>
        public const string LeadershipEndedOnBeforeJoinedOn = "Ended On Date Cannot Be Before The Joined On Date.";

        /// <summary>Validation: the notes are longer than the column.</summary>
        public const string LeadershipNotesTooLong = "Notes Are Too Long.";

        /// <summary>Validation: the identifier of a leadership history row is missing.</summary>
        public const string LeadershipIdRequired = "Leadership Record Is Required.";

        /// <summary>The procedure refused the dates of a history row (the end before the start, or a past row without both dates): UnprocessableEntity.</summary>
        public const string LeadershipDatesInvalid = "The Ended On Date Cannot Be Before The Joined On Date, And A Past Holder Needs Both Dates.";

        /// <summary>The period of a history row overlaps another holder of the same office: Conflict.</summary>
        public const string LeadershipPeriodOverlaps = "This Period Overlaps Another Holder Of The Same Office.";

        /// <summary>The current holder row accepts only its joined on date and notes: UnprocessableEntity.</summary>
        public const string LeadershipCurrentHolderEdit = "The Current Holder Is Changed On The Diocese Details Form. Only Its Joined On Date And Notes Can Be Edited.";

        /// <summary>The current holder row cannot be deleted: UnprocessableEntity.</summary>
        public const string LeadershipCurrentHolderDelete = "The Current Holder Cannot Be Deleted.";

        /// <summary>The Diocese Details save: a joined on date of a changed holder conflicts with the history of that office: Conflict.</summary>
        public const string DioceseJoinedOnConflict = "The Joined On Date Conflicts With The History Of That Office: It Is Before The Previous Holder Started Or Inside Another Holder's Period.";

        /// <summary>A parish (or a mission parish of the Parish portal, a dbo.Parish row too) with the same code exists in the diocese.</summary>
        public const string ParishCodeExists = "A Parish With This Id Already Exists.";

        /// <summary>A parish (or a mission parish of the Parish portal, a dbo.Parish row too) with the same e-mail exists.</summary>
        public const string ParishEmailExists = "A Parish With This Email Already Exists.";

        /// <summary>An account with the login e-mail of the parish administrator exists.</summary>
        public const string ParishAdminEmailExists = "An Account With This Login Email Already Exists.";

        /// <summary>The vicariate is not one of the diocese.</summary>
        public const string ParishVicariateInvalid = "The Selected Deanery Is Not Valid For This Diocese.";

        /// <summary>A parish whose mission parishes are live in the Parish portal cannot be deleted.</summary>
        public const string ParishHasMissionParishes = "This Parish Has Mission Parishes In The Parish Portal And Cannot Be Deleted.";

        /// <summary>A parish with live families of the Parish portal cannot be deleted.</summary>
        public const string ParishHasFamilies = "This Parish Has Families And Cannot Be Deleted.";

        /// <summary>A parish that owns or houses an institution of the register cannot be deleted.</summary>
        public const string ParishHasInstitutions = "This Parish Has Institutions And Cannot Be Deleted.";

        /// <summary>A parish that is one of the parishes of a cluster cannot be deleted (script 852, code -11).</summary>
        public const string ParishInCluster = "This Parish Is In A Cluster And Cannot Be Deleted. Remove It From The Cluster First.";

        /// <summary>The parish or cluster code is required because the diocese does not generate codes.</summary>
        public const string ParishCodeRequired = "Id Is Required.";

        /// <summary>A cluster with the same Id exists in the diocese (Diocese.usp_Cluster_Manage, code -99).</summary>
        public const string ClusterCodeExists = "A Cluster With This Id Already Exists.";

        /// <summary>The cluster holds fewer than two parishes (code -7, and the validator).</summary>
        public const string ClusterTooFewParishes = "Select At Least Two Parishes For The Cluster.";

        /// <summary>Validation: the cluster holds more parishes than ClusterLimits.MaxParishes.</summary>
        public const string ClusterTooManyParishes = "A Cluster Can Hold At Most 50 Parishes.";

        /// <summary>Validation: a parish of the cluster is not a valid id or is chosen twice.</summary>
        public const string ClusterParishesInvalid = "The Selected Parishes Are Not Valid.";

        /// <summary>A parish of the cluster is not a live parish of the diocese (code -6).</summary>
        public const string ClusterParishInvalid = "A Selected Parish Is Not Valid For This Diocese.";

        /// <summary>Validation: the main parish of the cluster is missing.</summary>
        public const string ClusterMainParishRequired = "Main Parish Is Required.";

        /// <summary>The main parish is not one of the parishes of the cluster (code -5, and the validator).</summary>
        public const string ClusterMainParishNotInCluster = "The Main Parish Must Be One Of The Selected Parishes.";

        /// <summary>A parish of the cluster already belongs to another cluster (code -4); {0} is the parish name, or a general text when the procedure names none.</summary>
        public static readonly System.Text.CompositeFormat ClusterParishInOtherCluster = System.Text.CompositeFormat.Parse("{0} Is Already In Another Cluster.");

        /// <summary>The parish named in ClusterParishInOtherCluster when the procedure could not name it (a parallel save took the parish).</summary>
        public const string ClusterParishInOtherClusterUnnamed = "A Selected Parish";

        /// <summary>The main parish cannot change while clergy serve the cluster (code -8).</summary>
        public const string ClusterMainParishLocked = "The Main Parish Cannot Be Changed While Clergy Are Assigned To The Cluster. Transfer Them First.";

        /// <summary>A parish added to the cluster, or its main parish, already has a parish priest (code -10, script 857); {0} is the parish name, or a general text.</summary>
        public static readonly System.Text.CompositeFormat ClusterParishHasPriest = System.Text.CompositeFormat.Parse("{0} Already Has A Parish Priest.");

        /// <summary>The parish priest chosen for the cluster is no longer a free pastor (code -11, script 857).</summary>
        public const string ClusterPastorNotAvailable = "The Selected Parish Priest Is Not Available. Choose A Pastor Who Serves No Parish.";

        /// <summary>Validation: the parish priest of the cluster is not a positive id.</summary>
        public const string ClusterPastorInvalid = "Parish Priest Is Not Valid.";

        /// <summary>A cluster served by clergy cannot be deleted (code -9).</summary>
        public const string ClusterHasClergy = "This Cluster Has Clergy Assigned And Cannot Be Deleted. Transfer Them First.";

        /// <summary>Validation: the cluster to update is missing.</summary>
        public const string ClusterIdRequired = "Cluster Is Required.";

        /// <summary>Validation: the parish filter of the cluster list is not a valid id.</summary>
        public const string ClusterFilterParishInvalid = "Parish Is Not Valid.";

        /// <summary>The parish priest or a priest of the clergy is not valid for the new parish, or a person is in two lists.</summary>
        public const string ParishClergyInvalid = "The Selected Parish Priest, Pastors, Associate Pastors Or Assistant Pastors Are Not Valid For This Parish.";

        /// <summary>Validation: an entry of the Pastors list of a new parish is not a valid account id.</summary>
        public const string PastorsInvalid = "Pastors Are Not Valid.";

        /// <summary>Validation: the parish priest of a new parish is also in its Pastors list.</summary>
        public const string ParishPriestInPastors = "The Parish Priest Cannot Also Be One Of The Pastors.";

        /// <summary>Validation: patron missing.</summary>
        public const string PatronRequired = "Patron Is Required.";

        /// <summary>Validation: patron too long.</summary>
        public const string PatronTooLong = "Patron Is Too Long.";

        /// <summary>Validation: name of a parish or mission parish missing.</summary>
        public const string NameRequired = "Name Is Required.";

        /// <summary>Validation: name too long.</summary>
        public const string NameTooLong = "Name Is Too Long.";

        /// <summary>Validation: code too long.</summary>
        public const string CodeTooLong = "Id Is Too Long.";

        /// <summary>Validation: a text field too long (website, landmark, address).</summary>
        public const string TextTooLong = "The Text Is Too Long.";

        /// <summary>Validation: the parish to update missing.</summary>
        public const string ParishIdRequired = "Parish Is Required.";

        /// <summary>Validation: first name of the administrator missing.</summary>
        public const string FirstNameRequired = "First Name Is Required.";

        /// <summary>Validation: last name of the administrator missing.</summary>
        public const string LastNameRequired = "Last Name Is Required.";

        /// <summary>Validation: a person name too long or with characters other than letters.</summary>
        public const string PersonNameInvalid = "Enter A Valid Name.";

        /// <summary>Validation: gender of the administrator missing.</summary>
        public const string GenderRequired = "Gender Is Required.";

        /// <summary>Validation: the same priest chosen twice in the clergy lists.</summary>
        public const string ClergyDuplicate = "A Priest Can Be Chosen Only Once.";

        /// <summary>Validation: an id prefix is missing while the ids are automatic.</summary>
        public const string SettingPrefixRequired = "Every Id Prefix Is Required For Automatic Ids.";

        /// <summary>Validation: an id prefix is longer than 15 characters.</summary>
        public const string SettingPrefixTooLong = "An Id Prefix Must Be 15 Characters Or Fewer.";

        /// <summary>Validation: the Google Calendar id is longer than 255 characters.</summary>
        public const string GoogleCalendarIdTooLong = "The Google Calendar Id Must Be 255 Characters Or Fewer.";

        /// <summary>Validation: the Google Calendar url is longer than 500 characters.</summary>
        public const string GoogleCalendarUrlTooLong = "The Google Calendar Url Must Be 500 Characters Or Fewer.";

        /// <summary>Validation: no image file was sent.</summary>
        public const string ImageRequired = "An Image Is Required.";

        /// <summary>Validation: a banner image is larger than 2 MB.</summary>
        public const string BannerTooLarge = "A Banner Image Must Be 2 MB Or Smaller.";

        /// <summary>Validation: a logo or signature image is larger than 1 MB.</summary>
        public const string LogoTooLarge = "A Logo Or Signature Image Must Be 1 MB Or Smaller.";

        /// <summary>The logo of a parish was stored (the Parish form).</summary>
        public const string ParishLogoUploaded = "Logo Uploaded Successfully.";

        /// <summary>The logo of a parish was removed (the Parish form).</summary>
        public const string ParishLogoRemoved = "Logo Removed Successfully.";

        /// <summary>Validation: the file is not a PNG or JPEG image.</summary>
        public const string ImageInvalidType = "An Image Must Be A PNG Or JPEG Image.";

        /// <summary>Report Settings validation: the sacrament is not one of the four.</summary>
        public const string CertificateSacramentInvalid = "Sacrament Is Not Valid.";

        /// <summary>Report Settings validation: no template was chosen.</summary>
        public const string CertificateTemplateRequired = "Template Is Required.";

        /// <summary>Report Settings business rule: the template is not a built-in one or one of the diocese's own active templates.</summary>
        public const string CertificateTemplateInvalid = "This Template Is Not Available For The Sacrament.";

        /// <summary>Report Settings validation: the template name is missing.</summary>
        public const string CertificateTemplateNameRequired = "Template Name Is Required.";

        /// <summary>Report Settings validation: the template name is longer than CertificateTemplateLimits.NameMaxLength.</summary>
        public const string CertificateTemplateNameTooLong = "Template Name Must Be At Most 100 Characters.";

        /// <summary>Report Settings validation: the description is longer than CertificateTemplateLimits.DescriptionMaxLength.</summary>
        public const string CertificateTemplateDescriptionTooLong = "Description Must Be At Most 300 Characters.";

        /// <summary>Report Settings validation: the template to copy is not a positive identifier.</summary>
        public const string CertificateTemplateSourceRequired = "Template To Copy Is Not Valid.";

        /// <summary>Report Settings business rule: the template to copy is not available to the diocese for the sacrament.</summary>
        public const string CertificateTemplateSourceInvalid = "The Template To Copy Is Not Available For The Sacrament.";

        /// <summary>Report Settings business rule: the name is used by another active template of the diocese for the sacrament.</summary>
        public const string CertificateTemplateNameExists = "A Template With This Name Already Exists For The Sacrament.";

        /// <summary>Report Settings validation: the banner image is empty.</summary>
        public const string CertificateBannerRequired = "A Banner Image Is Required.";

        /// <summary>Report Settings validation: the banner image is larger than CertificateTemplateLimits.BannerMaxBytes.</summary>
        public const string CertificateBannerTooLarge = "Banner Image Must Be 1 MB Or Smaller.";

        /// <summary>Report Settings validation: the banner is not a PNG or JPEG image by its signature and extension.</summary>
        public const string CertificateBannerInvalidType = "Banner Image Must Be A PNG Or JPEG Image.";

        /// <summary>Business rule: the diocese already has the most banners allowed.</summary>
        public const string BannerLimitReached = "The Diocese Already Has The Maximum Of 10 Banner Images.";

        /// <summary>Import: no workbook was sent.</summary>
        public const string ImportFileRequired = "File Is Required.";

        /// <summary>Import: the workbook has no bytes.</summary>
        public const string ImportFileEmpty = "File Is Empty.";

        /// <summary>Import: the workbook is larger than 2 MB.</summary>
        public const string ImportFileTooLarge = "File Must Be At Most 2 MB.";

        /// <summary>Import: the file is not an .xlsx workbook.</summary>
        public const string ImportFileType = "File Must Be An Excel Workbook (.xlsx).";

        /// <summary>Import: the file is a zip package that Excel cannot open.</summary>
        public const string ImportFileInvalid = "File Is Not A Valid Excel Workbook.";

        /// <summary>Import: a heading of the first worksheet is not the template one (column letter, expected heading).</summary>
        public static readonly System.Text.CompositeFormat ImportHeadingWrong = System.Text.CompositeFormat.Parse("Heading Of Column {0} Must Be {1}.");

        /// <summary>Import: the workbook has more than 1,000 data rows.</summary>
        public const string ImportTooManyRows = "The File Has More Than 1,000 Rows.";

        /// <summary>Import: the workbook has no data row.</summary>
        public const string ImportNoRows = "The File Has No Data Rows.";

        /// <summary>Import: the validation found no error.</summary>
        public const string ImportValidated = "Data Validated Successfully.";

        /// <summary>Import: the validation found errors.</summary>
        public const string ImportValidatedWithErrors = "Data Validated With Errors.";

        /// <summary>Import: a commit was refused because the file has errors.</summary>
        public const string ImportHasErrors = "The File Has Errors. Nothing Was Imported.";

        /// <summary>Import: the rows were saved.</summary>
        public const string ImportSaved = "Imported Successfully.";

        /// <summary>Import: another user added data between the validation and the commit.</summary>
        public const string ImportConflict = "Some Data Was Added By Another User While Importing. Validate The File Again.";

        /// <summary>Import: closing note of a validation that lists only the first 200 errors.</summary>
        public const string ImportErrorsCapped = "Only The First 200 Errors Are Listed.";

        /// <summary>Import: a date cell is not a date in the format yyyy-MM-dd.</summary>
        public const string ImportDateInvalid = "Date Must Be A Valid Date In The Format yyyy-MM-dd.";

        /// <summary>Import: the mobile number is not in the format (999) 999-9999.</summary>
        public const string ImportMobileInvalid = "Mobile Number Must Be In The Format (999) 999-9999.";

        /// <summary>Import: the id is used by an earlier row of the file (row number).</summary>
        public static readonly System.Text.CompositeFormat ImportCodeRepeated = System.Text.CompositeFormat.Parse("Id Is Already Used In Row {0} Of This File.");

        /// <summary>Import: the name is used by an earlier row of the file (row number).</summary>
        public static readonly System.Text.CompositeFormat ImportNameRepeated = System.Text.CompositeFormat.Parse("Name Is Already Used In Row {0} Of This File.");

        /// <summary>Import: the e-mail is used by an earlier row of the file (row number).</summary>
        public static readonly System.Text.CompositeFormat ImportEmailRepeated = System.Text.CompositeFormat.Parse("Email Is Already Used In Row {0} Of This File.");

        /// <summary>Import: the vicar is not one of the pastors of the Vicar General List worksheet.</summary>
        public const string ImportVicarUnknown = "Vicar General Must Be A Pastor Of The Vicar General List Worksheet.";

        /// <summary>Import Parish: the vicariate is not one of the Vicariate List worksheet.</summary>
        public const string ImportParishVicariateUnknown = "Deanery Must Be One Of The Deanery List Worksheet.";

        /// <summary>Import Parish: the pastor is not one of the Pastor List worksheet.</summary>
        public const string ImportParishPastorUnknown = "Pastor Must Be One Of The Pastor List Worksheet.";

        /// <summary>Import Parish: the pastor of the row is not an active pastor of the diocese who has no parish.</summary>
        public const string ImportParishPastorInvalid = "The Selected Pastor Is Not An Active Pastor Of This Diocese Without A Parish.";

        /// <summary>Import Parish: the country is not one of the Country List worksheet.</summary>
        public const string ImportParishCountryUnknown = "Country Must Be One Of The Country List Worksheet.";

        /// <summary>Import Parish: the state is not a state of the country of the row (State List worksheet).</summary>
        public const string ImportParishStateUnknown = "State Must Be A State Of The Selected Country In The State List Worksheet.";

        /// <summary>Import Parish: the pastor is used by an earlier row of the file (row number).</summary>
        public static readonly System.Text.CompositeFormat ImportPastorRepeated = System.Text.CompositeFormat.Parse("Pastor Is Already Used In Row {0} Of This File.");

        /// <summary>Import Parish: the administrator e-mail is used by an earlier row of the file (row number).</summary>
        public static readonly System.Text.CompositeFormat ImportAdminEmailRepeated = System.Text.CompositeFormat.Parse("Administrator Email Is Already Used In Row {0} Of This File.");

        /// <summary>A person with the same login e-mail exists among the accounts.</summary>
        public const string PriestLoginEmailExists = "Login Email Already Exists.";

        /// <summary>A person of the diocese has the same contact e-mail.</summary>
        public const string PriestContactEmailExists = "Contact Email Already Exists.";

        /// <summary>The diocese already has a live Bishop.</summary>
        public const string PriestBishopExists = "A Bishop Already Exists In This Diocese.";

        /// <summary>The role is not Bishop, Pastor, Associate Pastor or Assistant Pastor.</summary>
        public const string PriestRoleInvalid = "Role Is Not Valid.";

        /// <summary>The parish or the mission parish does not belong to the diocese.</summary>
        public const string PriestParishInvalid = "Parish Or Cluster Is Not Valid.";

        /// <summary>A state is not a state of its country.</summary>
        public const string PriestStateCountryMismatch = "State Does Not Belong To The Selected Country.";

        /// <summary>An education row names an unknown level or a program of another level.</summary>
        public const string PriestEducationInvalid = "An Education Row Is Not Valid.";

        /// <summary>A formation row names an unknown stage or ends before it starts.</summary>
        public const string PriestFormationInvalid = "A Formation Row Is Not Valid.";

        /// <summary>Neither e-mail was given.</summary>
        public const string PriestEmailMissing = "A Login Email Or A Contact Email Is Required.";

        /// <summary>Sign-in access needs a password.</summary>
        public const string PriestPasswordNeeded = "A Password Is Required For Sign-In Access.";

        /// <summary>The person is the pastor or clergy of a parish or the vicar of a vicariate.</summary>
        public const string PriestReferred = "This Person Is Assigned To A Parish Or A Deanery And Cannot Be Deleted.";

        /// <summary>The pastor id is missing.</summary>
        public const string PriestIdRequired = "Pastor Is Required.";

        /// <summary>First name required.</summary>
        public const string PriestFirstNameRequired = "First Name Is Required.";

        /// <summary>First name too long.</summary>
        public const string PriestFirstNameTooLong = "First Name Is Too Long.";

        /// <summary>Last name required.</summary>
        public const string PriestLastNameRequired = "Last Name Is Required.";

        /// <summary>Last name too long.</summary>
        public const string PriestLastNameTooLong = "Last Name Is Too Long.";

        /// <summary>Middle name too long.</summary>
        public const string PriestMiddleNameTooLong = "Middle Name Is Too Long.";

        /// <summary>Birth date required.</summary>
        public const string PriestBirthDateRequired = "Date Of Birth Is Required.";

        /// <summary>Birth date in the future.</summary>
        public const string PriestBirthDateInFuture = "Date Of Birth Cannot Be In The Future.";

        /// <summary>Blood group required.</summary>
        public const string PriestBloodGroupRequired = "Blood Group Is Required.";

        /// <summary>Designation required.</summary>
        public const string PriestDesignationRequired = "Designation Is Required.";

        /// <summary>Role required.</summary>
        public const string PriestRoleRequired = "Role Is Required.";

        /// <summary>Consecrators too long.</summary>
        public const string PriestConsecratorsTooLong = "Consecrators Is Too Long.";

        /// <summary>Address line 2 too long.</summary>
        public const string PriestAddressLine2TooLong = "Address Line 2 Is Too Long.";

        /// <summary>Address line 1 too long.</summary>
        public const string PriestAddressLine1TooLong = "Address Line 1 Is Too Long.";

        /// <summary>City too long.</summary>
        public const string PriestCityTooLong = "City Is Too Long.";

        /// <summary>Login e-mail required when access is on.</summary>
        public const string PriestLoginEmailRequired = "User Name Is Required For Sign-In Access.";

        /// <summary>Password too long.</summary>
        public const string PriestPasswordTooLong = "Password Is Too Long.";

        /// <summary>Mailing line 1 required.</summary>
        public const string PriestMailingAddressLine1Required = "Mailing Address Line 1 Is Required.";

        /// <summary>Mailing city required.</summary>
        public const string PriestMailingCityRequired = "Mailing City Is Required.";

        /// <summary>Mailing state required.</summary>
        public const string PriestMailingStateRequired = "Mailing State Is Required.";

        /// <summary>Mailing zip required.</summary>
        public const string PriestMailingZipCodeRequired = "Mailing Zip Code Is Required.";

        /// <summary>Mailing country required.</summary>
        public const string PriestMailingCountryRequired = "Mailing Country Is Required.";

        /// <summary>A sacrament date is in the future.</summary>
        public const string PriestSacramentDateInFuture = "A Sacrament Date Cannot Be In The Future.";

        /// <summary>The sacrament dates are out of order.</summary>
        public const string PriestSacramentDateOrder = "Sacrament Dates Must Follow The Order Baptism, Eucharist, Confirmation, Ordination.";

        /// <summary>A sacrament text is too long.</summary>
        public const string PriestSacramentTextTooLong = "A Sacrament Text Is Too Long.";

        /// <summary>Education level required.</summary>
        public const string PriestEducationLevelRequired = "Education Level Is Required.";

        /// <summary>Program required.</summary>
        public const string PriestEducationProgramRequired = "Program Is Required For This Education Level.";

        /// <summary>Institution required.</summary>
        public const string PriestEducationInstitutionRequired = "Institution Is Required.";

        /// <summary>Institution too long.</summary>
        public const string PriestInstitutionTooLong = "Institution Is Too Long.";

        /// <summary>Year of passing out of range.</summary>
        public const string PriestEducationYearInvalid = "Year Of Passing Must Be Between 1900 And This Year.";

        /// <summary>Stage required.</summary>
        public const string PriestFormationStageRequired = "Formation Stage Is Required.";

        /// <summary>Head required.</summary>
        public const string PriestFormationHeadRequired = "Head Of Institution Is Required.";

        /// <summary>Head too long.</summary>
        public const string PriestFormationHeadTooLong = "Head Of Institution Is Too Long.";

        /// <summary>Date from required.</summary>
        public const string PriestFormationDateFromRequired = "Date From Is Required.";

        /// <summary>Date to required.</summary>
        public const string PriestFormationDateToRequired = "Date To Is Required.";

        /// <summary>Dates out of order.</summary>
        public const string PriestFormationDatesOrder = "Date To Must Be On Or After Date From.";

        /// <summary>Formation dates in the future.</summary>
        public const string PriestFormationDateInFuture = "Formation Dates Cannot Be In The Future.";

        /// <summary>Place too long.</summary>
        public const string PriestFormationPlaceTooLong = "Place Is Too Long.";

        /// <summary>Image too large.</summary>
        public const string PriestImageTooLarge = "A Photo Or Signature Image Must Be 1 MB Or Smaller.";

        /// <summary>A transfer was saved.</summary>
        public const string TransferSucceeded = "Transferred Successfully.";

        /// <summary>A transfer held no change: every person already serves the chosen parish in the chosen role.</summary>
        public const string TransferNoChanges = "No Changes To Save.";

        /// <summary>Transfer refused: a person is not an active pastor, associate pastor or assistant pastor of the diocese (placeholder: the person id).</summary>
        public static readonly System.Text.CompositeFormat TransferPersonInvalid = System.Text.CompositeFormat.Parse("Person {0} Is Not An Active Pastor, Associate Pastor Or Assistant Pastor Of This Diocese.");

        /// <summary>Transfer refused: a person appears more than once (placeholder: the person id).</summary>
        public static readonly System.Text.CompositeFormat TransferPersonRepeated = System.Text.CompositeFormat.Parse("Person {0} Appears More Than Once In The Transfer.");

        /// <summary>Transfer refused: a target role is not Pastor, Associate Pastor or Assistant Pastor.</summary>
        public const string TransferRoleInvalid = "The Role Must Be Pastor, Associate Pastor Or Assistant Pastor.";

        /// <summary>Transfer refused: a target parish is not a parish of the diocese.</summary>
        public const string TransferParishInvalid = "The Parish To Transfer To Is Not Valid.";

        /// <summary>Transfer refused: a target cluster is not a live cluster of the diocese (script 851, code -9), or its id is not positive.</summary>
        public const string TransferClusterInvalid = "The Cluster To Transfer To Is Not Valid.";

        /// <summary>Transfer refused: two parish priests were sent to the same parish.</summary>
        public const string TransferPastorConflict = "Only One Parish Priest Can Be Assigned To A Parish.";

        /// <summary>Transfer refused: the request holds no move.</summary>
        public const string TransferNoMoves = "Select At Least One Pastor To Transfer.";

        /// <summary>Transfer not saved: another change collided with it.</summary>
        public const string TransferCollided = "The Pastors Were Changed By Another User. Refresh And Try Again.";

        /// <summary>Validation: the transfer holds no move.</summary>
        public const string TransferMovesRequired = "Select At Least One Pastor To Transfer.";

        /// <summary>Validation: the transfer holds too many moves.</summary>
        public const string TransferTooManyMoves = "A Transfer Can Hold At Most 200 Pastors.";

        /// <summary>Validation: a move has no person.</summary>
        public const string TransferUserRequired = "Pastor Is Required.";

        /// <summary>Validation: a move has no target parish.</summary>
        public const string TransferParishRequired = "Transfer To Parish Is Required.";

        /// <summary>Validation: a person is in the transfer twice.</summary>
        public const string TransferPersonDuplicate = "A Pastor Can Be Transferred Only Once.";

        /// <summary>Validation: the Type filter of the transfer list is neither Parish (1) nor Cluster Parish (2) (script 857).</summary>
        public const string TransferTypeInvalid = "Type Is Not Valid.";

        /// <summary>A staff member with the same login e-mail exists among the accounts.</summary>
        public const string StaffLoginEmailExists = "Login Email Already Exists.";

        /// <summary>The staff code is already used in the diocese.</summary>
        public const string StaffCodeExists = "Staff Id Already Exists.";

        /// <summary>The contact e-mail is used by another person of the diocese.</summary>
        public const string StaffContactEmailExists = "Contact Email Already Exists.";

        /// <summary>A password is required for a new staff member.</summary>
        public const string StaffPasswordNeeded = "Password Is Required.";

        /// <summary>No login e-mail was sent.</summary>
        public const string StaffLoginMissing = "User Name Is Required.";

        /// <summary>The state does not belong to the country.</summary>
        public const string StaffStateCountryMismatch = "State Does Not Belong To The Selected Country.";

        /// <summary>A role is not offered to staff.</summary>
        public const string StaffRoleInvalid = "A Selected Role Cannot Be Given To Staff.";

        /// <summary>The parish or the mission parish is not valid.</summary>
        public const string StaffParishInvalid = "Parish Or Cluster Is Not Valid.";

        /// <summary>The staff code is required.</summary>
        public const string StaffCodeRequired = "Id Is Required.";

        /// <summary>The caller tried to lock, disable or delete their own account.</summary>
        public const string StaffOwnAccount = "You Cannot Lock, Disable Or Delete Your Own Account.";

        /// <summary>The staff id is missing.</summary>
        public const string StaffIdRequired = "Staff Member Is Required.";

        /// <summary>Validation: the staff code is too long.</summary>
        public const string StaffCodeTooLong = "Id Is Too Long.";

        /// <summary>Validation: first name required.</summary>
        public const string StaffFirstNameRequired = "First Name Is Required.";

        /// <summary>Validation: first name too long.</summary>
        public const string StaffFirstNameTooLong = "First Name Is Too Long.";

        /// <summary>Validation: last name required.</summary>
        public const string StaffLastNameRequired = "Last Name Is Required.";

        /// <summary>Validation: last name too long.</summary>
        public const string StaffLastNameTooLong = "Last Name Is Too Long.";

        /// <summary>Validation: middle name too long.</summary>
        public const string StaffMiddleNameTooLong = "Middle Name Is Too Long.";

        /// <summary>Validation: gender required.</summary>
        public const string StaffGenderRequired = "Gender Is Required.";

        /// <summary>Validation: birth date in the future.</summary>
        public const string StaffBirthDateInFuture = "Date Of Birth Cannot Be In The Future.";

        /// <summary>Validation: blood group required.</summary>
        public const string StaffBloodGroupRequired = "Blood Group Is Required.";

        /// <summary>Validation: address line 1 too long.</summary>
        public const string StaffAddressLine1TooLong = "Address Line 1 Is Too Long.";

        /// <summary>Validation: address line 2 too long.</summary>
        public const string StaffAddressLine2TooLong = "Address Line 2 Is Too Long.";

        /// <summary>Validation: city too long.</summary>
        public const string StaffCityTooLong = "City Is Too Long.";

        /// <summary>Validation: mailing address line 1 required.</summary>
        public const string StaffMailingAddressLine1Required = "Mailing Address Line 1 Is Required.";

        /// <summary>Validation: mailing city required.</summary>
        public const string StaffMailingCityRequired = "Mailing City Is Required.";

        /// <summary>Validation: mailing state required.</summary>
        public const string StaffMailingStateRequired = "Mailing State Is Required.";

        /// <summary>Validation: mailing zip required.</summary>
        public const string StaffMailingZipCodeRequired = "Mailing Zip Code Is Required.";

        /// <summary>Validation: mailing country required.</summary>
        public const string StaffMailingCountryRequired = "Mailing Country Is Required.";

        /// <summary>Validation: login e-mail required.</summary>
        public const string StaffLoginEmailRequired = "User Name Is Required.";

        /// <summary>Validation: at least one role.</summary>
        public const string StaffRolesRequired = "At Least One Role Is Required.";

        /// <summary>Validation: too many roles.</summary>
        public const string StaffTooManyRoles = "A Staff Member Can Have At Most 20 Roles.";

        /// <summary>Validation: a role id is not valid, or the Admin role was sent.</summary>
        public const string StaffRoleIdInvalid = "A Selected Role Is Not Valid.";

        /// <summary>Validation: the same role twice.</summary>
        public const string StaffRoleDuplicate = "A Role Can Be Selected Only Once.";

        /// <summary>Validation: primary role required.</summary>
        public const string StaffPrimaryRoleRequired = "Primary Role Is Required.";

        /// <summary>Validation: the primary role is not among the selected roles.</summary>
        public const string StaffPrimaryRoleNotSelected = "The Primary Role Must Be One Of The Selected Roles.";

        /// <summary>Validation: the photo is larger than 1 MB.</summary>
        public const string StaffImageTooLarge = "A Photo Must Be 1 MB Or Smaller.";

        /// <summary>Import Staff: the gender cell is neither Male nor Female.</summary>
        public const string ImportStaffGenderInvalid = "Gender Must Be Male Or Female.";

        /// <summary>Import Staff: the role is not one of the Role List worksheet.</summary>
        public const string ImportStaffRoleUnknown = "Role Must Be One Of The Role List Worksheet.";

        /// <summary>Import Staff: the blood group is not one of the Blood Group List worksheet.</summary>
        public const string ImportStaffBloodGroupUnknown = "Blood Group Must Be One Of The Blood Group List Worksheet.";

        /// <summary>Import Staff: the parish is not one of the Parish List worksheet.</summary>
        public const string ImportStaffParishUnknown = "Parish Must Be One Of The Parish List Worksheet.";

        /// <summary>Import Staff: the mission parish is not one of the Mission Parish List worksheet or does not belong to the parish.</summary>
        public const string ImportStaffMissionParishUnknown = "Cluster Must Be One Of The Cluster List Worksheet And Belong To The Parish.";

        /// <summary>Import Staff: the user name is used by an earlier row of the file (row number).</summary>
        public static readonly System.Text.CompositeFormat ImportLoginEmailRepeated = System.Text.CompositeFormat.Parse("User Name Is Already Used In Row {0} Of This File.");

        // ---- Ministry bodies (council, commissions, communities, associations) and the association process ----

        /// <summary>The name of a body is empty.</summary>
        public const string MinistryNameRequired = "Name Is Required.";

        /// <summary>The name of a body is longer than the column.</summary>
        public const string MinistryNameTooLong = "Name Must Be At Most 100 Characters.";

        /// <summary>The establishment date is missing.</summary>
        public const string MinistryEstablishedRequired = "Establishment Date Is Required.";

        /// <summary>The establishment date is in the future.</summary>
        public const string MinistryEstablishedInFuture = "Establishment Date Cannot Be In The Future.";

        /// <summary>The vision is longer than the column.</summary>
        public const string MinistryVisionTooLong = "Vision Must Be At Most 500 Characters.";

        /// <summary>The mission is longer than the column.</summary>
        public const string MinistryMissionTooLong = "Mission Must Be At Most 500 Characters.";

        /// <summary>The description is longer than the column.</summary>
        public const string MinistryDescriptionTooLong = "Description Must Be At Most 500 Characters.";

        /// <summary>The identifier of a body is missing.</summary>
        public const string MinistryIdRequired = "Id Is Required.";

        /// <summary>A save carries more members than allowed.</summary>
        public const string MinistryMembersTooMany = "A Save May Carry At Most 200 Members.";

        /// <summary>A member has no person.</summary>
        public const string MinistryMemberPersonRequired = "Member Is Required.";

        /// <summary>A member has no role.</summary>
        public const string MinistryMemberRoleRequired = "Member Role Is Required.";

        /// <summary>A member has no date of joining.</summary>
        public const string MinistryMemberJoinedRequired = "Date Of Joining Is Required.";

        /// <summary>The date of joining is in the future.</summary>
        public const string MinistryMemberJoinedInFuture = "Date Of Joining Cannot Be In The Future.";

        /// <summary>The date of joining is before the establishment date.</summary>
        public const string MinistryMemberJoinedBeforeEstablishedForm = "Date Of Joining Cannot Be Before The Establishment Date.";

        /// <summary>The date of exit is in the future.</summary>
        public const string MinistryMemberExitInFuture = "Date Of Exit Cannot Be In The Future.";

        /// <summary>The date of exit is before the date of joining.</summary>
        public const string MinistryMemberExitBeforeJoiningForm = "Date Of Exit Cannot Be Before The Date Of Joining.";

        /// <summary>The member status is not 1, 2 or 3.</summary>
        public const string MinistryMemberStatusInvalid = "Member Status Must Be Active, Inactive Or Exit.";

        /// <summary>The Exit status and the date of exit do not go together.</summary>
        public const string MinistryMemberExitMismatch = "A Date Of Exit Is Required With The Exit Status, And Only Then.";

        /// <summary>The same person holds the same role twice in one list.</summary>
        public const string MinistryMemberDuplicateForm = "The Same Person Cannot Hold The Same Role Twice.";

        /// <summary>The number of people asked for is outside the limits.</summary>
        public const string MinistryPersonRowsInvalid = "Rows Must Be Between 1 And 50.";

        /// <summary>The name of a body exists for the kind in the diocese (placeholder: the kind, for example Council).</summary>
        public static readonly System.Text.CompositeFormat MinistryNameExists = System.Text.CompositeFormat.Parse("{0} Name Already Exists.");

        /// <summary>A member is not an active person of the diocese, or belongs to a group the association refuses (placeholder: the position in the list).</summary>
        public static readonly System.Text.CompositeFormat MinistryMemberPersonInvalid = System.Text.CompositeFormat.Parse("Member {0} Is Not An Active Person Of This Diocese Or Is Not Allowed Here.");

        /// <summary>A member has an invalid role (placeholder: the position in the list).</summary>
        public static readonly System.Text.CompositeFormat MinistryMemberRoleInvalid = System.Text.CompositeFormat.Parse("Member {0} Has An Invalid Role.");

        /// <summary>A member joined before the establishment date (placeholder: the position in the list).</summary>
        public static readonly System.Text.CompositeFormat MinistryMemberJoinedBeforeEstablished = System.Text.CompositeFormat.Parse("Member {0}: Date Of Joining Is Before The Establishment Date.");

        /// <summary>A member exits before joining (placeholder: the position in the list).</summary>
        public static readonly System.Text.CompositeFormat MinistryMemberExitBeforeJoining = System.Text.CompositeFormat.Parse("Member {0}: Date Of Exit Is Before The Date Of Joining.");

        /// <summary>A member has an exit date without the Exit status or the reverse (placeholder: the position in the list).</summary>
        public static readonly System.Text.CompositeFormat MinistryMemberExitInvalid = System.Text.CompositeFormat.Parse("Member {0}: The Exit Status And The Date Of Exit Do Not Match.");

        /// <summary>A member repeats a person and role of the list (placeholder: the position in the list).</summary>
        public static readonly System.Text.CompositeFormat MinistryMemberRepeated = System.Text.CompositeFormat.Parse("Member {0} Repeats A Person And Role Already In This List.");

        /// <summary>A member row does not belong to the body.</summary>
        public const string MinistryMemberNotOfBody = "A Member Does Not Belong To This Record.";

        /// <summary>A parallel change collided with the save.</summary>
        public const string MinistryCollided = "The Record Was Changed By Someone Else. Reload And Try Again.";

        /// <summary>The body is inactive.</summary>
        public const string MinistryBodyInactive = "The Record Is Inactive.";

        /// <summary>The association of a process is missing.</summary>
        public const string ProcessAssociationRequired = "Association Is Required.";

        /// <summary>The identifier of a process is missing.</summary>
        public const string ProcessIdRequired = "Process Id Is Required.";

        /// <summary>The title of a process is empty.</summary>
        public const string ProcessTitleRequired = "Title Is Required.";

        /// <summary>The title of a process is longer than the column.</summary>
        public const string ProcessTitleTooLong = "Title Must Be At Most 150 Characters.";

        /// <summary>The description of a process is empty.</summary>
        public const string ProcessDescriptionRequired = "Description Is Required.";

        /// <summary>The description of a process is longer than the column.</summary>
        public const string ProcessDescriptionTooLong = "Description Must Be At Most 4000 Characters.";

        /// <summary>The title of a process exists in the association.</summary>
        public const string ProcessTitleExists = "Process Title Already Exists.";

        /// <summary>The active process cannot be deleted.</summary>
        public const string ProcessActiveCannotDelete = "The Active Process Cannot Be Deleted.";

        /// <summary>A process was activated.</summary>
        public const string ProcessActivated = "Activated Successfully.";

        /// <summary>A process was deactivated.</summary>
        public const string ProcessDeactivated = "Deactivated Successfully.";

        /// <summary>A program with the same name exists in the diocese.</summary>
        public const string ProgramNameExists = "Program Name Already Exists.";

        /// <summary>The program still has live activities.</summary>
        public const string ProgramHasActivities = "This Program Has Activities And Cannot Be Deleted.";

        /// <summary>The program name is missing.</summary>
        public const string ProgramNameRequired = "Program Name Is Required.";

        /// <summary>The program name is longer than the column.</summary>
        public const string ProgramNameTooLong = "Program Name Is Too Long.";

        /// <summary>The establishment date is missing.</summary>
        public const string ProgramEstablishedRequired = "Establishment Date Is Required.";

        /// <summary>The establishment date is after today.</summary>
        public const string ProgramEstablishedInFuture = "Establishment Date Cannot Be In The Future.";

        /// <summary>The status is not Pending, In Progress or Completed.</summary>
        public const string ProgramStatusInvalid = "Status Is Invalid.";

        /// <summary>The vision is longer than the column.</summary>
        public const string ProgramVisionTooLong = "Vision Is Too Long.";

        /// <summary>The mission is longer than the column.</summary>
        public const string ProgramMissionTooLong = "Mission Is Too Long.";

        /// <summary>The description is longer than the column.</summary>
        public const string ProgramDescriptionTooLong = "Description Is Too Long.";

        /// <summary>The program identifier is missing.</summary>
        public const string ProgramIdRequired = "Program Is Required.";

        /// <summary>The owner already has an activity with the same title on the same day.</summary>
        public const string ActivityTitleExists = "Activity Title Already Exists On That Day.";

        /// <summary>The ministry that owns the activity is inactive.</summary>
        public const string ActivityOwnerInactive = "The Activities Of An Inactive Body Cannot Be Changed.";

        /// <summary>The start is before the owner was established.</summary>
        public const string ActivityStartBeforeEstablished = "Activity Cannot Start Before The Establishment Date.";

        /// <summary>No organizer was given, or one was given twice.</summary>
        public const string ActivityNoOrganizer = "At Least One Person Must Head The Activity.";

        /// <summary>An organizer is not an active member (ministry) or an active person of the diocese (program).</summary>
        public const string ActivityOrganizerInvalid = "A Person Chosen To Head The Activity Is Not Allowed.";

        /// <summary>The activity title is missing.</summary>
        public const string ActivityTitleRequired = "Title Is Required.";

        /// <summary>The activity title is longer than the column.</summary>
        public const string ActivityTitleTooLong = "Title Is Too Long.";

        /// <summary>The start of the activity is missing.</summary>
        public const string ActivityStartRequired = "Date And Start Time Are Required.";

        /// <summary>The activity status is not one of the six.</summary>
        public const string ActivityStatusInvalid = "Status Is Invalid.";

        /// <summary>The objective is longer than the column.</summary>
        public const string ActivityObjectiveTooLong = "Objective Is Too Long.";

        /// <summary>The results text is longer than the column.</summary>
        public const string ActivityResultsTooLong = "Results Achieved Is Too Long.";

        /// <summary>The sponsor is longer than the column.</summary>
        public const string ActivitySponsorTooLong = "Sponsored By Is Too Long.";

        /// <summary>A participant count is out of range.</summary>
        public const string ActivityParticipantsInvalid = "Participants Must Be Between 0 And 9,999.";

        /// <summary>The expenses amount is out of range.</summary>
        public const string ActivityExpensesInvalid = "Expenses Must Be Between 0 And 9,999,999.99.";

        /// <summary>No organizer was given.</summary>
        public const string ActivityOrganizersRequired = "Headed By Is Required.";

        /// <summary>More organizers than allowed.</summary>
        public const string ActivityOrganizersTooMany = "Too Many People Head This Activity.";

        /// <summary>An organizer identifier is not positive, or repeated.</summary>
        public const string ActivityOrganizerIdInvalid = "A Person Chosen To Head The Activity Is Not Valid.";

        /// <summary>The owner identifier is missing.</summary>
        public const string ActivityOwnerRequired = "The Body Or Program Is Required.";

        /// <summary>The activity identifier is missing.</summary>
        public const string ActivityIdRequired = "Activity Is Required.";

        /// <summary>The requested number of people is out of range.</summary>
        public const string ActivityPersonRowsInvalid = "The Number Of Rows Must Be Between 1 And 50.";

        /// <summary>The ministry already has a meeting with the same name.</summary>
        public const string MeetingNameExists = "Meeting Name Already Exists In This Body.";

        /// <summary>The ministry that owns the meeting is inactive.</summary>
        public const string MeetingMinistryInactive = "The Minutes Of An Inactive Body Cannot Be Changed.";

        /// <summary>The start is before the ministry was established.</summary>
        public const string MeetingStartBeforeEstablished = "Meeting Cannot Start Before The Establishment Date.";

        /// <summary>The end is not after the start.</summary>
        public const string MeetingEndNotAfterStart = "End Date And Time Must Be After The Start.";

        /// <summary>An action item names someone who is not an active member.</summary>
        public const string MeetingResponsibleInvalid = "A Responsible Person Must Be An Active Member Of The Body.";

        /// <summary>An action item deadline is before the meeting day.</summary>
        public const string MeetingDeadlineBeforeMeeting = "Every Deadline Must Be On Or After The Meeting Day.";

        /// <summary>The meeting already has the most attachments allowed.</summary>
        public const string MeetingAttachmentLimit = "A Meeting Can Have At Most 5 Attachments.";

        /// <summary>The meeting name is missing.</summary>
        public const string MeetingNameRequired = "Meeting Name Is Required.";

        /// <summary>The meeting name is longer than the column.</summary>
        public const string MeetingNameTooLong = "Meeting Name Is Too Long.";

        /// <summary>The venue is longer than the column.</summary>
        public const string MeetingVenueTooLong = "Venue Is Too Long.";

        /// <summary>The attendee count is out of range.</summary>
        public const string MeetingAttendeesInvalid = "Attendees Must Be Between 0 And 9,999.";

        /// <summary>The start of the meeting is missing.</summary>
        public const string MeetingStartRequired = "Start Date And Time Are Required.";

        /// <summary>The end of the meeting is missing.</summary>
        public const string MeetingEndRequired = "End Date And Time Are Required.";

        /// <summary>A long text is longer than the column.</summary>
        public const string MeetingTextTooLong = "Agenda, Proceedings And Remarks Must Be At Most 4,000 Characters.";

        /// <summary>An action item has no text.</summary>
        public const string MeetingActionItemRequired = "Action Item Text Is Required.";

        /// <summary>An action item text is longer than the column.</summary>
        public const string MeetingActionItemTooLong = "Action Item Is Too Long.";

        /// <summary>More action items than allowed.</summary>
        public const string MeetingActionItemsTooMany = "Too Many Action Items.";

        /// <summary>An action item has no responsible person.</summary>
        public const string MeetingResponsibleRequired = "Responsible Person Is Required For Every Action Item.";

        /// <summary>An action item has no deadline.</summary>
        public const string MeetingDeadlineRequired = "Deadline Is Required For Every Action Item.";

        /// <summary>The meeting identifier is missing.</summary>
        public const string MeetingIdRequired = "Meeting Is Required.";

        /// <summary>The attachment identifier is missing.</summary>
        public const string MeetingAttachmentIdRequired = "Attachment Is Required.";

        /// <summary>The upload has no file, or an empty one.</summary>
        public const string MeetingFileRequired = "A File Is Required.";

        /// <summary>The file is not a PDF by extension and signature.</summary>
        public const string MeetingFileNotPdf = "Only PDF Files Are Accepted.";

        /// <summary>The file is larger than the attachment limit.</summary>
        public const string MeetingFileTooLarge = "The File Must Be Smaller Than 3 MB.";

        /// <summary>The client file name is longer than the column.</summary>
        public const string MeetingFileNameTooLong = "The File Name Is Too Long.";

        /// <summary>The ministry identifier is missing.</summary>
        public const string MeetingOwnerRequired = "The Body Is Required.";

        /// <summary>The group identifier is missing.</summary>
        public const string GroupIdRequired = "Group Is Required.";

        /// <summary>The ministry still has live activities or minutes.</summary>
        public const string MinistryHasActivityOrMinutes = "This Body Has Activities Or Minutes Of Meeting And Cannot Be Deleted.";

        /// <summary>The start of the meeting is after now.</summary>
        public const string MeetingStartInFuture = "Start Date And Time Cannot Be In The Future.";

        /// <summary>The end of the meeting is after now.</summary>
        public const string MeetingEndInFuture = "End Date And Time Cannot Be In The Future.";

        /// <summary>User Rights: a feature is missing.</summary>
        public const string RightFeatureRequired = "Feature Is Required.";

        /// <summary>User Rights: an access right is not Deny, Read/Write or Read Only.</summary>
        public const string RightAccessInvalid = "Access Right Must Be Deny, Read/Write Or Read Only.";

        /// <summary>User Rights: the save carries no right.</summary>
        public const string RightsRequired = "At Least One Right Is Required.";

        /// <summary>User Rights: the save carries more rights than UserRightLimits.MaxRights.</summary>
        public const string RightsTooMany = "A Save Can Carry At Most 200 Rights.";

        /// <summary>User Rights: a feature appears twice in one save.</summary>
        public const string RightsDuplicate = "A Feature Can Appear Only Once.";

        /// <summary>User Rights: an entry of the list is empty.</summary>
        public const string RightsItemMissing = "Every Right Needs A Feature And An Access Right.";

        /// <summary>User Rights: the role is not one the diocese can edit (unknown, deleted, of another diocese, or not an account role).</summary>
        public const string RightRoleInvalid = "The Selected Role Is Not Available In This Diocese.";

        /// <summary>User Rights: a feature does not exist, is inactive, or is a header or group.</summary>
        public const string RightFeatureInvalid = "One Or More Features Are Not Valid For The Diocese Menu.";

        /// <summary>User Rights: the save would take away the signed-in user's own access to User Rights.</summary>
        public const string RightOwnAccess = "You Cannot Remove Your Own Access To User Rights.";

        /// <summary>User Rights: the save would lower the Admin role below Read/Write on User Rights.</summary>
        public const string RightAdminFloor = "The Admin Role Must Keep Read/Write Access To User Rights.";

        /// <summary>User Rights: the role is a system role (added in the Acutis system for every diocese), so its rights cannot be changed here.</summary>
        public const string RightSystemRole = "A System Role Is Common To Every Diocese And Can Only Be Changed In The Acutis Portal.";

        /// <summary>Data Acquisition: the list is not one of the five lists.</summary>
        public const string SupportDataNodeInvalid = "Support Data Type Is Invalid.";

        /// <summary>Data Acquisition: the row identifier is missing.</summary>
        public const string SupportDataIdRequired = "Id Is Required.";

        /// <summary>Data Acquisition: the name is missing.</summary>
        public const string SupportDataNameRequired = "Name Is Required.";

        /// <summary>Data Acquisition: the name is longer than a role name.</summary>
        public const string SupportDataNameTooLong = "Name Is Too Long.";

        /// <summary>Data Acquisition: a role with the name exists among the diocese's roles or the global roles.</summary>
        public const string SupportDataNameExists = "A Role With This Name Already Exists.";

        /// <summary>Data Acquisition: the list is a global lookup shared by every diocese and cannot be changed here.</summary>
        public const string SupportDataReadOnly = "This List Is Shared By Every Diocese And Is Read Only.";

        /// <summary>Data Acquisition: a global (system) role cannot be renamed or deleted by a diocese.</summary>
        public const string SystemRoleReadOnly = "A System Role Is Read Only And Cannot Be Renamed Or Deleted.";

        /// <summary>Data Acquisition: the role is held by a live account and cannot be deleted.</summary>
        public const string RoleInUse = "This Role Is In Use And Cannot Be Deleted.";

        /// <summary>Data Acquisition: a news category with the name exists among the diocese's categories or the system categories.</summary>
        public const string NewsCategoryNameExists = "A News Category With This Name Already Exists.";

        /// <summary>Data Acquisition: a system news category cannot be renamed or deleted by a diocese.</summary>
        public const string SystemNewsCategoryReadOnly = "A System Category Is Read Only And Cannot Be Renamed Or Deleted.";

        /// <summary>Data Acquisition: the news category is used by a live news item and cannot be deleted.</summary>
        public const string NewsCategoryInUse = "This Category Is Used By A News Item And Cannot Be Deleted.";

        /// <summary>Data Acquisition: an event category with the name exists among the diocese's categories or the system categories.</summary>
        public const string EventCategoryNameExists = "An Event Category With This Name Already Exists.";

        /// <summary>Data Acquisition: the event category is used by a live event and cannot be deleted.</summary>
        public const string EventCategoryInUse = "This Category Is Used By An Event And Cannot Be Deleted.";

        /// <summary>Data Acquisition: a newsletter publication with the name exists among the diocese's publications or the system publications.</summary>
        public const string NewsletterPublicationNameExists = "A Newsletter Publication With This Name Already Exists.";

        /// <summary>Data Acquisition: the newsletter publication is used by a live newsletter and cannot be deleted.</summary>
        public const string NewsletterPublicationInUse = "This Publication Is Used By A Newsletter And Cannot Be Deleted.";

        /// <summary>Data Acquisition: a system publication (DioceseId NULL) cannot be renamed or deleted.</summary>
        public const string SystemNewsletterPublicationReadOnly = "A System Publication Is Read Only And Cannot Be Renamed Or Deleted.";

        /// <summary>Data Acquisition: a circular issuer with the name exists among the diocese's issuers or the system issuers.</summary>
        public const string CircularIssuerNameExists = "A Circular Issuer With This Name Already Exists.";

        /// <summary>Data Acquisition: the circular issuer is used by a live circular and cannot be deleted.</summary>
        public const string CircularIssuerInUse = "This Issuer Is Used By A Circular And Cannot Be Deleted.";

        /// <summary>Data Acquisition: a system issuer (DioceseId NULL) cannot be renamed or deleted.</summary>
        public const string SystemCircularIssuerReadOnly = "A System Issuer Is Read Only And Cannot Be Renamed Or Deleted.";

        /// <summary>Data Acquisition: a circular category with the name exists among the diocese's categories or the system categories.</summary>
        public const string CircularCategoryNameExists = "A Circular Category With This Name Already Exists.";

        /// <summary>Data Acquisition: the circular category is used by a live circular and cannot be deleted.</summary>
        public const string CircularCategoryInUse = "This Category Is Used By A Circular And Cannot Be Deleted.";

        /// <summary>My Profile: the country is not a known active country.</summary>
        public const string ProfileCountryInvalid = "The Selected Country Is Not Valid.";

        /// <summary>My Profile: the mailing address line 1 is missing.</summary>
        public const string ProfileMailingAddressLine1Required = "Mailing Address Line 1 Is Required.";

        /// <summary>My Profile: the mailing city is missing.</summary>
        public const string ProfileMailingCityRequired = "Mailing City Is Required.";

        /// <summary>My Profile: the mailing state is missing or not valid.</summary>
        public const string ProfileMailingStateRequired = "Mailing State Is Required.";

        /// <summary>My Profile: the mailing country is missing or not valid.</summary>
        public const string ProfileMailingCountryRequired = "Mailing Country Is Required.";

        /// <summary>My Profile: the mailing zip code is missing.</summary>
        public const string ProfileMailingZipCodeRequired = "Mailing Zip Code Is Required.";

        /// <summary>My Profile: the photo is larger than 1 MB.</summary>
        public const string ProfilePhotoTooLarge = "A Photo Must Be 1 MB Or Smaller.";

        /// <summary>Forgot password: the one answer to every request, whether or not the e-mail belongs to an account (so the answer never says which e-mails exist).</summary>
        public const string ForgotPasswordNeutral = "If The E-Mail Belongs To An Account, A Reset Link Has Been Sent.";

        /// <summary>Reset password: the one refusal for an unknown, used or expired token.</summary>
        public const string ResetLinkInvalid = "The Reset Link Is Invalid Or Has Expired.";

        /// <summary>Reset password: the new password was saved.</summary>
        public const string PasswordResetSuccessful = "Password Reset Successfully.";

        /// <summary>Reset password: the token is missing.</summary>
        public const string ResetTokenRequired = "Reset Token Is Required.";

        /// <summary>Reset password: the token is longer than any real token.</summary>
        public const string ResetTokenTooLong = "Reset Token Is Too Long.";

        /// <summary>Announcements: a live announcement of the diocese already has this title.</summary>
        public const string AnnouncementTitleExists = "An Announcement With This Title Already Exists.";

        /// <summary>Announcements: only the author can edit or delete an announcement.</summary>
        public const string AnnouncementNotAuthor = "Only The Author Can Edit Or Delete This Announcement.";

        /// <summary>Announcements: a selected audience is not one the diocese offers.</summary>
        public const string AnnouncementAudienceInvalid = "One Or More Selected Audiences Are Not Valid.";

        /// <summary>Announcements: the previous-announcements filter needs the right to change announcements.</summary>
        public const string AnnouncementRangeForbidden = "You Do Not Have Permission To View Previous Announcements.";

        /// <summary>Announcements: the title is missing.</summary>
        public const string AnnouncementTitleRequired = "Announcement Title Is Required.";

        /// <summary>Announcements: the title is longer than the column.</summary>
        public const string AnnouncementTitleTooLong = "Announcement Title Is Too Long.";

        /// <summary>
        /// Message when the announcement title carries HTML markup (the title is plain text).
        /// </summary>
        public const string AnnouncementTitleHasMarkup = "Announcement Title Cannot Contain HTML Tags.";

        /// <summary>
        /// Message when a new announcement would already be over (its last day, or its only day, is before today).
        /// </summary>
        public const string AnnouncementAlreadyExpired = "Date To Cannot Be In The Past.";

        /// <summary>Plain-text fields: a name (cluster, parish, vicariate, ministry, support data) carries HTML markup.</summary>
        public const string NameHasMarkup = "Name Cannot Contain HTML Tags.";

        /// <summary>Plain-text fields: a title (activity, association process, parish notification) carries HTML markup.</summary>
        public const string TitleHasMarkup = "Title Cannot Contain HTML Tags.";

        /// <summary>Plain-text fields: the diocese name carries HTML markup.</summary>
        public const string DioceseNameHasMarkup = "Diocese Name Cannot Contain HTML Tags.";

        /// <summary>Plain-text fields: the certificate template name carries HTML markup.</summary>
        public const string CertificateTemplateNameHasMarkup = "Template Name Cannot Contain HTML Tags.";

        /// <summary>Plain-text fields: the program name carries HTML markup.</summary>
        public const string ProgramNameHasMarkup = "Program Name Cannot Contain HTML Tags.";

        /// <summary>Plain-text fields: the meeting name carries HTML markup.</summary>
        public const string MeetingNameHasMarkup = "Meeting Name Cannot Contain HTML Tags.";

        /// <summary>Plain-text fields: the custom report name carries HTML markup.</summary>
        public const string CustomReportNameHasMarkup = "Report Name Cannot Contain HTML Tags.";

        /// <summary>Plain-text fields: a first name (priest, staff) carries HTML markup.</summary>
        public const string FirstNameHasMarkup = "First Name Cannot Contain HTML Tags.";

        /// <summary>Plain-text fields: a middle name (priest, staff) carries HTML markup.</summary>
        public const string MiddleNameHasMarkup = "Middle Name Cannot Contain HTML Tags.";

        /// <summary>Plain-text fields: a last name (priest, staff) carries HTML markup.</summary>
        public const string LastNameHasMarkup = "Last Name Cannot Contain HTML Tags.";

        /// <summary>Parish notifications: a new notification would already be over (its end date, or its start date when it has no end, is before today).</summary>
        public const string ParishNotificationAlreadyExpired = "End Date Cannot Be In The Past.";

        /// <summary>News, circulars, events and newsletters of the Diocese portal: a new item would already be expired (its expiry instant is not after now).</summary>
        public const string ExpiresAtInPast = "Expires At Cannot Be In The Past.";

        /// <summary>Announcements: the text is missing.</summary>
        public const string AnnouncementContentRequired = "Announcement Is Required.";

        /// <summary>Announcements: the text is longer than the limit.</summary>
        public const string AnnouncementContentTooLong = "Announcement Is Too Long.";

        /// <summary>Announcements: the text has more than 1,000 characters (the tags not counted).</summary>
        public const string AnnouncementContentTextTooLong = "Announcement Must Be 1,000 Characters Or Fewer.";

        /// <summary>Announcements: the first day is missing.</summary>
        public const string AnnouncementDateFromRequired = "Date From Is Required.";

        /// <summary>Announcements: the last day is before the first day.</summary>
        public const string AnnouncementDateToBeforeFrom = "Date To Cannot Be Before Date From.";

        /// <summary>Announcements: no audience was selected.</summary>
        public const string AnnouncementAudienceRequired = "Post To Is Required.";

        /// <summary>Announcements: more audiences than the limit.</summary>
        public const string AnnouncementAudienceTooMany = "Too Many Audiences Were Selected.";

        /// <summary>Announcements: an audience code is not a role or a special audience, or is listed twice.</summary>
        public const string AnnouncementAudienceCodeInvalid = "Every Audience Must Be A Valid Role Or Group, Once.";

        /// <summary>Announcements: the identifier is missing.</summary>
        public const string AnnouncementIdRequired = "Announcement Is Required.";

        /// <summary>Announcements: only one of the two range dates was sent.</summary>
        public const string AnnouncementRangeIncomplete = "Both From Date And To Date Are Required.";

        /// <summary>Announcements: the range ends before it starts.</summary>
        public const string AnnouncementRangeInverted = "To Date Cannot Be Before From Date.";

        /// <summary>Reports: only one of the two dates of the pastor transfer report was sent.</summary>
        public const string ReportRangeIncomplete = "Both From Date And To Date Are Required.";

        /// <summary>Reports: the range of the pastor transfer report ends before it starts.</summary>
        public const string ReportRangeInverted = "To Date Cannot Be Before From Date.";

        /// <summary>Reports: a parish or institute filter is not a valid identifier.</summary>
        public const string ReportFilterInvalid = "The Selected Filter Is Not Valid.";

        /// <summary>Congregation reports: the window of the assignments ending report is outside 1 to 365 days.</summary>
        public const string ReportDaysOutOfRange = "Days Must Be Between 1 And 365.";

        /// <summary>Custom reports: the name is missing.</summary>
        public const string CustomReportNameRequired = "Report Name Is Required.";

        /// <summary>Custom reports: the name is longer than the column.</summary>
        public const string CustomReportNameTooLong = "Report Name Is Too Long.";

        /// <summary>Custom reports: the description is longer than the column.</summary>
        public const string CustomReportDescriptionTooLong = "Report Description Is Too Long.";

        /// <summary>Custom reports: the report type is not one of the four the diocese offers.</summary>
        public const string CustomReportTypeInvalid = "Report Type Is Not Valid.";

        /// <summary>Custom reports: no column was chosen.</summary>
        public const string CustomReportColumnsRequired = "At Least One Column Is Required.";

        /// <summary>Custom reports: more columns than the limit were chosen.</summary>
        public const string CustomReportColumnsTooMany = "Too Many Columns Were Selected.";

        /// <summary>Custom reports: a column was chosen twice, or an id is not a number above zero.</summary>
        public const string CustomReportColumnsDuplicate = "Every Column Can Be Selected Once.";

        /// <summary>Custom reports: a chosen column is not an active column of the report type.</summary>
        public const string CustomReportColumnInvalid = "One Or More Selected Columns Are Not Valid For This Report Type.";

        /// <summary>Custom reports: a live report of the same type in the diocese already has this name.</summary>
        public const string CustomReportNameExists = "A Report With This Name Already Exists.";

        /// <summary>Custom reports: the identifier is missing.</summary>
        public const string CustomReportIdRequired = "Report Is Required.";

        /// <summary>Custom reports: a run asked for neither a saved report nor a type with columns, or for both.</summary>
        public const string CustomReportRunSelection = "Choose Either A Saved Report, Or A Report Type With Its Columns.";

        /// <summary>Bishop's message: the text is missing.</summary>
        public const string BishopMessageRequired = "Message Is Required.";

        /// <summary>Bishop's message: the text is longer than the limit.</summary>
        public const string BishopMessageTooLong = "Message Is Too Long.";

        /// <summary>Bishop's message: the text has more than 1,000 characters (the tags not counted).</summary>
        public const string BishopMessageTextTooLong = "Message Must Be 1,000 Characters Or Fewer.";

        /// <summary>Bishop's message history: the version number is missing or not positive.</summary>
        public const string BishopMessageVersionRequired = "Version Is Required.";

        /// <summary>Bishop's message history: the expected version is negative.</summary>
        public const string BishopMessageExpectedVersionInvalid = "Expected Version Is Invalid.";

        /// <summary>Bishop's message: the version the administrator saw is missing from a save.</summary>
        public const string BishopMessageExpectedVersionRequired = "Expected Version Is Required.";

        /// <summary>Bishop's message history: the browser time zone is not a known time zone.</summary>
        public const string BishopMessageHistoryTimeZoneInvalid = "Time Zone Is Invalid.";

        /// <summary>Diocese time zone: the zone is not one of the seven supported USA zones.</summary>
        public const string DioceseTimeZoneInvalid = "Time Zone Must Be One Of The Supported USA Time Zones.";

        /// <summary>Bishop's message history: the date range ends before it starts.</summary>
        public const string BishopMessageHistoryDateRange = "From Date Cannot Be After To Date.";

        /// <summary>Bishop's message history: the name filter is too long.</summary>
        public const string BishopMessageHistoryNameTooLong = "Updated By Is Too Long.";

        /// <summary>Bishop's message: another administrator saved a newer version.</summary>
        public const string BishopMessageConflict = "The Message Was Changed By Another Administrator. Reload The Page And Try Again.";

        /// <summary>Bishop's message restore: the chosen version is already the current message.</summary>
        public const string BishopMessageAlreadyCurrent = "This Version Is Already The Current Message.";

        /// <summary>Bishop's message restore: the version was restored.</summary>
        public const string BishopMessageRestored = "Restored Successfully.";

        /// <summary>Change summary of the first saved message.</summary>
        public const string BishopMessageCreatedSummary = "Initial Bishop's Message Created";

        /// <summary>Change summary of an edit: words added and words removed.</summary>
        public static readonly System.Text.CompositeFormat BishopMessageChangedSummary = System.Text.CompositeFormat.Parse("{0} Words Added, {1} Words Removed");

        /// <summary>Change summary of an edit that only changed formatting.</summary>
        public const string BishopMessageFormattingSummary = "Formatting Updated";

        /// <summary>Change summary of a restore: the version the text came from.</summary>
        public static readonly System.Text.CompositeFormat BishopMessageRestoredSummary = System.Text.CompositeFormat.Parse("Restored From Version {0}");

        /// <summary>Ministries page: the kind filter is not one of the four kinds.</summary>
        public const string MinistryKindInvalid = "Kind Must Be Association, Council, Commission Or Community.";

        /// <summary>Legacy school system: the endpoint is not one the portal may call, or not with this HTTP method.</summary>
        public const string LegacyEndpointNotAvailable = "This School System Function Is Not Available.";

        /// <summary>Legacy school system: the legacy controller name of a forwarded call is missing.</summary>
        public const string LegacyControllerRequired = "Legacy Controller Is Required.";

        /// <summary>Legacy school system: the legacy action name of a forwarded call is missing.</summary>
        public const string LegacyActionRequired = "Legacy Action Is Required.";

        /// <summary>Legacy school system: the signed-in user's diocese has no row in dbo.LegacyDioceseXref (or is closed).</summary>
        public const string LegacyDioceseNotLinked = "This Diocese Is Not Linked To The School System.";

        /// <summary>Legacy school system: the legacy API did not answer.</summary>
        public const string LegacyApiUnavailable = "The School System Is Not Available. Please Try Again Later.";

        /// <summary>Legacy school system: the signed-in account has no legacy login of its own and none could be created (owner decision O17).</summary>
        public const string LegacyUserNotLinked = "Your Account Could Not Be Linked To The School System. Please Try Again Later.";

        /// <summary>Parish notifications: the vicariate is not a live vicariate of the signed-in user's diocese.</summary>
        public const string ParishNotificationVicariateInvalid = "The Deanery Is Not One Of The Diocese's.";

        /// <summary>Parish notifications: a chosen parish is not a live parish of the signed-in user's diocese.</summary>
        public const string ParishNotificationParishInvalid = "A Parish Is Not One Of The Diocese's.";

        /// <summary>Parish notifications: no active parish user with Parish-portal access holds a role of the chosen recipients; nothing was sent.</summary>
        public const string ParishNotificationNoRecipient = "No Parish User Matches These Recipients.";

        /// <summary>Parish notifications: the notification was cancelled before.</summary>
        public const string ParishNotificationAlreadyCancelled = "This Notification Is Already Cancelled.";

        /// <summary>Parish notifications: the title is missing.</summary>
        public const string ParishNotificationTitleRequired = "Title Is Required.";

        /// <summary>Parish notifications: the title is longer than the column.</summary>
        public const string ParishNotificationTitleTooLong = "Title Cannot Exceed 100 Characters.";

        /// <summary>Parish notifications: the text is missing.</summary>
        public const string ParishNotificationContentRequired = "Content Is Required.";

        /// <summary>Parish notifications: the text is longer than the column.</summary>
        public const string ParishNotificationContentTooLong = "Content Cannot Exceed 2000 Characters.";

        /// <summary>Parish notifications: neither the administrators nor the staff were chosen.</summary>
        public const string ParishNotificationRecipientsRequired = "Choose Parish Administrators, Staff Or Both.";

        /// <summary>Parish notifications: the scope is not every parish, one vicariate or chosen parishes.</summary>
        public const string ParishNotificationScopeInvalid = "Send To Is Not Valid.";

        /// <summary>Parish notifications: a notification to chosen parishes names no parish.</summary>
        public const string ParishNotificationParishesRequired = "At Least One Parish Is Required.";

        /// <summary>Parish notifications: more chosen parishes than the limit.</summary>
        public const string ParishNotificationParishesTooMany = "Parishes Cannot Exceed 500.";

        /// <summary>Parish notifications: the identifier of the notification to cancel is missing.</summary>
        public const string ParishNotificationIdRequired = "Notification Is Required.";

        /// <summary>Parish notifications: the start date is missing.</summary>
        public const string ParishNotificationStartDateRequired = "Start Date Is Required.";

        /// <summary>Parish notifications: the end date is missing.</summary>
        public const string ParishNotificationEndDateRequired = "End Date Is Required.";

        /// <summary>Parish notifications: the end date is before the start date.</summary>
        public const string ParishNotificationEndBeforeStart = "End Date Cannot Be Before Start Date.";
    }

    /// <summary>
    /// Log templates written by the Diocese service (named placeholders, AppLogger only).
    /// </summary>
    public static class DioceseLogMessages
    {
        /// <summary>Sign-in failed with an exception.</summary>
        public const string SignInFailed = "Error while signing in";

        /// <summary>A role switch failed with an exception.</summary>
        public const string SwitchRoleFailed = "Error while switching the role of user {UserId}";

        /// <summary>Loading the session failed with an exception.</summary>
        public const string GetSessionFailed = "Error while loading the session of user {UserId}";

        /// <summary>A password change failed with an exception.</summary>
        public const string ChangePasswordFailed = "Error while changing the password of user {UserId}";

        /// <summary>Consuming a sign-in-as transfer failed with an exception.</summary>
        public const string ConsumeLoginTransferFailed = "Error while signing in with a sign-in transfer";

        /// <summary>A sign-in from a CFR launch failed with an exception.</summary>
        public const string LaunchSignInFailed = "Error while signing in from a CFR launch";

        /// <summary>A user signed in from a CFR launch (the audit line; no code or e-mail is logged).</summary>
        public const string LaunchSignedIn = "User {UserId} signed in from a CFR launch for diocese {EntityId}";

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

        /// <summary>Loading the diocese failed with an exception.</summary>
        public const string GetDioceseFailed = "Error while loading diocese {DioceseId}";

        /// <summary>Loading the diocese form lists failed with an exception.</summary>
        public const string GetDioceseOptionsFailed = "Error while loading the form lists of diocese {DioceseId}";

        /// <summary>Updating the diocese failed with an exception.</summary>
        public const string UpdateDioceseFailed = "Error while updating diocese {DioceseId}";

        /// <summary>Loading the vicariate list failed with an exception.</summary>
        public const string GetVicariatesFailed = "Error while loading the vicariates of diocese {DioceseId}";

        /// <summary>Loading a vicariate failed with an exception.</summary>
        public const string GetVicariateFailed = "Error while loading vicariate {VicariateId}";

        /// <summary>Loading the vicariate form lists failed with an exception.</summary>
        public const string GetVicariateOptionsFailed = "Error while loading the vicariate form lists of diocese {DioceseId}";

        /// <summary>Adding a vicariate failed with an exception.</summary>
        public const string SaveVicariateFailed = "Error while adding a vicariate to diocese {DioceseId}";

        /// <summary>Updating a vicariate failed with an exception.</summary>
        public const string UpdateVicariateFailed = "Error while updating vicariate {VicariateId}";

        /// <summary>Deleting a vicariate failed with an exception.</summary>
        public const string DeleteVicariateFailed = "Error while deleting vicariate {VicariateId}";

        /// <summary>Loading the parishes that can be added to a vicariate failed with an exception.</summary>
        public const string GetVicariateParishOptionsFailed = "Error while loading the parishes that can be added to vicariate {VicariateId}";

        /// <summary>Adding parishes to a vicariate failed with an exception.</summary>
        public const string AddParishesToVicariateFailed = "Error while adding parishes to vicariate {VicariateId}";

        /// <summary>Loading the institute list failed with an exception.</summary>
        public const string GetInstitutesFailed = "Error while loading the institutes of diocese {DioceseId}";

        /// <summary>Loading an institute failed with an exception.</summary>
        public const string GetInstituteFailed = "Error while loading institute {InstituteId}";

        /// <summary>Adding an institute failed with an exception.</summary>
        public const string SaveInstituteFailed = "Error while adding an institute to diocese {DioceseId}";

        /// <summary>Updating an institute failed with an exception.</summary>
        public const string UpdateInstituteFailed = "Error while updating institute {InstituteId}";

        /// <summary>Deleting an institute failed with an exception.</summary>
        public const string DeleteInstituteFailed = "Error while deleting institute {InstituteId}";

        /// <summary>Loading the leadership history failed with an exception.</summary>
        public const string GetDioceseLeadershipFailed = "Error while loading the leadership history of diocese {DioceseId}";

        /// <summary>Adding a past holder to the leadership history failed with an exception.</summary>
        public const string SaveDioceseLeadershipFailed = "Error while adding a past holder to the leadership history of diocese {DioceseId}";

        /// <summary>Updating a leadership history row failed with an exception.</summary>
        public const string UpdateDioceseLeadershipFailed = "Error while updating leadership history row {LeadershipId}";

        /// <summary>Deleting a leadership history row failed with an exception.</summary>
        public const string DeleteDioceseLeadershipFailed = "Error while deleting leadership history row {LeadershipId}";

        /// <summary>Loading the parish list failed with an exception.</summary>
        public const string GetParishesFailed = "Error while loading the parishes of diocese {DioceseId}";

        /// <summary>Loading a parish failed with an exception.</summary>
        public const string GetParishFailed = "Error while loading parish {ParishId}";

        /// <summary>Loading the parish form lists failed with an exception.</summary>
        public const string GetParishOptionsFailed = "Error while loading the parish form lists of diocese {DioceseId}";

        /// <summary>Adding a parish failed with an exception.</summary>
        public const string SaveParishFailed = "Error while adding a parish to diocese {DioceseId}";

        /// <summary>Updating a parish failed with an exception.</summary>
        public const string UpdateParishFailed = "Error while updating parish {ParishId}";

        /// <summary>Deleting a parish failed with an exception.</summary>
        public const string DeleteParishFailed = "Error while deleting parish {ParishId}";

        /// <summary>Reading, storing or removing a parish logo failed with an exception.</summary>
        public const string ParishLogoFailed = "Error while handling the logo of parish {ParishId} of diocese {DioceseId}";

        /// <summary>The stored logo file of a parish is missing from the file folder.</summary>
        public const string ParishLogoMissing = "The logo file {FileName} of parish {ParishId} is missing from the file folder";

        /// <summary>A replaced or removed parish logo file could not be deleted.</summary>
        public const string ParishLogoCleanupFailed = "The parish logo file {FileName} could not be removed";

        /// <summary>Loading the cluster list failed with an exception.</summary>
        public const string GetClustersFailed = "Error while loading the clusters of diocese {DioceseId}";

        /// <summary>Loading a cluster failed with an exception.</summary>
        public const string GetClusterFailed = "Error while loading cluster {ClusterId}";

        /// <summary>Loading the cluster form lists failed with an exception.</summary>
        public const string GetClusterOptionsFailed = "Error while loading the cluster form lists of diocese {DioceseId}";

        /// <summary>Adding a cluster failed with an exception.</summary>
        public const string SaveClusterFailed = "Error while adding a cluster to diocese {DioceseId}";

        /// <summary>Updating a cluster failed with an exception.</summary>
        public const string UpdateClusterFailed = "Error while updating cluster {ClusterId}";

        /// <summary>Deleting a cluster failed with an exception.</summary>
        public const string DeleteClusterFailed = "Error while deleting cluster {ClusterId}";

        /// <summary>Reading the General Settings failed with an exception.</summary>
        public const string GetSettingFailed = "Error while reading the settings of diocese {DioceseId}";

        /// <summary>Saving the General Settings failed with an exception.</summary>
        public const string SaveSettingFailed = "Error while saving the settings of diocese {DioceseId} by user {UserId}";

        /// <summary>The time zone of the diocese could not be loaded.</summary>
        public const string GetTimeZoneFailed = "Error while loading the time zone of diocese {DioceseId}";

        /// <summary>The time zone of the diocese could not be saved.</summary>
        public const string SaveTimeZoneFailed = "Error while saving the time zone of diocese {DioceseId} by user {UserId}";

        /// <summary>Reading a banner failed with an exception.</summary>
        public const string GetBannerFailed = "Error while reading banner {BannerId} of diocese {DioceseId}";

        /// <summary>The file of a banner is missing from the file folder.</summary>
        public const string BannerFileMissing = "The file of banner {BannerId} of diocese {DioceseId} is missing from the file folder";

        /// <summary>Adding a banner failed with an exception.</summary>
        public const string SaveBannerFailed = "Error while adding a banner to diocese {DioceseId} by user {UserId}";

        /// <summary>Deleting a banner failed with an exception.</summary>
        public const string DeleteBannerFailed = "Error while deleting banner {BannerId} of diocese {DioceseId}";

        /// <summary>A banner, logo or signature file could not be removed after its row was changed.</summary>
        public const string SettingFileCleanupFailed = "The settings file {FileName} could not be removed";

        /// <summary>Reading the logo or the digital signature failed with an exception.</summary>
        public const string GetImageFailed = "Error while reading the logo or signature of diocese {DioceseId}";

        /// <summary>The logo or signature file is missing from the file folder.</summary>
        public const string ImageFileMissing = "The logo or signature file {FileName} of diocese {DioceseId} is missing from the file folder";

        /// <summary>Saving the logo failed with an exception.</summary>
        public const string SaveLogoFailed = "Error while saving the logo of diocese {DioceseId} by user {UserId}";

        /// <summary>Saving the digital signature failed with an exception.</summary>
        public const string SaveSignatureFailed = "Error while saving the digital signature of diocese {DioceseId} by user {UserId}";

        /// <summary>Building the Import Vicariate template failed with an exception.</summary>
        public const string ImportTemplateFailed = "Error while building the vicariate import template of diocese {DioceseId}";

        /// <summary>Validating an Import Vicariate workbook failed with an exception.</summary>
        public const string ImportValidateFailed = "Error while validating a vicariate import workbook of diocese {DioceseId}";

        /// <summary>Saving an Import Vicariate workbook failed with an exception.</summary>
        public const string ImportCommitFailed = "Error while importing vicariates into diocese {DioceseId} by user {UserId}";

        /// <summary>Building the Import Parish template failed with an exception.</summary>
        public const string ParishImportTemplateFailed = "Error while building the parish import template of diocese {DioceseId}";

        /// <summary>Validating an Import Parish workbook failed with an exception.</summary>
        public const string ParishImportValidateFailed = "Error while validating a parish import workbook of diocese {DioceseId}";

        /// <summary>Saving an Import Parish workbook failed with an exception.</summary>
        public const string ParishImportCommitFailed = "Error while importing parishes into diocese {DioceseId} by user {UserId}";

        /// <summary>Loading the pastor list failed with an exception.</summary>
        public const string GetPriestsFailed = "Error while loading the pastors of diocese {DioceseId}";

        /// <summary>Loading one pastor failed with an exception.</summary>
        public const string GetPriestFailed = "Error while loading pastor {PriestId}";

        /// <summary>Loading the form lists failed with an exception.</summary>
        public const string GetPriestOptionsFailed = "Error while loading the pastor form lists of diocese {DioceseId}";

        /// <summary>Adding a pastor failed with an exception.</summary>
        public const string SavePriestFailed = "Error while adding a pastor to diocese {DioceseId} by user {UserId}";

        /// <summary>Updating a pastor failed with an exception.</summary>
        public const string UpdatePriestFailed = "Error while updating pastor {PriestId}";

        /// <summary>Deleting a pastor failed with an exception.</summary>
        public const string DeletePriestFailed = "Error while deleting pastor {PriestId}";

        /// <summary>A pastor image call failed with an exception.</summary>
        public const string PriestFileFailed = "Error while handling a photo or signature of pastor {PriestId} of diocese {DioceseId}";

        /// <summary>A recorded image file is not in the folder.</summary>
        public const string PriestFileMissing = "The photo or signature file {FileName} of pastor {PriestId} is missing from the file folder";

        /// <summary>Removing a replaced image file failed.</summary>
        public const string PriestFileCleanupFailed = "The pastor image file {FileName} could not be removed";

        /// <summary>Loading the transfer list failed.</summary>
        public const string GetTransferPastorsFailed = "Error while loading the pastor transfer list of diocese {DioceseId}";

        /// <summary>Loading the transfer parishes failed.</summary>
        public const string GetTransferParishesFailed = "Error while loading the transfer parishes of diocese {DioceseId}";

        /// <summary>Loading the transfer clusters failed.</summary>
        public const string GetTransferClustersFailed = "Error while loading the transfer clusters of diocese {DioceseId}";

        /// <summary>A transfer failed with an exception.</summary>
        public const string TransferPastorsFailed = "Error while transferring pastors of diocese {DioceseId} by user {UserId}";

        /// <summary>Loading the staff list failed.</summary>
        public const string GetStaffMembersFailed = "Error while loading the staff of diocese {DioceseId}";

        /// <summary>Loading one staff member failed.</summary>
        public const string GetStaffFailed = "Error while loading staff member {StaffId}";

        /// <summary>Loading the staff form lists failed.</summary>
        public const string GetStaffOptionsFailed = "Error while loading the staff form lists of diocese {DioceseId}";

        /// <summary>Adding a staff member failed.</summary>
        public const string SaveStaffFailed = "Error while adding a staff member to diocese {DioceseId} by user {UserId}";

        /// <summary>Updating a staff member failed.</summary>
        public const string UpdateStaffFailed = "Error while updating staff member {StaffId}";

        /// <summary>Deleting a staff member failed.</summary>
        public const string DeleteStaffFailed = "Error while deleting staff member {StaffId}";

        /// <summary>A staff photo call failed.</summary>
        public const string StaffPhotoFailed = "Error while handling the photo of staff member {StaffId} of diocese {DioceseId}";

        /// <summary>A recorded staff photo file is not in the folder.</summary>
        public const string StaffPhotoMissing = "The photo file {FileName} of staff member {StaffId} is missing from the file folder";

        /// <summary>Removing a replaced staff photo file failed.</summary>
        public const string StaffPhotoCleanupFailed = "The staff photo file {FileName} could not be removed";

        /// <summary>Building the Import Staff template failed with an exception.</summary>
        public const string StaffImportTemplateFailed = "Error while building the staff import template of diocese {DioceseId}";

        /// <summary>Validating an Import Staff workbook failed with an exception.</summary>
        public const string StaffImportValidateFailed = "Error while validating a staff import workbook of diocese {DioceseId}";

        /// <summary>Saving an Import Staff workbook failed with an exception (the default password is never part of a log text).</summary>
        public const string StaffImportCommitFailed = "Error while importing staff into diocese {DioceseId} by user {UserId}";

        /// <summary>Loading the list of a ministry kind failed with an exception.</summary>
        public const string GetMinistryListFailed = "Error while loading the {Kind} list of diocese {DioceseId}";

        /// <summary>Loading the "Ministries" page (every kind) failed with an exception.</summary>
        public const string GetAllMinistryListFailed = "Error while loading the ministries of diocese {DioceseId}";

        /// <summary>Loading one ministry body failed with an exception.</summary>
        public const string GetMinistryFailed = "Error while loading {Kind} {Id}";

        /// <summary>Loading the member options of a ministry kind failed with an exception.</summary>
        public const string GetMinistryOptionsFailed = "Error while loading the {Kind} member options of diocese {DioceseId}";

        /// <summary>Adding a ministry body failed with an exception.</summary>
        public const string SaveMinistryFailed = "Error while saving a {Kind} of diocese {DioceseId}";

        /// <summary>Updating a ministry body failed with an exception.</summary>
        public const string UpdateMinistryFailed = "Error while updating {Kind} {Id}";

        /// <summary>Deleting a ministry body failed with an exception.</summary>
        public const string DeleteMinistryFailed = "Error while deleting {Kind} {Id}";

        /// <summary>Loading the processes of an association failed with an exception.</summary>
        public const string GetAssociationProcessesFailed = "Error while loading the processes of association {AssociationId}";

        /// <summary>Adding an association process failed with an exception.</summary>
        public const string SaveAssociationProcessFailed = "Error while saving a process of association {AssociationId}";

        /// <summary>Updating an association process failed with an exception.</summary>
        public const string UpdateAssociationProcessFailed = "Error while updating association process {Id}";

        /// <summary>Activating or deactivating an association process failed with an exception.</summary>
        public const string SwitchAssociationProcessFailed = "Error while switching association process {Id}";

        /// <summary>Deleting an association process failed with an exception.</summary>
        public const string DeleteAssociationProcessFailed = "Error while deleting association process {Id}";

        /// <summary>Logged when the program list fails.</summary>
        public const string GetProgramsFailed = "Error while loading the programs of diocese {DioceseId}";

        /// <summary>Logged when a program read fails.</summary>
        public const string GetProgramFailed = "Error while loading program {ProgramId}";

        /// <summary>Logged when a program add fails.</summary>
        public const string SaveProgramFailed = "Error while adding a program to diocese {DioceseId}";

        /// <summary>Logged when a program update fails.</summary>
        public const string UpdateProgramFailed = "Error while updating program {ProgramId}";

        /// <summary>Logged when a program delete fails.</summary>
        public const string DeleteProgramFailed = "Error while deleting program {ProgramId}";

        /// <summary>Logged when an activity list fails.</summary>
        public const string GetActivitiesFailed = "Error while loading the activities of {OwnerKind} {OwnerId}";

        /// <summary>Logged when an activity read fails.</summary>
        public const string GetActivityFailed = "Error while loading activity {ActivityId}";

        /// <summary>Logged when the activity form lists fail.</summary>
        public const string GetActivityOptionsFailed = "Error while loading the activity form lists of {OwnerKind} {OwnerId}";

        /// <summary>Logged when an activity add fails.</summary>
        public const string SaveActivityFailed = "Error while adding an activity to {OwnerKind} {OwnerId}";

        /// <summary>Logged when an activity update fails.</summary>
        public const string UpdateActivityFailed = "Error while updating activity {ActivityId}";

        /// <summary>Logged when an activity delete fails.</summary>
        public const string DeleteActivityFailed = "Error while deleting activity {ActivityId}";

        /// <summary>Logged when a meeting list fails.</summary>
        public const string GetMeetingsFailed = "Error while loading the minutes of {MinistryKind} {MinistryId}";

        /// <summary>Logged when a meeting read fails.</summary>
        public const string GetMeetingFailed = "Error while loading meeting {MeetingId}";

        /// <summary>Logged when the meeting form lists fail.</summary>
        public const string GetMeetingOptionsFailed = "Error while loading the meeting form lists of {MinistryKind} {MinistryId}";

        /// <summary>Logged when a meeting add fails.</summary>
        public const string SaveMeetingFailed = "Error while adding a meeting to {MinistryKind} {MinistryId}";

        /// <summary>Logged when a meeting update fails.</summary>
        public const string UpdateMeetingFailed = "Error while updating meeting {MeetingId}";

        /// <summary>Logged when a meeting delete fails.</summary>
        public const string DeleteMeetingFailed = "Error while deleting meeting {MeetingId}";

        /// <summary>Logged when an attachment upload, download or removal fails.</summary>
        public const string MeetingAttachmentFailed = "Error while handling attachment {AttachmentId} of meeting {MeetingId}";

        /// <summary>Logged when a stored attachment file is missing on disk.</summary>
        public const string MeetingFileMissing = "The stored file {FileName} of meeting {MeetingId} was not found";

        /// <summary>Logged when a stale or replaced attachment file cannot be removed.</summary>
        public const string MeetingFileCleanupFailed = "Could not remove the file {FileName} of a meeting attachment";

        /// <summary>Logged when the Groups page fails.</summary>
        public const string GetGroupsFailed = "Error while loading the groups of user {UserId}";

        /// <summary>Logged when a group details read fails.</summary>
        public const string GetGroupFailed = "Error while loading group {MinistryId}";

        /// <summary>Reading the roles for User Rights failed with an exception.</summary>
        public const string GetRightRolesFailed = "Error while reading the roles of diocese {DioceseId} for user {UserId}";

        /// <summary>Reading the rights of a role failed with an exception.</summary>
        public const string GetRightsFailed = "Error while reading the rights of role {RoleId} in diocese {DioceseId} for user {UserId}";

        /// <summary>Saving the rights of a role failed with an exception.</summary>
        public const string SaveRightsFailed = "Error while saving the rights of role {RoleId} in diocese {DioceseId} by user {UserId}";

        /// <summary>Reading a Data Acquisition list failed with an exception.</summary>
        public const string GetSupportDataFailed = "Error while reading the Data Acquisition list {SupportDataId} of diocese {DioceseId} for user {UserId}";

        /// <summary>Reading one Data Acquisition row failed with an exception.</summary>
        public const string GetSupportDataByIdFailed = "Error while reading Data Acquisition row {Id} of list {SupportDataId} in diocese {DioceseId}";

        /// <summary>Adding a role failed with an exception.</summary>
        public const string SaveSupportDataFailed = "Error while adding a role to diocese {DioceseId} by user {UserId}";

        /// <summary>Renaming a role failed with an exception.</summary>
        public const string UpdateSupportDataFailed = "Error while renaming role {Id} of diocese {DioceseId} by user {UserId}";

        /// <summary>Deleting a role failed with an exception.</summary>
        public const string DeleteSupportDataFailed = "Error while deleting role {Id} of diocese {DioceseId} by user {UserId}";

        /// <summary>Reading the profile of a user failed with an exception.</summary>
        public const string GetProfileFailed = "Error while reading the profile of user {UserId}";

        /// <summary>Reading the contact options failed with an exception.</summary>
        public const string GetProfileOptionsFailed = "Error while reading the contact options for user {UserId}";

        /// <summary>Reading the photo of a user failed with an exception.</summary>
        public const string GetProfilePhotoFailed = "Error while reading the photo of user {UserId}";

        /// <summary>The photo file recorded for a user is missing from the file folder.</summary>
        public const string ProfilePhotoFileMissing = "The photo file of user {UserId} is missing from the file folder";

        /// <summary>Uploading the photo of a user failed with an exception.</summary>
        public const string UploadProfilePhotoFailed = "Error while uploading the photo of user {UserId}";

        /// <summary>Saving the contact details of a user failed with an exception.</summary>
        public const string UpdateContactFailed = "Error while saving the contact details of user {UserId}";

        /// <summary>Removing the photo of a user failed with an exception.</summary>
        public const string RemoveProfilePhotoFailed = "Error while removing the photo of user {UserId}";

        /// <summary>A stale or replaced profile photo file could not be removed.</summary>
        public const string ProfilePhotoCleanupFailed = "The photo file {FileName} could not be removed";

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

        /// <summary>Loading the announcements of a diocese failed with an exception.</summary>
        public const string GetAnnouncementsFailed = "Error while loading the announcements of diocese {DioceseId}";

        /// <summary>Loading one announcement failed with an exception.</summary>
        public const string GetAnnouncementFailed = "Error while loading announcement {AnnouncementId}";

        /// <summary>Loading the audience options failed with an exception.</summary>
        public const string GetAnnouncementOptionsFailed = "Error while loading the announcement audience options of diocese {DioceseId}";

        /// <summary>Adding an announcement failed with an exception.</summary>
        public const string SaveAnnouncementFailed = "Error while adding an announcement to diocese {DioceseId}";

        /// <summary>Updating an announcement failed with an exception.</summary>
        public const string UpdateAnnouncementFailed = "Error while updating announcement {AnnouncementId}";

        /// <summary>Deleting an announcement failed with an exception.</summary>
        public const string DeleteAnnouncementFailed = "Error while deleting announcement {AnnouncementId}";

        /// <summary>A user without the right to change announcements asked for the previous announcements.</summary>
        public const string AnnouncementRangeDenied = "User {UserId} asked for previous announcements without the right to change announcements";

        /// <summary>Loading the dashboard failed with an exception.</summary>
        public const string GetDashboardFailed = "Error while loading the dashboard of diocese {DioceseId}";

        /// <summary>Loading the Parishes tab of the directory failed with an exception.</summary>
        public const string GetDirectoryParishesFailed = "Error while loading the directory of parishes of diocese {DioceseId}";

        /// <summary>Loading the Associations tab of the directory failed with an exception.</summary>
        public const string GetDirectoryAssociationsFailed = "Error while loading the directory of associations of diocese {DioceseId}";

        /// <summary>Loading the Communities tab of the directory failed with an exception.</summary>
        public const string GetDirectoryCommunitiesFailed = "Error while loading the directory of communities of diocese {DioceseId}";

        /// <summary>Loading the institutes of the Institute report failed with an exception.</summary>
        public const string GetInstituteReportFailed = "Error while loading the institute report of diocese {DioceseId}";

        /// <summary>Loading the members of the Institute report failed with an exception.</summary>
        public const string GetInstituteMemberReportFailed = "Error while loading the institute member report of diocese {DioceseId}";

        /// <summary>Loading the institutions of the Institute report failed with an exception.</summary>
        public const string GetInstitutionReportFailed = "Error while loading the institution report of diocese {DioceseId}";

        /// <summary>Loading the pastor transfer report failed with an exception.</summary>
        public const string GetPastorTransferReportFailed = "Error while loading the pastor transfer report of diocese {DioceseId}";

        /// <summary>Loading the Parish filter of the pastor transfer report failed with an exception.</summary>
        public const string GetPastorTransferReportOptionsFailed = "Error while loading the pastor transfer report parish filter of diocese {DioceseId}";

        /// <summary>Loading the summary of the Congregation Report failed with an exception.</summary>
        public const string GetCongregationSummaryFailed = "Error while loading the congregation summary report of diocese {DioceseId}";

        /// <summary>Loading the away members of the Congregation Report failed with an exception.</summary>
        public const string GetCongregationAwayMembersFailed = "Error while loading the congregation away members report of diocese {DioceseId}";

        /// <summary>Loading the assignments ending of the Congregation Report failed with an exception.</summary>
        public const string GetCongregationAssignmentsEndingFailed = "Error while loading the congregation assignments ending report of diocese {DioceseId}";

        /// <summary>Loading the houses of the Congregation Report failed with an exception.</summary>
        public const string GetCongregationHousesFailed = "Error while loading the congregation houses report of diocese {DioceseId}";

        /// <summary>Loading the works of the Congregation Report failed with an exception.</summary>
        public const string GetCongregationWorksFailed = "Error while loading the congregation works report of diocese {DioceseId}";

        /// <summary>Loading the custom report list failed with an exception.</summary>
        public const string GetCustomReportsFailed = "Error while loading the custom reports of diocese {DioceseId}";

        /// <summary>Loading one custom report failed with an exception.</summary>
        public const string GetCustomReportFailed = "Error while loading custom report {ReportId}";

        /// <summary>Loading the column catalogue of a custom report type failed with an exception.</summary>
        public const string GetCustomReportColumnsFailed = "Error while loading the column catalogue of custom report type {TypeId}";

        /// <summary>Adding a custom report failed with an exception.</summary>
        public const string SaveCustomReportFailed = "Error while adding a custom report to diocese {DioceseId}";

        /// <summary>Updating a custom report failed with an exception.</summary>
        public const string UpdateCustomReportFailed = "Error while updating custom report {ReportId}";

        /// <summary>Deleting a custom report failed with an exception.</summary>
        public const string DeleteCustomReportFailed = "Error while deleting custom report {ReportId}";

        /// <summary>Running a custom report failed with an exception.</summary>
        public const string RunCustomReportFailed = "Error while running a custom report of diocese {DioceseId}";

        /// <summary>A run of a custom report was refused because a column is not an active catalogue column of the type.</summary>
        public const string CustomReportColumnsRefused = "User {UserId} asked to run a custom report of type {TypeId} with a column that is not in its catalogue";

        /// <summary>Loading the Bishop's message failed with an exception.</summary>
        public const string GetBishopMessageFailed = "Error while loading the Bishop's message of diocese {DioceseId}";

        /// <summary>Saving the Bishop's message failed with an exception.</summary>
        public const string SaveBishopMessageFailed = "Error while saving the Bishop's message of diocese {DioceseId}";

        /// <summary>Loading the history of the Bishop's message failed with an exception.</summary>
        public const string GetBishopMessageHistoryFailed = "Error while loading the Bishop's message history of diocese {DioceseId}";

        /// <summary>Loading one version of the Bishop's message failed with an exception.</summary>
        public const string GetBishopMessageVersionFailed = "Error while loading version {VersionNo} of the Bishop's message of diocese {DioceseId}";

        /// <summary>Restoring a version of the Bishop's message failed with an exception.</summary>
        public const string RestoreBishopMessageFailed = "Error while restoring version {VersionNo} of the Bishop's message of diocese {DioceseId}";

        /// <summary>A forwarded legacy call was refused because the endpoint is not in LegacyDioceseEndpoints or the method differs.</summary>
        public const string LegacyEndpointRefused = "User {UserId} asked for the legacy endpoint {Endpoint} with method {Method}, which is not allowed";

        /// <summary>The LegacyDioceseApi section has no BaseUrl or no SigningKey.</summary>
        public const string LegacyApiNotConfigured = "LegacyDioceseApi:BaseUrl or LegacyDioceseApi:SigningKey is empty; the legacy endpoint {Endpoint} cannot be called";

        /// <summary>Checking a forwarded legacy call failed with an exception.</summary>
        public const string LegacyForwardCheckFailed = "Error while checking the legacy call {Endpoint} of user {UserId}";

        /// <summary>Exception text: a legacy token was asked for while LegacyDioceseApi:SigningKey is empty.</summary>
        public const string LegacySigningKeyMissing = "LegacyDioceseApi:SigningKey is empty; no legacy token can be signed";

        /// <summary>The legacy API answered 401, 403 or 5xx; the caller got the catalog 503 instead of the legacy body.</summary>
        public const string LegacyAnswerReplaced = "The legacy call {Endpoint} of diocese {DioceseId} answered {LegacyStatus}; the caller got 503";

        /// <summary>An allowed legacy call that changes data (identifiers only, no query or body), so a legacy change can be traced to a portal user.</summary>
        public const string LegacyChangeForwarded = "User {UserId} of diocese {DioceseId} sent {Method} {Endpoint} to the legacy API";

        /// <summary>The forwarder could not reach the legacy API or lost the answer.</summary>
        public const string LegacyForwardFailed = "The legacy call {Endpoint} of diocese {DioceseId} failed with forwarder error {ForwarderError}";

        /// <summary>Loading the parish notification list failed with an exception.</summary>
        public const string GetParishNotificationsFailed = "Error while loading the parish notifications of diocese {DioceseId}";

        /// <summary>Loading one parish notification failed with an exception.</summary>
        public const string GetParishNotificationFailed = "Error while loading parish notification {NotificationId}";

        /// <summary>Loading the lists of the parish notification form failed with an exception.</summary>
        public const string GetParishNotificationOptionsFailed = "Error while loading the parish notification options of diocese {DioceseId}";

        /// <summary>Sending a parish notification failed with an exception.</summary>
        public const string SaveParishNotificationFailed = "Error while sending a parish notification of diocese {DioceseId}";

        /// <summary>Cancelling a parish notification failed with an exception.</summary>
        public const string CancelParishNotificationFailed = "Error while cancelling parish notification {NotificationId}";

        /// <summary>Reading the certificate templates of the diocese failed with an exception (Report Settings).</summary>
        public const string GetCertificateTemplatesFailed = "Error while reading the certificate templates of diocese {DioceseId}";

        /// <summary>Reading the banner of a diocese certificate template failed with an exception.</summary>
        public const string GetCertificateBannerFailed = "Error while reading the banner of certificate template {TemplateId} of diocese {DioceseId}";

        /// <summary>Creating a diocese certificate template failed with an exception.</summary>
        public const string CreateCertificateTemplateFailed = "Error while creating a certificate template of sacrament {SacramentType} of diocese {DioceseId} by user {UserId}";

        /// <summary>Updating a diocese certificate template failed with an exception.</summary>
        public const string UpdateCertificateTemplateFailed = "Error while updating certificate template {TemplateId} of diocese {DioceseId} by user {UserId}";

        /// <summary>Deleting a diocese certificate template failed with an exception.</summary>
        public const string DeleteCertificateTemplateFailed = "Error while deleting certificate template {TemplateId} of diocese {DioceseId} by user {UserId}";

        /// <summary>Setting a certificate template for all parishes failed with an exception.</summary>
        public const string SetCertificateTemplateForAllParishesFailed = "Error while setting certificate template {TemplateId} for all parishes of diocese {DioceseId} by user {UserId}";

        /// <summary>Clearing the certificate template set for all parishes failed with an exception.</summary>
        public const string ClearCertificateTemplateForAllParishesFailed = "Error while clearing certificate template {TemplateId} for all parishes of diocese {DioceseId} by user {UserId}";

        /// <summary>A banner file a template names is missing from the file folder (read or copy).</summary>
        public const string CertificateBannerFileMissing = "The banner file of certificate template {TemplateId} is missing from the file folder";

        /// <summary>A replaced or orphaned certificate template banner file could not be removed.</summary>
        public const string CertificateBannerCleanupFailed = "The certificate template banner file {FileName} could not be removed";
    }
}
