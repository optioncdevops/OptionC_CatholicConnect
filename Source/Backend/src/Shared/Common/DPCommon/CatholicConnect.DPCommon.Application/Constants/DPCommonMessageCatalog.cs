namespace CatholicConnect.DPCommon.Application.Constants
{
    /// <summary>
    /// Status codes of the DPCommon library returned in ResultArgs.StatusCode, in addition to the shared ErrorCodes.
    /// </summary>
    public static class DPCommonErrorCodes
    {
    }

    /// <summary>
    /// User-facing messages of the DPCommon library returned in ResultArgs.StatusMessage, in addition to the shared ErrorMessages (Title Case sentences ending
    /// with a period; the validator texts name the field).
    /// </summary>
    public static class DPCommonMessages
    {
        /// <summary>A seminary with this name is already active.</summary>
        public const string SeminaryNameExists = "A Seminary With This Name Already Exists.";

        /// <summary>The Administrator e-mail is used by another Seminary Portal account.</summary>
        public const string SeminaryAdminEmailExists = "This Administrator Email Is Already Used By A Seminary Account.";

        /// <summary>The stages do not fit the seminary type.</summary>
        public const string SeminaryStagesInvalid = "A Minor Seminary Offers Only The Minor Seminary Pathway; Any Other Seminary Offers One Or More Of The Four Formation Stages.";

        /// <summary>Validation: the seminary name is empty.</summary>
        public const string SeminaryNameRequired = "Seminary Name Is Required.";

        /// <summary>Validation: the seminary name is too long.</summary>
        public const string SeminaryNameTooLong = "Seminary Name Must Be 200 Characters Or Fewer.";

        /// <summary>Validation: the abbreviation is too long.</summary>
        public const string SeminaryAbbreviationTooLong = "Abbreviation Must Be 30 Characters Or Fewer.";

        /// <summary>Validation: no valid seminary type.</summary>
        public const string SeminaryTypeRequired = "Seminary Type Is Required.";

        /// <summary>Validation: a Religious Seminary is owned only by a Congregation (a Diocese portal user adds or edits a Minor or a Major Seminary only).</summary>
        public const string SeminaryReligiousOwner = "A Religious Seminary Must Be Owned By A Congregation.";

        /// <summary>Validation: no stage offered.</summary>
        public const string SeminaryStagesRequired = "Select At Least One Formation Stage.";

        /// <summary>Validation: no diocese where the seminary stands.</summary>
        public const string SeminaryLocatedInRequired = "Located In Diocese Is Required.";

        /// <summary>Validation: the city is empty.</summary>
        public const string SeminaryCityRequired = "City Is Required.";

        /// <summary>Validation: no country.</summary>
        public const string SeminaryCountryRequired = "Country Is Required.";

        /// <summary>Validation: the seminary e-mail is empty.</summary>
        public const string SeminaryEmailRequired = "Email Is Required.";

        /// <summary>Validation: the establishment date is in the future.</summary>
        public const string SeminaryEstablishedInFuture = "Established On Cannot Be In The Future.";

        /// <summary>Validation: a text field is longer than its column.</summary>
        public const string SeminaryFieldTooLong = "A Field Is Longer Than Allowed.";

        /// <summary>Validation: the Administrator first name is empty.</summary>
        public const string SeminaryAdminFirstNameRequired = "Administrator First Name Is Required.";

        /// <summary>Validation: the Administrator last name is empty.</summary>
        public const string SeminaryAdminLastNameRequired = "Administrator Last Name Is Required.";

        /// <summary>Validation: the Administrator sign-in e-mail is empty.</summary>
        public const string SeminaryAdminEmailRequired = "Sign-In Email Is Required.";

        /// <summary>Validation: the Administrator sign-in e-mail is too long or not an e-mail.</summary>
        public const string SeminaryAdminEmailInvalid = "Enter A Valid Sign-In Email Address.";

        /// <summary>Validation: the seminary phone has fewer than 10 digits or other characters.</summary>
        public const string SeminaryPhoneInvalid = "Enter A Valid Phone Number With At Least 10 Digits.";

        /// <summary>Validation: the seminary fax has fewer than 10 digits or other characters.</summary>
        public const string SeminaryFaxInvalid = "Enter A Valid Fax Number With At Least 10 Digits.";

        /// <summary>The type of the page is not 8, 9 or 35.</summary>
        public const string ReligiousTypeInvalid = "The Selected Type Is Not Valid.";

        /// <summary>The parish is not a main parish of the diocese.</summary>
        public const string ReligiousParishInvalid = "The Selected Parish Is Not Valid For This Diocese.";

        /// <summary>A religious man or woman needs a parish.</summary>
        public const string ReligiousParishRequired = "Parish Is Required.";

        /// <summary>The mission parish is not one of the person's parish.</summary>
        public const string ReligiousMissionParishInvalid = "The Selected Mission Parish Is Not Valid For The Parish.";

        /// <summary>The designation is not offered to religious people.</summary>
        public const string DesignationInvalid = "The Selected Designation Is Not Valid.";

        /// <summary>A country is unknown.</summary>
        public const string CountryInvalid = "The Selected Country Is Not Valid.";

        /// <summary>A state does not belong to its country.</summary>
        public const string StateNotInCountry = "The Selected State Does Not Belong To The Country.";

        /// <summary>The country has states and none was chosen.</summary>
        public const string StateRequired = "State Is Required For The Selected Country.";

        /// <summary>An education level, program or formation stage is not valid for the type.</summary>
        public const string GridInvalid = "An Education Or Formation Row Is Not Valid.";

        /// <summary>A religious man or woman needs a blood group.</summary>
        public const string BloodGroupRequired = "Blood Group Is Required.";

        /// <summary>Sign-in access was given without a sign-in e-mail or a password.</summary>
        public const string SignInDataRequired = "Sign-In Email And Password Are Required For Sign-In Access.";

        /// <summary>The contact e-mail is used by another live religious person.</summary>
        public const string ReligiousEmailExists = "A Religious Person With This Email Already Exists.";

        /// <summary>The sign-in e-mail is used by another account.</summary>
        public const string LoginEmailExists = "An Account With This Sign-In Email Already Exists.";

        /// <summary>The photo was stored.</summary>
        public const string PhotoUploaded = "Photo Uploaded Successfully.";

        /// <summary>The photo was removed.</summary>
        public const string PhotoRemoved = "Photo Removed Successfully.";

        /// <summary>The first name is empty.</summary>
        public const string FirstNameRequired = "First Name Is Required.";

        /// <summary>The last name is empty.</summary>
        public const string LastNameRequired = "Last Name Is Required.";

        /// <summary>A name is longer than its column.</summary>
        public const string PersonNameTooLong = "A Name Must Be 100 Characters Or Fewer.";

        /// <summary>The date of birth is empty.</summary>
        public const string DateOfBirthRequired = "Date Of Birth Is Required.";

        /// <summary>The date of birth is in the future.</summary>
        public const string DateOfBirthInFuture = "Date Of Birth Cannot Be In The Future.";

        /// <summary>The designation is empty.</summary>
        public const string DesignationRequired = "Designation Is Required.";

        /// <summary>A select holds a value that is not a positive id.</summary>
        public const string SelectionInvalid = "The Selected Value Is Not Valid.";

        /// <summary>The consecrators text is too long.</summary>
        public const string ConsecratorsTooLong = "Consecrators Must Be 150 Characters Or Fewer.";

        /// <summary>The mobile number is empty.</summary>
        public const string MobileRequired = "Mobile Number Is Required.";

        /// <summary>The mobile number is not a phone number with at least 10 digits.</summary>
        public const string MobileInvalid = "Enter A Valid Mobile Number With At Least 10 Digits.";

        /// <summary>A fax number is not a phone number.</summary>
        public const string FaxInvalid = "Enter A Valid Fax Number.";

        /// <summary>The contact e-mail is empty.</summary>
        public const string EmailRequired = "Email Is Required.";

        /// <summary>The contact e-mail is not an e-mail address.</summary>
        public const string EmailInvalid = "Enter A Valid Email Address.";

        /// <summary>Address line 1 is empty.</summary>
        public const string Address1Required = "Address Line 1 Is Required.";

        /// <summary>An address line is too long.</summary>
        public const string AddressTooLong = "An Address Line Must Be 255 Characters Or Fewer.";

        /// <summary>The city is empty.</summary>
        public const string CityRequired = "City Is Required.";

        /// <summary>The city is too long.</summary>
        public const string CityTooLong = "City Must Be 100 Characters Or Fewer.";

        /// <summary>The country is empty.</summary>
        public const string CountryRequired = "Country Is Required.";

        /// <summary>The zip code is empty.</summary>
        public const string ZipRequired = "Zip Code Is Required.";

        /// <summary>The zip code is too long.</summary>
        public const string ZipTooLong = "Zip Code Must Be 20 Characters Or Fewer.";

        /// <summary>A United States zip code is not 12345 or 12345-6789.</summary>
        public const string ZipInvalidUnitedStates = "Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.";

        /// <summary>The notes are too long.</summary>
        public const string NotesTooLong = "Notes Must Be 4000 Characters Or Fewer.";

        /// <summary>The sign-in e-mail is not an e-mail address.</summary>
        public const string LoginEmailInvalid = "Enter A Valid Sign-In Email Address.";

        /// <summary>The password breaks the policy.</summary>
        public const string PasswordInvalid = "Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.";

        /// <summary>The confirm password differs.</summary>
        public const string ConfirmPasswordMismatch = "Password And Confirm Password Do Not Match.";

        /// <summary>A sacrament date is in the future.</summary>
        public const string SacramentDateInFuture = "A Sacrament Date Cannot Be In The Future.";

        /// <summary>A name of the sacrament details is too long.</summary>
        public const string SacramentNameTooLong = "A Name In The Sacrament Details Must Be 50 Characters Or Fewer.";

        /// <summary>A parish or place of the sacrament details is too long.</summary>
        public const string SacramentPlaceTooLong = "A Parish Or Place In The Sacrament Details Must Be 150 Characters Or Fewer.";

        /// <summary>An anointing place or parish is too long.</summary>
        public const string AnointingPlaceTooLong = "An Anointing Place Or Parish Must Be 100 Characters Or Fewer.";

        /// <summary>A grid has too many rows.</summary>
        public const string TooManyRows = "The Education And Formation Lists Hold At Most 30 Rows Each.";

        /// <summary>The education level of a row is empty.</summary>
        public const string EducationLevelRequired = "Education Level Is Required.";

        /// <summary>A row above level 3 has no program.</summary>
        public const string ProgramRequired = "Program Is Required For This Education Level.";

        /// <summary>The institution of a row is empty.</summary>
        public const string InstitutionRequired = "Institution Is Required.";

        /// <summary>The institution of a row is too long.</summary>
        public const string InstitutionTooLong = "Institution Must Be 200 Characters Or Fewer.";

        /// <summary>The year of passing is outside 1900 and the current year.</summary>
        public const string YearOfPassingInvalid = "Year Of Passing Must Be Between 1900 And The Current Year.";

        /// <summary>The notes of an education row are too long.</summary>
        public const string EducationNotesTooLong = "Education Notes Must Be 1000 Characters Or Fewer.";

        /// <summary>The formation stage of a row is empty.</summary>
        public const string FormationStageRequired = "Formation Stage Is Required.";

        /// <summary>The head of the institution of a row is empty.</summary>
        public const string HeadOfInstitutionRequired = "Head Of Institution Is Required.";

        /// <summary>The head of the institution of a row is too long.</summary>
        public const string HeadOfInstitutionTooLong = "Head Of Institution Must Be 50 Characters Or Fewer.";

        /// <summary>A formation date is empty.</summary>
        public const string FormationDatesRequired = "Date From And Date To Are Required.";

        /// <summary>A formation date is in the future.</summary>
        public const string FormationDateInFuture = "A Formation Date Cannot Be In The Future.";

        /// <summary>Date To is before Date From.</summary>
        public const string FormationDateOrder = "Date To Cannot Be Before Date From.";

        /// <summary>The place of a formation row is too long.</summary>
        public const string FormationPlaceTooLong = "Place Must Be 150 Characters Or Fewer.";

        /// <summary>The photo upload has no file.</summary>
        public const string PhotoRequired = "A Photo Is Required.";

        /// <summary>The photo is larger than the limit.</summary>
        public const string PhotoTooLarge = "Photo Must Be 1 MB Or Smaller.";

        /// <summary>The photo is not a PNG or JPEG image.</summary>
        public const string PhotoInvalidType = "Photo Must Be A PNG Or JPEG Image.";

        /// <summary>The person identifier is missing.</summary>
        public const string PersonInvalid = "The Selected Person Is Not Valid.";

        /// <summary>The signature was stored.</summary>
        public const string SignatureUploaded = "Signature Uploaded Successfully.";

        /// <summary>The signature was removed.</summary>
        public const string SignatureRemoved = "Signature Removed Successfully.";

        /// <summary>The signature upload has no file.</summary>
        public const string SignatureRequired = "A Signature Image Is Required.";

        /// <summary>The signature image is larger than the limit.</summary>
        public const string SignatureTooLarge = "Signature Must Be 1 MB Or Smaller.";

        /// <summary>The signature image is not a PNG or JPEG image.</summary>
        public const string SignatureInvalidType = "Signature Must Be A PNG Or JPEG Image.";

        /// <summary>A Member (role 10) asked for an own signature; members never have one.</summary>
        public const string SignatureNotForMembers = "A Member Cannot Have A Signature.";

        /// <summary>The account identifier of a signature upload is missing.</summary>
        public const string SignatureUserInvalid = "The Selected User Is Not Valid.";

        /// <summary>Congregations: the congregation of the Add Congregation dialog is missing.</summary>
        public const string CongregationRequired = "Congregation Is Required.";

        /// <summary>Congregations: the arrival date is in the future.</summary>
        public const string ArrivedOnInFuture = "Arrived On Cannot Be In The Future.";

        /// <summary>Congregations and requests: a status filter outside the known values.</summary>
        public const string CongregationStatusInvalid = "Enter A Valid Status.";

        /// <summary>Congregations: the congregation is already present in the diocese (presence -99, request -98).</summary>
        public const string CongregationAlreadyAdded = "Congregation Already Added To The Diocese.";

        /// <summary>Congregations: the master is not live, not active or of the other type (presence -5).</summary>
        public const string CongregationNotAvailable = "The Selected Congregation Is Not Available.";

        /// <summary>Congregations: the province is not a live province of the congregation (presence -6).</summary>
        public const string CongregationProvinceInvalid = "The Selected Province Does Not Belong To The Congregation.";

        /// <summary>Requests: the congregation name is missing.</summary>
        public const string CongregationNameRequired = "Congregation Name Is Required.";

        /// <summary>Requests: the congregation name is longer than the column.</summary>
        public const string CongregationNameTooLong = "Congregation Name Must Be 250 Characters Or Fewer.";

        /// <summary>Requests: the abbreviation is longer than the column.</summary>
        public const string AbbreviationTooLong = "Abbreviation Must Be 20 Characters Or Fewer.";

        /// <summary>Requests: the province name is longer than the column.</summary>
        public const string ProvinceNameTooLong = "Province Name Must Be 150 Characters Or Fewer.";

        /// <summary>Requests: the website is too long or not an http or https address.</summary>
        public const string WebsiteInvalid = "Enter A Valid Website Address Starting With Http Or Https.";

        /// <summary>Requests: the notes are longer than the column.</summary>
        public const string RequestNotesTooLong = "Notes Must Be 1000 Characters Or Fewer.";

        /// <summary>Requests: the canonical right is missing or not 1 Pontifical / 2 Diocesan.</summary>
        public const string CanonicalRightRequired = "Canonical Right Is Required.";

        /// <summary>Requests: the form is missing or not 1 Religious Institute / 2 Society Of Apostolic Life.</summary>
        public const string InstituteFormRequired = "Form Is Required.";

        /// <summary>Requests: a men's request without Clerical or Lay (service check, the type comes from the menu).</summary>
        public const string IsClericalRequired = "Clerical Or Lay Is Required For A Men's Congregation.";

        /// <summary>Requests: Clerical or Lay given for a women's request (service check, procedure -93).</summary>
        public const string IsClericalNotForWomen = "Clerical Or Lay Applies Only To A Men's Congregation.";

        /// <summary>Requests: the request identifier is missing.</summary>
        public const string RequestIdRequired = "Request Id Is Required.";

        /// <summary>Requests: the request was stored.</summary>
        public const string RequestSent = "Request Sent Successfully.";

        /// <summary>Requests: the request was withdrawn.</summary>
        public const string RequestWithdrawn = "Request Withdrawn Successfully.";

        /// <summary>Requests: a pending request of the diocese, type and name exists (-99).</summary>
        public const string RequestAlreadyPending = "A Request For This Congregation Is Already Pending.";

        /// <summary>Requests: the request is no longer pending (-97).</summary>
        public const string RequestNotPending = "This Request Is No Longer Pending.";

        /// <summary>Congregations: the presence still has houses, members, parish links, documents or works (presence -4, scripts 151, 155 and 332).</summary>
        public const string CongregationInUse = "This Congregation Has Houses, Members, Parishes, Documents Or Works And Cannot Be Deleted.";

        /// <summary>Congregations: a withdrawn presence without its date (validator, presence -7).</summary>
        public const string WithdrawnOnRequired = "Withdrawn On Is Required When The Status Is Withdrawn.";

        /// <summary>Congregations: the withdrawal date is in the future.</summary>
        public const string WithdrawnOnInFuture = "Withdrawn On Cannot Be In The Future.";

        /// <summary>Congregations: the agreement ends before it was signed.</summary>
        public const string AgreementDatesInvalid = "Agreement Valid To Cannot Be Before Agreement Signed On.";

        /// <summary>Congregations: the contact name is longer than the column.</summary>
        public const string ContactNameTooLong = "Contact Name Must Be 150 Characters Or Fewer.";

        /// <summary>Congregations and houses: a phone number longer than the column.</summary>
        public const string PhoneTooLong = "Phone Must Be 20 Characters Or Fewer.";

        /// <summary>Congregations, houses, works and absences: a phone number with a character other than digits, spaces, +, (, ), - and dots.</summary>
        public const string PhoneInvalid = "Enter A Valid Phone Number.";

        /// <summary>Houses: the house name is missing.</summary>
        public const string HouseNameRequired = "House Name Is Required.";

        /// <summary>Houses: the house name is longer than the column.</summary>
        public const string HouseNameTooLong = "House Name Must Be 200 Characters Or Fewer.";

        /// <summary>Houses: the house type is missing.</summary>
        public const string HouseTypeRequired = "House Type Is Required.";

        /// <summary>Houses: the house type is not an active type (house -6).</summary>
        public const string HouseTypeInvalid = "The Selected House Type Is Not Valid.";

        /// <summary>Houses: a live house of the congregation has the name (house -99).</summary>
        public const string HouseNameExists = "A House With This Name Already Exists In This Congregation.";

        /// <summary>Houses and parish links: the parish is not a live parish of the diocese (-5).</summary>
        public const string ParishNotInDiocese = "The Selected Parish Is Not In The Diocese.";

        /// <summary>Houses: the closing date is before the establishment date (house -7).</summary>
        public const string HouseClosedBeforeEstablished = "Closed On Cannot Be Before Established On.";

        /// <summary>Houses: the establishment date is in the future.</summary>
        public const string EstablishedOnInFuture = "Established On Cannot Be In The Future.";

        /// <summary>Houses: the date of the bishop's consent is in the future.</summary>
        public const string BishopConsentOnInFuture = "Bishop Consent On Cannot Be In The Future.";

        /// <summary>Houses: the zip code is longer than the column.</summary>
        public const string HouseZipTooLong = "Zip Code Must Be 10 Characters Or Fewer.";

        /// <summary>Parish links: the parish is missing.</summary>
        public const string ParishRequired = "Parish Is Required.";

        /// <summary>Parish links: the link kind is not Serves In or Entrusted.</summary>
        public const string LinkKindInvalid = "Select A Valid Link.";

        /// <summary>Parish links: the start date is missing.</summary>
        public const string StartedOnRequired = "Started On Is Required.";

        /// <summary>Parish links: the agreement ends before the link started.</summary>
        public const string AgreementBeforeStart = "Agreement Valid To Cannot Be Before Started On.";

        /// <summary>Parish links: an agreement date on a Serves In link.</summary>
        public const string AgreementOnlyEntrusted = "Agreement Valid To Applies Only To An Entrusted Parish.";

        /// <summary>Parish links: Entrusted on a women's congregation (parish -8).</summary>
        public const string EntrustedMenOnly = "Only A Men's Congregation Can Be Entrusted With A Parish.";

        /// <summary>Parish links: the presence already has an open link to the parish (parish -99).</summary>
        public const string ParishAlreadyLinked = "This Congregation Is Already Linked To The Parish.";

        /// <summary>Parish links: the parish is already entrusted to a congregation (parish -98).</summary>
        public const string ParishAlreadyEntrusted = "This Parish Is Already Entrusted To A Congregation.";

        /// <summary>Parish links: the link has already ended (parish -97).</summary>
        public const string ParishLinkAlreadyEnded = "This Parish Link Has Already Ended.";

        /// <summary>Parish links: the dates of an insert or update are not in order (parish -7).</summary>
        public const string ParishLinkDatesInvalid = "The Dates Of The Parish Link Are Not In Order.";

        /// <summary>Parish links: the end date is missing.</summary>
        public const string EndedOnRequired = "Ended On Is Required.";

        /// <summary>Parish links: the end date is before the start date (end -7).</summary>
        public const string EndedOnBeforeStart = "Ended On Cannot Be Before Started On.";

        /// <summary>Parish links: the link was ended.</summary>
        public const string ParishLinkEnded = "Parish Link Ended Successfully.";

        /// <summary>Documents: the document type is missing.</summary>
        public const string DocumentTypeRequired = "Document Type Is Required.";

        /// <summary>Documents: the document type is not an active type (document -6).</summary>
        public const string DocumentTypeInvalid = "The Selected Document Type Is Not Valid.";

        /// <summary>Documents: the title is missing.</summary>
        public const string DocumentTitleRequired = "Title Is Required.";

        /// <summary>Documents: the title is longer than the column.</summary>
        public const string DocumentTitleTooLong = "Title Must Be 200 Characters Or Fewer.";

        /// <summary>Documents: the valid-to date is before the document date (validator, document -7).</summary>
        public const string DocumentValidToBeforeDate = "Valid To Cannot Be Before The Document Date.";

        /// <summary>Documents: the house is not a live house of the congregation (document -5).</summary>
        public const string DocumentHouseInvalid = "The Selected House Does Not Belong To The Congregation.";

        /// <summary>Documents: no file was sent.</summary>
        public const string DocumentFileRequired = "Choose A File To Upload.";

        /// <summary>Documents: the file is larger than 5 MB.</summary>
        public const string DocumentFileTooLarge = "The File Must Be 5 MB Or Smaller.";

        /// <summary>Documents: the file is not a PDF, JPEG or PNG by its extension and its first bytes.</summary>
        public const string DocumentFileInvalidType = "The File Must Be A PDF, JPEG Or PNG.";

        /// <summary>Documents: the client file name is longer than the column.</summary>
        public const string DocumentFileNameTooLong = "File Name Must Be 255 Characters Or Fewer.";

        /// <summary>Members: neither or both of a religious person and a pastor were sent.</summary>
        public const string MemberPersonRequired = "Person Is Required.";

        /// <summary>Members: the person is not a live person or pastor of the diocese (member -5).</summary>
        public const string MemberPersonInvalid = "The Selected Person Is Not In The Diocese.";

        /// <summary>Members: the person is not of the menu's type, or a pastor on a women's congregation (member -6).</summary>
        public const string MemberPersonTypeInvalid = "The Selected Person Cannot Be A Member Of This Congregation.";

        /// <summary>Members: the person is already a member of a congregation (member -99).</summary>
        public const string MemberAlreadyExists = "This Person Is Already A Member Of A Congregation.";

        /// <summary>Members: the entry and profession dates are not in order (member -7).</summary>
        public const string MemberDatesInvalid = "The Entry And Profession Dates Are Not In Order.";

        /// <summary>Members: the first profession is before the entry.</summary>
        public const string FirstProfessionBeforeEntry = "First Profession Date Cannot Be Before Entry Date.";

        /// <summary>Members: the perpetual profession is before the first profession.</summary>
        public const string PerpetualProfessionBeforeFirst = "Perpetual Profession Date Cannot Be Before First Profession Date.";

        /// <summary>Members: the perpetual profession is before the entry.</summary>
        public const string PerpetualProfessionBeforeEntry = "Perpetual Profession Date Cannot Be Before Entry Date.";

        /// <summary>Members: the entry date is in the future.</summary>
        public const string EntryDateInFuture = "Entry Date Cannot Be In The Future.";

        /// <summary>Members: the first profession date is in the future.</summary>
        public const string FirstProfessionInFuture = "First Profession Date Cannot Be In The Future.";

        /// <summary>Members: the perpetual profession date is in the future.</summary>
        public const string PerpetualProfessionInFuture = "Perpetual Profession Date Cannot Be In The Future.";

        /// <summary>Members: the status date is in the future.</summary>
        public const string StatusDateInFuture = "Status Date Cannot Be In The Future.";

        /// <summary>Members: the status is not 1 to 7.</summary>
        public const string MemberStatusInvalid = "Select A Valid Status.";

        /// <summary>Members: the notes are longer than the column.</summary>
        public const string MemberNotesTooLong = "Notes Must Be 2000 Characters Or Fewer.";

        /// <summary>Houses: the house has current residents (house -4, script 304).</summary>
        public const string HouseHasResidents = "This House Has Current Residents And Cannot Be Deleted.";

        /// <summary>Assignments and absences: the member is missing.</summary>
        public const string MemberRequired = "Member Is Required.";

        /// <summary>Assignments: the kind is not 1, 2, 4, 5 or 6 (3 Parish Institution is retired, phase IN1).</summary>
        public const string AssignmentKindInvalid = "Select A Valid Assignment Kind.";

        /// <summary>Assignments: the target of the kind is missing (house, parish institution, parish or place name).</summary>
        public const string AssignmentPlaceRequired = "Place Is Required.";

        /// <summary>Assignments: a target column of another kind was sent.</summary>
        public const string AssignmentPlaceMismatch = "Only The Place Of The Selected Kind Can Be Given.";

        /// <summary>Assignments: the target is not valid for the kind or not in the diocese (assignment -5).</summary>
        public const string AssignmentPlaceInvalid = "The Selected Place Is Not Valid For This Congregation.";

        /// <summary>Assignments: the place name is longer than the column.</summary>
        public const string PlaceNameTooLong = "Place Name Must Be 200 Characters Or Fewer.";

        /// <summary>Assignments: the role is missing.</summary>
        public const string RoleRequired = "Role Is Required.";

        /// <summary>Assignments (kind 2 Institution, IN32): the job role of the institution is missing.</summary>
        public const string AssignmentJobRoleRequired = "Job Role Is Required.";

        /// <summary>Assignments (kind 2 Institution): the job role is not an active job role of the chosen institution (assignment -8).</summary>
        public const string AssignmentJobRoleInvalid = "The Selected Job Role Is Not A Role Of This Institution.";

        /// <summary>Assignments (kind 2 Institution, IN25): the member already holds the job role in the institution (assignment -96, approval -3).</summary>
        public const string AssignmentStaffExists = "This Member Already Holds This Job Role In This Institution.";

        /// <summary>Job role options of the assignment dialog: the institution is missing.</summary>
        public const string AssignmentInstitutionRequired = "Institution Is Required.";

        /// <summary>Assignments: the role does not fit the kind, or Other has no note (assignment -6).</summary>
        public const string AssignmentRoleInvalid = "The Selected Role Is Not Valid For This Assignment.";

        /// <summary>Assignments: the role Other without a note.</summary>
        public const string RoleNoteRequired = "Role Note Is Required For The Role Other.";

        /// <summary>Assignments: the role note is longer than the column.</summary>
        public const string RoleNoteTooLong = "Role Note Must Be 100 Characters Or Fewer.";

        /// <summary>Assignments and absences: the start date is missing.</summary>
        public const string StartDateRequired = "Start Date Is Required.";

        /// <summary>Assignments: a temporary assignment without its expected end.</summary>
        public const string ExpectedEndDateRequired = "Expected End Date Is Required For A Temporary Assignment.";

        /// <summary>Assignments: an expected end on an assignment that is not temporary.</summary>
        public const string ExpectedEndDateOnlyTemporary = "Expected End Date Applies Only To A Temporary Assignment.";

        /// <summary>Assignments: the expected end is before the start.</summary>
        public const string ExpectedEndDateBeforeStart = "Expected End Date Cannot Be Before Start Date.";

        /// <summary>Assignments: the dates are not in order (assignment -7).</summary>
        public const string AssignmentDatesInvalid = "The Dates Of The Assignment Are Not In Order.";

        /// <summary>Assignments: the member already has a current residence (assignment -98).</summary>
        public const string ResidenceExists = "This Member Already Has A Current Residence.";

        /// <summary>Assignments: the assignment has already ended (assignment -97).</summary>
        public const string AssignmentAlreadyEnded = "This Assignment Has Already Ended.";

        /// <summary>Assignments: the end date is missing.</summary>
        public const string EndDateRequired = "End Date Is Required.";

        /// <summary>Assignments: the end date is in the future.</summary>
        public const string EndDateInFuture = "End Date Cannot Be In The Future.";

        /// <summary>Assignments: the end date is before the start (end -7).</summary>
        public const string EndDateBeforeStart = "End Date Cannot Be Before Start Date.";

        /// <summary>Assignments: the assignment was ended.</summary>
        public const string AssignmentEnded = "Assignment Ended Successfully.";

        /// <summary>Assignments and absences: a status filter outside the known values.</summary>
        public const string StatusFilterInvalid = "Select A Valid Status.";

        /// <summary>Assignment and absence lists: neither or both of a congregation and a member were given.</summary>
        public const string PresenceOrMemberRequired = "Congregation Or Member Is Required.";

        /// <summary>Absences: the purpose is missing.</summary>
        public const string PurposeRequired = "Purpose Is Required.";

        /// <summary>Absences: the purpose is not an active purpose (absence -6).</summary>
        public const string PurposeInvalid = "The Selected Purpose Is Not Valid.";

        /// <summary>Absences: the host institution is longer than the column.</summary>
        public const string HostInstitutionTooLong = "Host Institution Must Be 200 Characters Or Fewer.";

        /// <summary>Absences: the address is longer than the column.</summary>
        public const string AddressAbroadTooLong = "Address Must Be 255 Characters Or Fewer.";

        /// <summary>Absences: the contact e-mail is longer than the column.</summary>
        public const string ContactEmailTooLong = "Contact Email Must Be 255 Characters Or Fewer.";

        /// <summary>Absences: the expected return is before the start.</summary>
        public const string ExpectedReturnBeforeStart = "Expected Return Date Cannot Be Before Start Date.";

        /// <summary>Absences: the return is before the start (absence -7, return -7).</summary>
        public const string ReturnBeforeStart = "Return Date Cannot Be Before Start Date.";

        /// <summary>Absences: the return date is missing.</summary>
        public const string ReturnDateRequired = "Return Date Is Required.";

        /// <summary>Absences: the return date is in the future.</summary>
        public const string ReturnDateInFuture = "Return Date Cannot Be In The Future.";

        /// <summary>Absences: the absence overlaps another absence of the member (absence -98).</summary>
        public const string AbsenceOverlaps = "This Absence Overlaps Another Absence Of The Member.";

        /// <summary>Absences: the return has already been recorded (return -97).</summary>
        public const string AbsenceAlreadyReturned = "The Return Has Already Been Recorded.";

        /// <summary>Absences: the return was recorded.</summary>
        public const string ReturnRecorded = "Return Recorded Successfully.";

        /// <summary>Parish view: the congregation type filter is not 1 Men or 2 Women.</summary>
        public const string CongregationTypeInvalid = "The Selected Congregation Type Is Not Valid.";

        /// <summary>Approvals (RC8): an item was approved.</summary>
        public const string ApprovedSuccessfully = "Approved Successfully.";

        /// <summary>Approvals (RC8): an item was declined.</summary>
        public const string DeclinedSuccessfully = "Declined Successfully.";

        /// <summary>Approvals (RC8): the item was already approved or declined (approval -1).</summary>
        public const string ApprovalNotPending = "This Item Is No Longer Pending.";

        /// <summary>Approvals (RC8): a decline without a note (validator, approval -2).</summary>
        public const string ApprovalNoteRequired = "Enter A Note To Decline This Item.";

        /// <summary>Approvals (RC8): the note is longer than its column.</summary>
        public const string ApprovalNoteTooLong = "The Note Must Not Exceed 1000 Characters.";

        /// <summary>Approvals (RC8): the item kind is not 1 Assignment or 2 Parish Link.</summary>
        public const string ApprovalItemKindInvalid = "The Selected Item Kind Is Not Valid.";

        /// <summary>Approvals (RC8): the status filter is not 1 Pending, 2 Approved or 3 Declined.</summary>
        public const string ApprovalStatusInvalid = "The Selected Approval Status Is Not Valid.";

        /// <summary>Approvals (RC8, changed by IN1): the assignment kind filter is not 2, 4 or 5.</summary>
        public const string ApprovalAssignmentKindInvalid = "The Selected Assignment Kind Does Not Need Approval.";

        /// <summary>Read-only switch (RC20): the congregation has an active portal user covering the presence.</summary>
        public const string PortalManagesRecords = "This Congregation Manages These Records In Its Portal.";

        /// <summary>News: the category is not a live system category or one of the diocese.</summary>
        public const string NewsCategoryInvalid = "The Selected Category Is Not Valid.";

        /// <summary>Start of the subject of the news category alert mail; the title of the news item follows.</summary>
        public const string NewsAlertMailSubjectPrefix = "News: ";

        /// <summary>News: the type is not allowed for the portal (Diocese: Vatican or Diocese; Parish: Vatican or Parish).</summary>
        public const string NewsTypeNotAllowed = "The Selected Type Is Not Allowed In This Portal.";

        /// <summary>News: an audience role is not offered by the portal.</summary>
        public const string NewsRoleInvalid = "A Selected Role Is Not Valid.";

        /// <summary>News: a target parish is not a live parish of the diocese, or no parish was chosen without All Parishes.</summary>
        public const string NewsParishInvalid = "Select All Parishes Or At Least One Valid Parish.";

        /// <summary>News: the item already has the most files of the kind.</summary>
        public const string NewsTooManyFiles = "A News Item Holds At Most 20 Gallery Images And 10 Attachments.";

        /// <summary>News: the banner was stored.</summary>
        public const string NewsBannerUploaded = "Banner Uploaded Successfully.";

        /// <summary>News: the banner was removed.</summary>
        public const string NewsBannerRemoved = "Banner Removed Successfully.";

        /// <summary>News: a gallery image or attachment was stored.</summary>
        public const string NewsFileUploaded = "File Uploaded Successfully.";

        /// <summary>News: the item identifier is missing.</summary>
        public const string NewsInvalid = "The Selected News Item Is Not Valid.";

        /// <summary>News: the title is empty.</summary>
        public const string NewsTitleRequired = "Title Is Required.";

        /// <summary>News: the title is too long.</summary>
        public const string NewsTitleTooLong = "Title Must Be 200 Characters Or Fewer.";

        /// <summary>News: the short description is empty.</summary>
        public const string NewsShortDescriptionRequired = "Short Description Is Required.";

        /// <summary>News: the short description is too long.</summary>
        public const string NewsShortDescriptionTooLong = "Short Description Must Be 500 Characters Or Fewer.";

        /// <summary>News: the description is too long after sanitizing.</summary>
        public const string NewsDescriptionTooLong = "Description Must Be 100,000 Characters Or Fewer.";

        /// <summary>News and Events: the description has more than 1,000 characters of text (the tags not counted).</summary>
        public const string NewsDescriptionTextTooLong = "Description Must Be 1,000 Characters Or Fewer.";

        /// <summary>News: no category was chosen.</summary>
        public const string NewsCategoryRequired = "Category Is Required.";

        /// <summary>News: the type is not 1, 2 or 3.</summary>
        public const string NewsTypeInvalid = "Type Is Not Valid.";

        /// <summary>News: the date is empty or not yyyy-MM-dd.</summary>
        public const string NewsDateInvalid = "News Date Is Required And Must Be A Valid Date.";

        /// <summary>News: the time is not HH:mm.</summary>
        public const string NewsTimeInvalid = "News Time Must Be A Valid Time.";

        /// <summary>News: the author is too long.</summary>
        public const string NewsAuthorTooLong = "Author Must Be 150 Characters Or Fewer.";

        /// <summary>News: the video link is not an absolute http or https link of at most 500 characters.</summary>
        public const string NewsVideoUrlInvalid = "Video URL Must Be A Valid Http Or Https Link Of At Most 500 Characters.";

        /// <summary>News: the source link is not an absolute http or https link of at most 500 characters.</summary>
        public const string NewsSourceUrlInvalid = "Source URL Must Be A Valid Http Or Https Link Of At Most 500 Characters.";

        /// <summary>News: the status is not 1, 2 or 3.</summary>
        public const string NewsStatusInvalid = "Status Is Not Valid.";

        /// <summary>News: the publish instant is empty.</summary>
        public const string NewsPublishAtRequired = "Publish At Is Required.";

        /// <summary>News: the expiry instant is not after the publish instant.</summary>
        public const string NewsExpiresAtBeforePublishAt = "Expires At Must Be After Publish At.";

        /// <summary>News: more than 10 tags.</summary>
        public const string NewsTooManyTags = "A News Item Holds At Most 10 Tags.";

        /// <summary>News: a tag is empty or too long.</summary>
        public const string NewsTagInvalid = "Each Tag Must Be 1 To 50 Characters.";

        /// <summary>News: a tag is listed twice.</summary>
        public const string NewsTagDuplicate = "Each Tag Can Be Added Only Once.";

        /// <summary>News: a role is not a positive id or is listed twice.</summary>
        public const string NewsRolesInvalid = "Each Role Must Be A Valid Selection Chosen Once.";

        /// <summary>News: a parish is not a positive id or is listed twice.</summary>
        public const string NewsParishesInvalid = "Each Parish Must Be A Valid Selection Chosen Once.";

        /// <summary>News: a diocese item has no parish and is not for all parishes.</summary>
        public const string NewsParishesRequired = "Select All Parishes Or At Least One Parish.";

        /// <summary>News: a list filter is out of range.</summary>
        public const string NewsFilterInvalid = "A Filter Value Is Not Valid.";

        /// <summary>News: the upload has no file.</summary>
        public const string NewsFileRequired = "A File Is Required.";

        /// <summary>News: the file name is too long.</summary>
        public const string NewsFileNameTooLong = "File Name Must Be 255 Characters Or Fewer.";

        /// <summary>News: the kind of a file is not 1 or 2.</summary>
        public const string NewsFileKindInvalid = "File Kind Is Not Valid.";

        /// <summary>News: a banner or gallery image is larger than 5 MB.</summary>
        public const string NewsImageTooLarge = "Image Must Be 5 MB Or Smaller.";

        /// <summary>News: a banner or gallery image is not a PNG or JPEG by its content.</summary>
        public const string NewsImageInvalidType = "Image Must Be A PNG Or JPEG Image.";

        /// <summary>News: an attachment is larger than 10 MB.</summary>
        public const string NewsAttachmentTooLarge = "Attachment Must Be 10 MB Or Smaller.";

        /// <summary>News: an attachment is not a PDF by its content.</summary>
        public const string NewsAttachmentInvalidType = "Attachment Must Be A PDF File.";

        /// <summary>News: a finished event was converted into a draft news item.</summary>
        public const string NewsConvertedFromEvent = "Converted To News Successfully.";

        /// <summary>News: a finished event was converted into a draft news item, but a banner, image or flyer of the event could not be copied.</summary>
        public const string NewsConvertedFilesSkipped = "Converted To News Successfully. Some Files Of The Event Could Not Be Copied.";

        /// <summary>News: a live news item made from the event already exists.</summary>
        public const string NewsEventAlreadyConverted = "This Event Was Already Converted To News.";

        /// <summary>News: the event to convert is not Published.</summary>
        public const string NewsEventNotPublished = "Only A Published Event Can Be Converted To News.";

        /// <summary>News: the event to convert has not finished yet.</summary>
        public const string NewsEventNotFinished = "Only A Finished Event Can Be Converted To News.";

        // Events (script 161). The texts Events shares with News (Title, Short Description, Description, Category, Status, Publish At, Expires At, the audience, the
        // filters, the file name, the image and the upload outcomes) are the News constants above, which name no feature.

        /// <summary>Events: the event identifier is missing.</summary>
        public const string ChurchEventInvalid = "The Selected Event Is Not Valid.";

        /// <summary>Events: the start date is empty or not yyyy-MM-dd.</summary>
        public const string ChurchEventStartDateInvalid = "Start Date Is Required And Must Be A Valid Date.";

        /// <summary>Events: the end date is empty or not yyyy-MM-dd.</summary>
        public const string ChurchEventEndDateInvalid = "End Date Is Required And Must Be A Valid Date.";

        /// <summary>Events: the end date is before the start date.</summary>
        public const string ChurchEventEndDateBeforeStartDate = "End Date Must Be On Or After Start Date.";

        /// <summary>Events: the end date is more than 31 days after the start date.</summary>
        public const string ChurchEventTooLong = "An Event Can Last At Most 31 Days.";

        /// <summary>Events: the start time is not HH:mm.</summary>
        public const string ChurchEventTimeFromInvalid = "Time From Must Be A Valid Time.";

        /// <summary>Events: the end time is not HH:mm.</summary>
        public const string ChurchEventTimeToInvalid = "Time To Must Be A Valid Time.";

        /// <summary>Events: on a one-day event the end time is not after the start time.</summary>
        public const string ChurchEventTimeToBeforeTimeFrom = "Time To Must Be After Time From.";

        /// <summary>Events: the schedule note is too long.</summary>
        public const string ChurchEventScheduleNoteTooLong = "Schedule Note Must Be 200 Characters Or Fewer.";

        /// <summary>Events: the venue name is too long.</summary>
        public const string ChurchEventVenueNameTooLong = "Venue Name Must Be 200 Characters Or Fewer.";

        /// <summary>Events: the address is too long.</summary>
        public const string ChurchEventAddressTooLong = "Address Must Be 500 Characters Or Fewer.";

        /// <summary>Events: the map link is not an absolute http or https link of at most 500 characters.</summary>
        public const string ChurchEventMapUrlInvalid = "Map URL Must Be A Valid Http Or Https Link Of At Most 500 Characters.";

        /// <summary>Events: the online meeting link is not an absolute http or https link of at most 500 characters.</summary>
        public const string ChurchEventOnlineMeetingUrlInvalid = "Online Meeting URL Must Be A Valid Http Or Https Link Of At Most 500 Characters.";

        /// <summary>Events: the recurrence is not 0, 1, 2 or 3.</summary>
        public const string ChurchEventRecurrenceInvalid = "Recurrence Is Not Valid.";

        /// <summary>Events: a repeating event has no repeat end.</summary>
        public const string ChurchEventRecurrenceUntilRequired = "Repeat Until Is Required For A Repeating Event.";

        /// <summary>Events: the repeat end is not yyyy-MM-dd.</summary>
        public const string ChurchEventRecurrenceUntilInvalid = "Repeat Until Must Be A Valid Date.";

        /// <summary>Events: the repeat end is not after the start date or more than one year after it.</summary>
        public const string ChurchEventRecurrenceUntilOutOfRange = "Repeat Until Must Be After Start Date And At Most One Year After It.";

        /// <summary>Events: the registration link is not an absolute http or https link of at most 500 characters.</summary>
        public const string ChurchEventRegistrationUrlInvalid = "Registration URL Must Be A Valid Http Or Https Link Of At Most 500 Characters.";

        /// <summary>Events: the registration deadline is not yyyy-MM-dd.</summary>
        public const string ChurchEventRegistrationDeadlineInvalid = "Registration Deadline Must Be A Valid Date.";

        /// <summary>Events: the registration deadline is after the start date.</summary>
        public const string ChurchEventRegistrationDeadlineAfterStartDate = "Registration Deadline Must Not Be After Start Date.";

        /// <summary>Events: the cost text is too long.</summary>
        public const string ChurchEventCostInfoTooLong = "Cost Must Be 500 Characters Or Fewer.";

        /// <summary>Events: the contact name is too long.</summary>
        public const string ChurchEventContactNameTooLong = "Contact Name Must Be 150 Characters Or Fewer.";

        /// <summary>Events: the contact e-mail is not a valid address of at most 256 characters.</summary>
        public const string ChurchEventContactEmailInvalid = "Contact Email Must Be A Valid Email Address Of At Most 256 Characters.";

        /// <summary>Events: the contact phone is too long.</summary>
        public const string ChurchEventContactPhoneTooLong = "Contact Phone Must Be 30 Characters Or Fewer.";

        /// <summary>Events: the event already has 20 gallery images.</summary>
        public const string ChurchEventTooManyImages = "An Event Holds At Most 20 Gallery Images.";

        /// <summary>Events: the flyer is larger than 10 MB.</summary>
        public const string ChurchEventFlyerTooLarge = "Flyer Must Be 10 MB Or Smaller.";

        /// <summary>Events: the flyer is not a PNG, JPEG or PDF by its content.</summary>
        public const string ChurchEventFlyerInvalidType = "Flyer Must Be A PNG Or JPEG Image Or A PDF File.";

        /// <summary>Events: the first day of the calendar is empty or not yyyy-MM-dd.</summary>
        public const string ChurchEventFromDateInvalid = "From Date Is Required And Must Be A Valid Date.";

        /// <summary>Events: the last day of the calendar is empty or not yyyy-MM-dd.</summary>
        public const string ChurchEventToDateInvalid = "To Date Is Required And Must Be A Valid Date.";

        /// <summary>Events: the last day of the calendar is before the first day.</summary>
        public const string ChurchEventToDateBeforeFromDate = "To Date Must Be On Or After From Date.";

        /// <summary>Events: the calendar range is longer than 62 days.</summary>
        public const string ChurchEventCalendarRangeTooLong = "The Calendar Range Can Be At Most 62 Days.";

        // Newsletter (script 163). The texts Newsletter shares with News (Title, Short Description, Status, Publish At, Expires At, the audience, the filters, the file name and
        // the upload outcomes) are the News constants above, which name no feature; the texts below are those of the frontend validator, word for word.

        /// <summary>Newsletter: the newsletter identifier is missing.</summary>
        public const string NewsletterInvalid = "The Selected Newsletter Is Not Valid.";

        /// <summary>Newsletter: no publication was chosen.</summary>
        public const string NewsletterPublicationRequired = "Publication Is Required.";

        /// <summary>Newsletter: the publication is not a live system publication or one of the diocese.</summary>
        public const string NewsletterPublicationInvalid = "The Selected Publication Is Not Valid.";

        /// <summary>Newsletter: the issue period is too long.</summary>
        public const string NewsletterIssuePeriodTooLong = "Issue Period Must Be 100 Characters Or Fewer.";

        /// <summary>Newsletter: the issue date is empty or not yyyy-MM-dd.</summary>
        public const string NewsletterIssueDateInvalid = "Issue Date Is Required And Must Be A Valid Date.";

        /// <summary>Newsletter: the source type is not 1 or 2.</summary>
        public const string NewsletterSourceTypeInvalid = "Source Type Is Not Valid.";

        /// <summary>Newsletter: an External Link newsletter has no link.</summary>
        public const string NewsletterExternalUrlRequired = "External Link Is Required For An External Link Newsletter.";

        /// <summary>Newsletter: the external link is not an absolute http or https link of at most 500 characters.</summary>
        public const string NewsletterExternalUrlInvalid = "External Link Must Be A Valid Http Or Https Link Of At Most 500 Characters.";

        /// <summary>Newsletter: a Published File newsletter has no issue file yet.</summary>
        public const string NewsletterFileRequiredToPublish = "Upload The Newsletter File Before Publishing.";

        /// <summary>Newsletter: the issue file of a Published File newsletter cannot be removed (only replaced).</summary>
        public const string NewsletterPublishedFileRequired = "The File Of A Published Newsletter Can Be Replaced But Not Removed.";

        /// <summary>Newsletter: the issue file is larger than 10 MB.</summary>
        public const string NewsletterFileTooLarge = "Newsletter File Must Be 10 MB Or Smaller.";

        /// <summary>Newsletter: the issue file is not a PDF, PNG or JPEG by its content.</summary>
        public const string NewsletterFileInvalidType = "Newsletter File Must Be A PDF, PNG Or JPEG File.";

        /// <summary>Newsletter: the cover is larger than 5 MB.</summary>
        public const string NewsletterCoverTooLarge = "Cover Must Be 5 MB Or Smaller.";

        /// <summary>Newsletter: the cover is not a PNG or JPEG by its content.</summary>
        public const string NewsletterCoverInvalidType = "Cover Must Be A PNG Or JPEG Image.";

        /// <summary>Newsletter: the cover was stored.</summary>
        public const string NewsletterCoverUploaded = "Cover Uploaded Successfully.";

        /// <summary>Newsletter: the cover was removed.</summary>
        public const string NewsletterCoverRemoved = "Cover Removed Successfully.";

        /// <summary>Newsletter: the year filter is out of range.</summary>
        public const string NewsletterYearInvalid = "Year Is Not Valid.";

        // Circulars (script 165). The texts Circulars shares with News and Newsletter (Title, Short Description, Category, Issue Date, Status, Publish At, Expires At, the audience,
        // the filters, the year, the file name and the upload outcome) are the constants above; the texts below are those of the frontend validator, word for word.

        /// <summary>Circulars: the circular identifier is missing.</summary>
        public const string CircularInvalid = "The Selected Circular Is Not Valid.";

        /// <summary>Circulars: the circular number is too long.</summary>
        public const string CircularNumberTooLong = "Circular Number Must Be 50 Characters Or Fewer.";

        /// <summary>Circulars: the circular number holds a character other than a letter, a digit, a space or . - /.</summary>
        public const string CircularNumberInvalid = "Circular Number Can Hold Only Letters, Digits, Spaces And . - /";

        /// <summary>Circulars: no issuer was chosen.</summary>
        public const string CircularIssuedByRequired = "Issued By Is Required.";

        /// <summary>Circulars: the content is too long after sanitizing.</summary>
        public const string CircularContentTooLong = "Content Must Be 100,000 Characters Or Fewer.";

        /// <summary>Circulars: the content has more than 1,000 characters of text (the tags not counted).</summary>
        public const string CircularContentTextTooLong = "Content Must Be 1,000 Characters Or Fewer.";

        /// <summary>Circulars: the read-out instruction is too long.</summary>
        public const string CircularReadOutInstructionTooLong = "Read-Out Instruction Must Be 300 Characters Or Fewer.";

        /// <summary>Circulars: the effective date is not yyyy-MM-dd.</summary>
        public const string CircularEffectiveDateInvalid = "Effective Date Must Be A Valid Date.";

        /// <summary>Circulars: the effective date is before the issue date.</summary>
        public const string CircularEffectiveDateBeforeIssueDate = "Effective Date Must Be On Or After Issue Date.";

        /// <summary>Circulars: acknowledgment is required without a due date.</summary>
        public const string CircularDueDateRequired = "Acknowledgment Due Date Is Required When Acknowledgment Is Required.";

        /// <summary>Circulars: the acknowledgment due date is not yyyy-MM-dd.</summary>
        public const string CircularDueDateInvalid = "Acknowledgment Due Date Must Be A Valid Date.";

        /// <summary>Circulars: the acknowledgment due date is before the issue date.</summary>
        public const string CircularDueDateBeforeIssueDate = "Acknowledgment Due Date Must Be On Or After Issue Date.";

        /// <summary>Circulars: the circular file is not a PDF by its content.</summary>
        public const string CircularFileInvalidType = "Circular File Must Be A PDF File.";

        /// <summary>Circulars: the circular file is larger than 10 MB.</summary>
        public const string CircularFileTooLarge = "Circular File Must Be 10 MB Or Smaller.";

        /// <summary>Circulars: an attachment is not a PDF, PNG or JPEG by its content.</summary>
        public const string CircularAttachmentInvalidType = "Attachment Must Be A PDF, PNG Or JPEG File.";

        /// <summary>Circulars: an attachment is larger than 10 MB.</summary>
        public const string CircularAttachmentTooLarge = "Attachment Must Be 10 MB Or Smaller.";

        /// <summary>Circulars: the circular already holds 10 attachments.</summary>
        public const string CircularTooManyAttachments = "A Circular Holds At Most 10 Attachments.";

        /// <summary>Circulars: a Published circular has no circular file yet.</summary>
        public const string CircularFileRequiredToPublish = "Upload The Circular File Before Publishing.";

        /// <summary>Circulars: the circular file of a Published or Withdrawn circular cannot be removed (only replaced).</summary>
        public const string CircularPublishedFileRequired = "The File Of A Published Circular Can Be Replaced But Not Removed.";

        /// <summary>Circulars: the number is used by a live circular of the same owner.</summary>
        public const string CircularNumberUsed = "This Circular Number Is Already Used.";

        /// <summary>Circulars: the parish has already acknowledged the circular.</summary>
        public const string CircularAlreadyAcknowledged = "This Circular Is Already Acknowledged.";

        /// <summary>Circulars: the circular cannot be acknowledged (a parish circular, no acknowledgment required, or withdrawn).</summary>
        public const string CircularNotAcknowledgeable = "This Circular Cannot Be Acknowledged.";

        /// <summary>Circulars: the parish acknowledged the circular.</summary>
        public const string CircularAcknowledged = "Acknowledged Successfully.";

        /// <summary>Circulars: the issuer is not a live system issuer or one of the diocese.</summary>
        public const string CircularIssuerInvalid = "The Selected Issuer Is Not Valid.";

        /// <summary>Circulars: the language is not an active language.</summary>
        public const string CircularLanguageInvalid = "The Selected Language Is Not Valid.";

        /// <summary>Circulars: the circular to supersede is not a live circular of the owner, is already superseded, or would make a cycle.</summary>
        public const string CircularSupersedesInvalid = "The Selected Circular Cannot Be Superseded By This Circular.";

        /// <summary>Circulars: the status change is not a withdraw of a Published circular or a republish of a Withdrawn one.</summary>
        public const string CircularStatusChangeInvalid = "Only A Published Circular Can Be Withdrawn And Only A Withdrawn Circular Can Be Republished.";

        /// <summary>The CFR launch cannot run because the CfrSync section of appsettings is incomplete.</summary>
        public const string CfrLaunchNotConfigured = "CFR Launch Is Not Configured.";

        /// <summary>Institutions: the name is missing.</summary>
        public const string InstitutionNameRequired = "Name Is Required.";

        /// <summary>Institutions: the name is longer than the column.</summary>
        public const string InstitutionNameTooLong = "Name Must Be 200 Characters Or Fewer.";

        /// <summary>Institutions: the code is longer than the column.</summary>
        public const string InstitutionCodeTooLong = "Code Must Be 20 Characters Or Fewer.";

        /// <summary>Institutions: no type is chosen.</summary>
        public const string InstitutionTypeRequired = "Type Is Required.";

        /// <summary>Institutions: the type is not an active type (institution -6, import -6).</summary>
        public const string InstitutionTypeInvalid = "The Selected Type Is Not Valid.";

        /// <summary>Institutions: the owner kind or owner is not one the signed-in portal may give (validator, institution -3 on insert, import -3).</summary>
        public const string InstitutionOwnerInvalid = "Select A Valid Owner.";

        /// <summary>Institutions: the signed-in portal (diocese, parish or congregation) does not own the institution (institution -3, supporting parish -3; decision IN6).</summary>
        public const string InstitutionNotOwned = "This Institution Belongs To Another Owner And Can Only Be Viewed.";

        /// <summary>Institutions: the parish is not a live parish of the diocese (institution -5, supporting parish -5).</summary>
        public const string InstitutionParishInvalid = "The Selected Parish Is Not Valid For This Diocese.";

        /// <summary>The congregation is not present (no active presence) in the diocese chosen for its institution (decision IN23).</summary>
        public const string InstitutionCongregationNotPresent = "Add The Congregation To This Diocese First.";

        /// <summary>Institutions: an Independent Catholic institution has no recognition date (validator, institution -8, import -8).</summary>
        public const string InstitutionRecognitionRequired = "Catholic Recognition On Is Required For An Independent Catholic Institution.";

        /// <summary>Institutions: the established date is in the future.</summary>
        public const string InstitutionEstablishedOnInFuture = "Established On Cannot Be In The Future.";

        /// <summary>Institutions: the recognition date is in the future.</summary>
        public const string InstitutionRecognitionOnInFuture = "Catholic Recognition On Cannot Be In The Future.";

        /// <summary>Institutions: an Admin e-mail without the Admin's names (validator, institution -10, import -10).</summary>
        public const string InstitutionAdminNameRequired = "Admin First Name And Last Name Are Required When An Admin Email Is Given.";

        /// <summary>Institutions: an Admin name is longer than the column.</summary>
        public const string InstitutionAdminNameTooLong = "Admin Name Must Be 100 Characters Or Fewer.";

        /// <summary>Institutions: a live institution of the diocese has the name (institution -99, import -99).</summary>
        public const string InstitutionNameExists = "An Institution With This Name Already Exists In This Diocese.";

        /// <summary>Institutions: the institution has current staff other than its Admin (institution -4).</summary>
        public const string InstitutionHasStaff = "This Institution Has Current Staff And Cannot Be Deleted. Close It Instead.";

        /// <summary>Institutions: the closing date is before the established date (institution -7).</summary>
        public const string InstitutionClosedBeforeEstablished = "Closed On Cannot Be Before Established On.";

        /// <summary>Institutions: close of a closed institution (institution -9 on close).</summary>
        public const string InstitutionAlreadyClosed = "This Institution Is Already Closed.";

        /// <summary>Institutions: reopen of an open institution (institution -9 on reopen).</summary>
        public const string InstitutionNotClosed = "This Institution Is Not Closed.";

        /// <summary>Institutions: the closing date is missing.</summary>
        public const string InstitutionClosedOnRequired = "Closed On Is Required.";

        /// <summary>Institutions: the closing date is in the future.</summary>
        public const string InstitutionClosedOnInFuture = "Closed On Cannot Be In The Future.";

        /// <summary>Institutions: the closing reason is longer than the column.</summary>
        public const string InstitutionClosedReasonTooLong = "Reason Must Be 500 Characters Or Fewer.";

        /// <summary>Institutions: the close was done.</summary>
        public const string InstitutionClosed = "Closed Successfully.";

        /// <summary>Institutions: the reopen was done.</summary>
        public const string InstitutionReopened = "Reopened Successfully.";

        /// <summary>Institutions: the similar-name check got no name.</summary>
        public const string InstitutionSimilarNameRequired = "Name Is Required.";

        /// <summary>Institutions: the Institution portal access of the Admin (or of a staff member) was revoked (Institutions IN2, security review).</summary>
        public const string InstitutionAdminRevoked = "Access Revoked Successfully.";

        /// <summary>Institutions: nothing to revoke: the person has no Institution portal access (revoke -12).</summary>
        public const string InstitutionAdminNoAccess = "This Person Has No Institution Portal Access.";

        /// <summary>Institutions: a closed or inactive institution cannot get a new Admin (replace -9).</summary>
        public const string InstitutionAdminInstitutionClosed = "Reopen This Institution Before Naming A New Admin.";

        /// <summary>Institutions: the new Admin already holds the Admin job role in the institution (replace -13).</summary>
        public const string InstitutionAdminIsStaff = "This Person Already Holds This Job Role In This Institution.";

        /// <summary>Institutions: the new Admin needs a first name, a last name and an e-mail (validator, replace -10).</summary>
        public const string InstitutionAdminRequired = "Admin First Name, Last Name And Email Are Required.";

        /// <summary>Supporting parishes: the start date is missing.</summary>
        public const string SupportStartedOnRequired = "Started On Is Required.";

        /// <summary>Supporting parishes: the start date is in the future.</summary>
        public const string SupportStartedOnInFuture = "Started On Cannot Be In The Future.";

        /// <summary>Supporting parishes: the end date is missing.</summary>
        public const string SupportEndedOnRequired = "Ended On Is Required.";

        /// <summary>Supporting parishes: the end date is in the future.</summary>
        public const string SupportEndedOnInFuture = "Ended On Cannot Be In The Future.";

        /// <summary>Supporting parishes: the end date is before the start date (supporting parish -7).</summary>
        public const string SupportEndedBeforeStarted = "Ended On Cannot Be Before Started On.";

        /// <summary>Supporting parishes: the notes are longer than the column.</summary>
        public const string SupportNotesTooLong = "Notes Must Be 500 Characters Or Fewer.";

        /// <summary>Supporting parishes: the parish owns the institution (supporting parish -6).</summary>
        public const string SupportingParishIsOwner = "The Owner Parish Cannot Be A Supporting Parish.";

        /// <summary>Supporting parishes: an open link to the parish exists (supporting parish -99).</summary>
        public const string SupportingParishExists = "This Parish Already Supports This Institution.";

        /// <summary>Supporting parishes: the end was done.</summary>
        public const string SupportEnded = "Ended Successfully.";

        /// <summary>Institutions import: no file was sent.</summary>
        public const string ImportFileRequired = "File Is Required.";

        /// <summary>Institutions import: the file is empty.</summary>
        public const string ImportFileEmpty = "File Is Empty.";

        /// <summary>Institutions import: the file is larger than InstitutionImportLimits.MaxFileBytes.</summary>
        public const string ImportFileTooLarge = "File Must Be At Most 2 MB.";

        /// <summary>Institutions import: the file is not an .xlsx workbook.</summary>
        public const string ImportFileType = "File Must Be An Excel Workbook (.xlsx).";

        /// <summary>Institutions import: the workbook cannot be read.</summary>
        public const string ImportFileInvalid = "File Is Not A Valid Excel Workbook.";

        /// <summary>Institutions import: more than InstitutionImportLimits.MaxDataRows rows.</summary>
        public const string ImportTooManyRows = "The File Has More Than 1,000 Rows.";

        /// <summary>Institutions import: no data row.</summary>
        public const string ImportNoRows = "The File Has No Data Rows.";

        /// <summary>Institutions import: a date cell is not a date.</summary>
        public const string ImportDateInvalid = "Date Must Be A Valid Date In The Format yyyy-MM-dd.";

        /// <summary>Institutions import: the owner cell is empty.</summary>
        public const string ImportOwnedByRequired = "Owned By Is Required.";

        /// <summary>Institutions import: the parish name is not one live parish of the diocese (import -5).</summary>
        public const string ImportParishUnknown = "The Parish Is Not One Parish Of This Diocese.";

        /// <summary>Institutions import: the type name is not an active type (import -6).</summary>
        public const string ImportTypeUnknown = "The Type Is Not In The Type List.";

        /// <summary>Institutions import: a similar name exists in the diocese (warning -50).</summary>
        public const string ImportSimilarName = "A Similar Name Exists In This Diocese. The Row Will Be Imported.";

        /// <summary>Institutions import: more messages than InstitutionImportLimits.MaxListedMessages.</summary>
        public const string ImportMessagesCapped = "Only The First 200 Messages Are Listed.";

        /// <summary>Institutions import: the check found no error.</summary>
        public const string ImportValidated = "Data Validated Successfully.";

        /// <summary>Institutions import: the check found errors.</summary>
        public const string ImportValidatedWithErrors = "Data Validated With Errors.";

        /// <summary>Institutions import: no row can be saved.</summary>
        public const string ImportNothingToSave = "No Row Can Be Imported. Correct The File And Upload It Again.";

        /// <summary>Institutions import: the valid rows were saved.</summary>
        public const string ImportSaved = "Imported Successfully.";

        /// <summary>Institutions import: a heading is wrong ({0} the column letter, {1} the heading expected).</summary>
        public static readonly CompositeFormat ImportHeadingWrong = CompositeFormat.Parse("Heading Of Column {0} Must Be {1}.");
    }

    /// <summary>
    /// Log templates written by the DPCommon library.
    /// </summary>
    public static class DPCommonLogMessages
    {
        /// <summary>A Seminaries page operation failed with an exception.</summary>
        public const string OwnerSeminaryFailed = "Seminaries {Operation} failed for user {UserId}";

        /// <summary>The legacy sync of a diocese, parish or account (owner decisions O16 to O18) failed with an exception.</summary>
        public const string LegacySyncFailed = "Legacy sync {Operation} of {Id} failed";

        /// <summary>A diocese has no administrator e-mail, so no legacy login (and no legacy diocese) can be created.</summary>
        public const string LegacyDioceseNoAdministrator = "Diocese {DioceseId} was not copied to the legacy school system: it has no administrator e-mail";

        /// <summary>The legacy create of a diocese failed (refused, unreachable, or no ids answered); the queue row is tried again.</summary>
        public const string LegacyDioceseCreateFailed = "Diocese {DioceseId} was not created in the legacy school system; it is tried again";

        /// <summary>The legacy ids of a diocese were not stored (linked already, deleted, or a legacy id belongs to another row).</summary>
        public const string LegacyDioceseLinkNotStored = "Legacy diocese {LegacyDioceseId} was not stored for diocese {DioceseId} (link result {LinkResult})";

        /// <summary>A diocese was linked by the background worker, without the administrator's typed password: the new legacy login got a random password.</summary>
        public const string LegacyDioceseRandomPassword = "Diocese {DioceseId} was linked to legacy diocese {LegacyDioceseId} without the administrator's password: the new legacy login {LegacySiteLoginId} got a random password, which the administrator must reset in the legacy school system";

        /// <summary>The legacy update of a linked diocese failed; the queue row is tried again.</summary>
        public const string LegacyDioceseUpdateFailed = "Legacy diocese {LegacyDioceseId} of diocese {DioceseId} was not updated in the legacy school system; it is tried again";

        /// <summary>The legacy soft delete of a diocese failed; the queue row is tried again.</summary>
        public const string LegacyDioceseDeleteFailed = "Legacy diocese {LegacyDioceseId} of diocese {DioceseId} was not deleted in the legacy school system; it is tried again";

        /// <summary>A parish was not copied because its diocese is not linked (it is queued again when the diocese is linked).</summary>
        public const string LegacyParishSkippedNotLinked = "Parish {ParishId} was not copied to the legacy school system: diocese {DioceseId} is not linked";

        /// <summary>The legacy create of a parish failed; the queue row is tried again.</summary>
        public const string LegacyParishCreateFailed = "Parish {ParishId} was not created in the legacy school system; it is tried again";

        /// <summary>The legacy parish id was not stored (the parish is linked already, deleted, or another parish has that legacy parish).</summary>
        public const string LegacyParishLinkNotStored = "Legacy parish {LegacyParishId} was not stored for parish {ParishId} (link result {LinkResult})";

        /// <summary>The legacy update of a linked parish failed; the queue row is tried again.</summary>
        public const string LegacyParishUpdateFailed = "Legacy parish {LegacyParishId} of parish {ParishId} was not updated in the legacy school system; it is tried again";

        /// <summary>The legacy soft delete of a parish failed; the queue row is tried again.</summary>
        public const string LegacyParishDeleteFailed = "Legacy parish {LegacyParishId} of parish {ParishId} was not deleted in the legacy school system; it is tried again";

        /// <summary>The own legacy login of an account could not be created or updated (owner decision O17).</summary>
        public const string LegacyUserSyncFailed = "The legacy login of account {UserId} in legacy diocese {LegacyDioceseId} was not created or updated";

        /// <summary>The legacy login answered for an account was not stored (link result -1: another account has it, 0: the account is gone).</summary>
        public const string LegacyUserLinkNotStored = "Legacy login {LegacySiteLoginId} was not stored for account {UserId} (link result {LinkResult})";

        /// <summary>The legacy login of a removed account could not be disabled; it is tried again on the next sweep.</summary>
        public const string LegacyUserDisableFailed = "Legacy login {LegacySiteLoginId} of removed account {UserId} was not disabled in the legacy school system";

        /// <summary>A copy to the legacy system could not be queued (owner decision O18); the user's save stands.</summary>
        public const string LegacyQueueAddFailed = "Legacy sync {Kind} of {EntityId} could not be queued";

        /// <summary>A queue row failed QueueMaxAttempts times and was given up (Status 1 in dbo.LegacySyncQueue, for the administrator).</summary>
        public const string LegacyQueueItemGivenUp = "Legacy sync {Kind} of {EntityId} was given up after {Attempts} attempts; see dbo.LegacySyncQueue (Status 1)";

        /// <summary>One round of the background legacy sync worker failed with an exception; the next round runs as usual.</summary>
        public const string LegacyQueueRoundFailed = "A round of the legacy sync worker failed";

        /// <summary>One queue row of the legacy sync worker failed with an exception; the other rows of the batch still run and the row is retried when its claim expires.</summary>
        public const string LegacyQueueItemFailed = "A legacy sync queue row {QueueId} of kind {Kind} for entity {EntityId} failed";

        /// <summary>The reason stored as LastError of a failed queue row (no personal data; the detail is in the Diocese API log).</summary>
        public const string LegacyQueueFailedReason = "The legacy call failed or was refused; see the Diocese API log at this time.";

        /// <summary>Log text: the list could not be read.</summary>
        public const string GetReligiousPeopleFailed = "Error while reading the religious people of type {PersonType} of diocese {DioceseId}";

        /// <summary>Log text: a person could not be read.</summary>
        public const string GetReligiousPersonFailed = "Error while reading religious person {Id} of type {PersonType}";

        /// <summary>Log text: the options could not be read.</summary>
        public const string GetReligiousOptionsFailed = "Error while reading the religious person options of type {PersonType}";

        /// <summary>Log text: the photo could not be read.</summary>
        public const string GetReligiousPhotoFailed = "Error while reading the photo of religious person {Id}";

        /// <summary>Log text: the stored photo file is missing.</summary>
        public const string ReligiousPhotoMissing = "The photo file of religious person {Id} is missing from the file folder";

        /// <summary>Log text: a person could not be added.</summary>
        public const string SaveReligiousPersonFailed = "Error while adding a religious person of type {PersonType} by user {UserId}";

        /// <summary>Log text: a person could not be updated.</summary>
        public const string UpdateReligiousPersonFailed = "Error while updating religious person {Id} by user {UserId}";

        /// <summary>Log text: a person could not be deleted.</summary>
        public const string DeleteReligiousPersonFailed = "Error while deleting religious person {Id} by user {UserId}";

        /// <summary>Log text: the photo could not be uploaded.</summary>
        public const string UploadReligiousPhotoFailed = "Error while uploading the photo of religious person {Id} by user {UserId}";

        /// <summary>Log text: the photo could not be removed.</summary>
        public const string RemoveReligiousPhotoFailed = "Error while removing the photo of religious person {Id} by user {UserId}";

        /// <summary>Log text: a stale photo file could not be removed.</summary>
        public const string ReligiousPhotoCleanupFailed = "The religious person photo file {FileName} could not be removed";

        /// <summary>Log text: a signature could not be read.</summary>
        public const string GetUserSignatureFailed = "Error while reading the signature of account {Id} (scope {Scope}) for user {UserId}";

        /// <summary>Log text: the stored signature file is missing.</summary>
        public const string UserSignatureMissing = "The signature file {FileName} of account {Id} is missing from the file folder";

        /// <summary>Log text: a signature could not be stored.</summary>
        public const string SaveUserSignatureFailed = "Error while uploading the signature of account {Id} (scope {Scope}) by user {UserId}";

        /// <summary>Log text: a signature could not be removed.</summary>
        public const string RemoveUserSignatureFailed = "Error while removing the signature of account {Id} (scope {Scope}) by user {UserId}";

        /// <summary>Log text: a stale signature file could not be removed.</summary>
        public const string UserSignatureCleanupFailed = "The signature file {FileName} could not be removed";

        /// <summary>Log text: the congregations of a diocese could not be read.</summary>
        public const string GetCongregationsFailed = "Error while reading the congregations of type {CongregationType} of diocese {DioceseId}";

        /// <summary>Log text: the master search could not be read.</summary>
        public const string GetCongregationMasterOptionsFailed = "Error while reading the congregation master options of type {CongregationType} for diocese {DioceseId}";

        /// <summary>Log text: the provinces of a congregation could not be read.</summary>
        public const string GetCongregationProvinceOptionsFailed = "Error while reading the provinces of congregation {CongregationId} of type {CongregationType}";

        /// <summary>Log text: a congregation could not be added to a diocese.</summary>
        public const string SaveCongregationPresenceFailed = "Error while adding congregation {CongregationId} of type {CongregationType} to diocese {DioceseId} by user {UserId}";

        /// <summary>Log text: a congregation could not be removed from a diocese.</summary>
        public const string DeleteCongregationPresenceFailed = "Error while deleting congregation presence {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: the requests of a diocese could not be read.</summary>
        public const string GetCongregationRequestsFailed = "Error while reading the congregation requests of type {CongregationType} of diocese {DioceseId}";

        /// <summary>Log text: a request could not be sent.</summary>
        public const string SaveCongregationRequestFailed = "Error while sending a congregation request of type {CongregationType} from diocese {DioceseId} by user {UserId}";

        /// <summary>Log text: a request could not be withdrawn.</summary>
        public const string WithdrawCongregationRequestFailed = "Error while withdrawing congregation request {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: one congregation of a diocese could not be read.</summary>
        public const string GetCongregationPresenceFailed = "Error while reading congregation presence {Id} of type {CongregationType} of diocese {DioceseId}";

        /// <summary>Log text: the congregation options of a diocese could not be read.</summary>
        public const string GetCongregationOptionsFailed = "Error while reading the congregation options of type {CongregationType} of diocese {DioceseId}";

        /// <summary>Log text: a congregation of a diocese could not be updated.</summary>
        public const string UpdateCongregationPresenceFailed = "Error while updating congregation presence {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: the houses of a presence could not be read.</summary>
        public const string GetCongregationHousesFailed = "Error while reading the houses of congregation presence {PresenceId} of type {CongregationType}";

        /// <summary>Log text: a house could not be read.</summary>
        public const string GetCongregationHouseFailed = "Error while reading congregation house {Id} of type {CongregationType}";

        /// <summary>Log text: the house options could not be read.</summary>
        public const string GetCongregationHouseOptionsFailed = "Error while reading the house options of congregation presence {PresenceId} of type {CongregationType}";

        /// <summary>Log text: a house could not be saved.</summary>
        public const string SaveCongregationHouseFailed = "Error while saving a house of congregation presence {PresenceId} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: a house could not be updated.</summary>
        public const string UpdateCongregationHouseFailed = "Error while updating congregation house {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: a house could not be deleted.</summary>
        public const string DeleteCongregationHouseFailed = "Error while deleting congregation house {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: the parish links of a presence could not be read.</summary>
        public const string GetCongregationParishesFailed = "Error while reading the parish links of congregation presence {PresenceId} of type {CongregationType}";

        /// <summary>Log text: the parish options could not be read.</summary>
        public const string GetCongregationParishOptionsFailed = "Error while reading the parish options of type {CongregationType} for diocese {DioceseId}";

        /// <summary>Log text: a parish link could not be saved.</summary>
        public const string SaveCongregationParishFailed = "Error while linking congregation presence {PresenceId} of type {CongregationType} to parish {ParishId} by user {UserId}";

        /// <summary>Log text: a parish link could not be updated.</summary>
        public const string UpdateCongregationParishFailed = "Error while updating congregation parish link {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: a parish link could not be ended.</summary>
        public const string EndCongregationParishFailed = "Error while ending congregation parish link {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: a parish link could not be deleted.</summary>
        public const string DeleteCongregationParishFailed = "Error while deleting congregation parish link {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: the documents of a presence could not be read.</summary>
        public const string GetCongregationDocumentsFailed = "Error while reading the documents of congregation presence {PresenceId} of type {CongregationType}";

        /// <summary>Log text: the document types could not be read.</summary>
        public const string GetCongregationDocumentTypesFailed = "Error while reading the congregation document types for type {CongregationType}";

        /// <summary>Log text: a document file could not be read.</summary>
        public const string GetCongregationDocumentFileFailed = "Error while reading the file of congregation document {Id} of type {CongregationType}";

        /// <summary>Log text: a stored document file is missing from the folder.</summary>
        public const string CongregationDocumentFileMissing = "The stored file {FileName} of congregation document {Id} is missing";

        /// <summary>Log text: a document could not be saved.</summary>
        public const string SaveCongregationDocumentFailed = "Error while saving a document of congregation presence {PresenceId} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: a document could not be deleted.</summary>
        public const string DeleteCongregationDocumentFailed = "Error while deleting congregation document {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: the members of a presence could not be read.</summary>
        public const string GetCongregationMembersFailed = "Error while reading the members of congregation presence {PresenceId} of type {CongregationType}";

        /// <summary>Log text: a member could not be read.</summary>
        public const string GetCongregationMemberFailed = "Error while reading congregation member {Id} of type {CongregationType}";

        /// <summary>Log text: the person options of the Add Member dialog could not be read.</summary>
        public const string GetCongregationMemberPersonOptionsFailed = "Error while reading the member person options of type {CongregationType} for diocese {DioceseId}";

        /// <summary>Log text: a member could not be saved.</summary>
        public const string SaveCongregationMemberFailed = "Error while adding a member to congregation presence {PresenceId} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: a member could not be updated.</summary>
        public const string UpdateCongregationMemberFailed = "Error while updating congregation member {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: a member could not be deleted.</summary>
        public const string DeleteCongregationMemberFailed = "Error while deleting congregation member {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: the formation list of a presence could not be read.</summary>
        public const string GetCongregationFormationFailed = "Error while reading the formation list of congregation presence {PresenceId} of type {CongregationType}";

        /// <summary>Log text: the formation history of a member could not be read.</summary>
        public const string GetCongregationMemberFormationFailed = "Error while reading the formation history of congregation member {Id} of type {CongregationType}";

        /// <summary>Log text: the formation stage options could not be read.</summary>
        public const string GetCongregationFormationStageOptionsFailed = "Error while reading the formation stage options of type {CongregationType}";

        /// <summary>Log text: a document file that no row points at could not be removed.</summary>
        public const string CongregationDocumentCleanupFailed = "The congregation document file {FileName} could not be removed";

        /// <summary>Log text: the assignments of a presence or a member could not be read.</summary>
        public const string GetCongregationAssignmentsFailed = "Error while reading the assignments of congregation presence {PresenceId} or member {MemberId} of type {CongregationType}";

        /// <summary>Log text: one assignment could not be read.</summary>
        public const string GetCongregationAssignmentFailed = "Error while reading congregation assignment {Id} of type {CongregationType}";

        /// <summary>Log text: the target options of the assignment dialog could not be read.</summary>
        public const string GetCongregationAssignmentTargetsFailed = "Error while reading the assignment targets of kind {AssignmentKind} of congregation presence {PresenceId} of type {CongregationType}";

        /// <summary>Log text: the job role options of the assignment dialog could not be read.</summary>
        public const string GetCongregationAssignmentJobRolesFailed = "Error while reading the job roles of institution {InstitutionId} for congregation presence {PresenceId} of type {CongregationType}";

        /// <summary>Log text: an assignment could not be added.</summary>
        public const string SaveCongregationAssignmentFailed = "Error while adding an assignment of congregation member {MemberId} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: an assignment could not be updated.</summary>
        public const string UpdateCongregationAssignmentFailed = "Error while updating congregation assignment {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: an assignment could not be ended.</summary>
        public const string EndCongregationAssignmentFailed = "Error while ending congregation assignment {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: an assignment could not be deleted.</summary>
        public const string DeleteCongregationAssignmentFailed = "Error while deleting congregation assignment {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: the absences of a presence or a member could not be read.</summary>
        public const string GetCongregationAbsencesFailed = "Error while reading the absences of congregation presence {PresenceId} or member {MemberId} of type {CongregationType}";

        /// <summary>Log text: one absence could not be read.</summary>
        public const string GetCongregationAbsenceFailed = "Error while reading congregation absence {Id} of type {CongregationType}";

        /// <summary>Log text: the options of the absence dialog could not be read.</summary>
        public const string GetCongregationAbsenceOptionsFailed = "Error while reading the absence options of type {CongregationType} for diocese {DioceseId}";

        /// <summary>Log text: an absence could not be added.</summary>
        public const string SaveCongregationAbsenceFailed = "Error while adding an absence of congregation member {MemberId} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: an absence could not be updated.</summary>
        public const string UpdateCongregationAbsenceFailed = "Error while updating congregation absence {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: the return of an absence could not be recorded.</summary>
        public const string RecordCongregationReturnFailed = "Error while recording the return of congregation absence {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: an absence could not be deleted.</summary>
        public const string DeleteCongregationAbsenceFailed = "Error while deleting congregation absence {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: the congregations of the Parish view could not be read.</summary>
        public const string GetParishCongregationsFailed = "Error while reading the congregations of parish {ParishId}";

        /// <summary>Log text: the religious serving in a parish could not be read.</summary>
        public const string GetParishReligiousServingFailed = "Error while reading the religious serving in parish {ParishId}";

        /// <summary>Log text: a congregation of the Parish view could not be read.</summary>
        public const string GetParishCongregationFailed = "Error while reading congregation presence {Id} for parish {ParishId}";

        /// <summary>Log text: the Approvals inbox could not be read.</summary>
        public const string GetCongregationApprovalsFailed = "Error while reading the approvals of type {CongregationType} of diocese {DioceseId}";

        /// <summary>Log text: an inbox item could not be read.</summary>
        public const string GetCongregationApprovalFailed = "Error while reading approval item {ItemKind} {Id} of type {CongregationType}";

        /// <summary>Log text: an approve or decline failed.</summary>
        public const string DecideCongregationApprovalFailed = "Error while deciding approval item {ItemKind} {Id} (approve {Approve}) of type {CongregationType} by user {UserId}";

        /// <summary>Log text: the pending counts could not be read.</summary>
        public const string GetCongregationPendingCountsFailed = "Error while reading the pending approval counts of type {CongregationType} of diocese {DioceseId}";

        /// <summary>Log text: the read-only switch could not be read.</summary>
        public const string GetCongregationPortalManagedFailed = "Error while reading the portal switch of presence {PresenceId} of type {CongregationType}";

        /// <summary>Log text: the news list could not be read.</summary>
        public const string GetNewsListFailed = "Error while reading the news of diocese {DioceseId} and parish {ParishId}";

        /// <summary>Log text: a news item could not be read.</summary>
        public const string GetNewsFailed = "Error while reading news item {Id} by user {UserId}";

        /// <summary>Log text: the news options could not be read.</summary>
        public const string GetNewsOptionsFailed = "Error while reading the news options of diocese {DioceseId}";

        /// <summary>Log text: a news banner or file could not be read.</summary>
        public const string GetNewsFileFailed = "Error while reading a file of news item {NewsId} by user {UserId}";

        /// <summary>Log text: a stored news file is missing from the folder.</summary>
        public const string NewsFileMissing = "The stored file {StoredName} of news item {NewsId} is missing from the file folder";

        /// <summary>Log text: a news item could not be added.</summary>
        public const string SaveNewsFailed = "Error while adding a news item to diocese {DioceseId} by user {UserId}";

        /// <summary>Log text: the category alert of a saved news item (notifications or mails) failed; the item stays saved.</summary>
        public const string SendNewsAlertFailed = "Error while sending the category alert of news item {NewsId} by user {UserId}";

        /// <summary>Log text: a news item could not be updated.</summary>
        public const string UpdateNewsFailed = "Error while updating news item {Id} by user {UserId}";

        /// <summary>Log text: a news item could not be deleted.</summary>
        public const string DeleteNewsFailed = "Error while deleting news item {Id} by user {UserId}";

        /// <summary>Log text: a news banner could not be stored or removed.</summary>
        public const string SetNewsBannerFailed = "Error while changing the banner of news item {NewsId} by user {UserId}";

        /// <summary>Log text: a news file could not be stored.</summary>
        public const string UploadNewsFileFailed = "Error while uploading a file to news item {NewsId} by user {UserId}";

        /// <summary>Log text: a news file could not be removed.</summary>
        public const string DeleteNewsFileFailed = "Error while removing file {FileId} of news item {NewsId} by user {UserId}";

        /// <summary>Log text: a stale news file could not be removed.</summary>
        public const string NewsFileCleanupFailed = "The news file {FileName} could not be removed";

        /// <summary>Log text: an event could not be converted into a news item.</summary>
        public const string ConvertEventToNewsFailed = "Error while converting event {EventId} into a news item by user {UserId}";

        /// <summary>Log text: a banner, image or flyer of a converted event could not be copied into the news item.</summary>
        public const string NewsConversionFileCopyFailed = "The event file {StoredName} could not be copied into news item {NewsId}";

        /// <summary>Log text: the event list could not be read.</summary>
        public const string GetChurchEventListFailed = "Error while reading the events of diocese {DioceseId} and parish {ParishId}";

        /// <summary>Log text: an event could not be read.</summary>
        public const string GetChurchEventFailed = "Error while reading event {Id} by user {UserId}";

        /// <summary>Log text: the event options could not be read.</summary>
        public const string GetChurchEventOptionsFailed = "Error while reading the event options of diocese {DioceseId}";

        /// <summary>Log text: the event calendar could not be read.</summary>
        public const string GetChurchEventCalendarFailed = "Error while reading the event calendar from {FromDate} to {ToDate} by user {UserId}";

        /// <summary>Log text: an event banner or file could not be read.</summary>
        public const string GetChurchEventFileFailed = "Error while reading a file of event {EventId} by user {UserId}";

        /// <summary>Log text: a stored event file is missing from the folder.</summary>
        public const string ChurchEventFileMissing = "The stored file {StoredName} of event {EventId} is missing from the file folder";

        /// <summary>Log text: an event could not be added.</summary>
        public const string SaveChurchEventFailed = "Error while adding an event to diocese {DioceseId} by user {UserId}";

        /// <summary>Log text: an event could not be updated.</summary>
        public const string UpdateChurchEventFailed = "Error while updating event {Id} by user {UserId}";

        /// <summary>Log text: an event could not be deleted.</summary>
        public const string DeleteChurchEventFailed = "Error while deleting event {Id} by user {UserId}";

        /// <summary>Log text: an event banner could not be stored or removed.</summary>
        public const string SetChurchEventBannerFailed = "Error while changing the banner of event {EventId} by user {UserId}";

        /// <summary>Log text: an event file could not be stored.</summary>
        public const string UploadChurchEventFileFailed = "Error while uploading a file to event {EventId} by user {UserId}";

        /// <summary>Log text: an event file could not be removed.</summary>
        public const string DeleteChurchEventFileFailed = "Error while removing file {FileId} of event {EventId} by user {UserId}";

        /// <summary>Log text: a stale event file could not be removed.</summary>
        public const string ChurchEventFileCleanupFailed = "The event file {FileName} could not be removed";

        /// <summary>Log text: the newsletter list could not be read.</summary>
        public const string GetNewsletterListFailed = "Error while reading the newsletters of diocese {DioceseId} and parish {ParishId}";

        /// <summary>Log text: a newsletter could not be read.</summary>
        public const string GetNewsletterFailed = "Error while reading newsletter {Id} by user {UserId}";

        /// <summary>Log text: the newsletter options could not be read.</summary>
        public const string GetNewsletterOptionsFailed = "Error while reading the newsletter options of diocese {DioceseId}";

        /// <summary>Log text: a newsletter cover or issue file could not be read.</summary>
        public const string GetNewsletterFileFailed = "Error while reading a file of newsletter {NewsletterId} by user {UserId}";

        /// <summary>Log text: a stored newsletter file is missing from the folder.</summary>
        public const string NewsletterFileMissing = "The stored file {StoredName} of newsletter {NewsletterId} is missing from the file folder";

        /// <summary>Log text: a newsletter could not be added.</summary>
        public const string SaveNewsletterFailed = "Error while adding a newsletter to diocese {DioceseId} by user {UserId}";

        /// <summary>Log text: a newsletter could not be updated.</summary>
        public const string UpdateNewsletterFailed = "Error while updating newsletter {Id} by user {UserId}";

        /// <summary>Log text: the current issue flag of a newsletter could not be changed.</summary>
        public const string SetCurrentNewsletterFailed = "Error while changing the current issue flag of newsletter {Id} by user {UserId}";

        /// <summary>Log text: a newsletter could not be deleted.</summary>
        public const string DeleteNewsletterFailed = "Error while deleting newsletter {Id} by user {UserId}";

        /// <summary>Log text: a newsletter cover could not be stored or removed.</summary>
        public const string SetNewsletterCoverFailed = "Error while changing the cover of newsletter {NewsletterId} by user {UserId}";

        /// <summary>Log text: a newsletter issue file could not be stored.</summary>
        public const string UploadNewsletterFileFailed = "Error while uploading the issue file of newsletter {NewsletterId} by user {UserId}";

        /// <summary>Log text: a newsletter issue file could not be removed.</summary>
        public const string DeleteNewsletterFileFailed = "Error while removing the issue file of newsletter {NewsletterId} by user {UserId}";

        /// <summary>Log text: a stale newsletter file could not be removed.</summary>
        public const string NewsletterFileCleanupFailed = "The newsletter file {FileName} could not be removed";

        /// <summary>Log text: the circular list could not be read.</summary>
        public const string GetCircularListFailed = "Error while reading the circulars of diocese {DioceseId} and parish {ParishId}";

        /// <summary>Log text: a circular could not be read.</summary>
        public const string GetCircularFailed = "Error while reading circular {Id} by user {UserId}";

        /// <summary>Log text: the circular options or supersede options could not be read.</summary>
        public const string GetCircularOptionsFailed = "Error while reading the circular options of diocese {DioceseId}";

        /// <summary>Log text: a circular file or attachment could not be read.</summary>
        public const string GetCircularFileFailed = "Error while reading a file of circular {CircularId} by user {UserId}";

        /// <summary>Log text: a stored circular file is missing from the folder.</summary>
        public const string CircularFileMissing = "The stored file {StoredName} of circular {CircularId} is missing from the file folder";

        /// <summary>Log text: the acknowledgment report could not be read.</summary>
        public const string GetCircularReportFailed = "Error while reading the acknowledgment report of circular {CircularId} by user {UserId}";

        /// <summary>Log text: a circular could not be added.</summary>
        public const string SaveCircularFailed = "Error while adding a circular to diocese {DioceseId} by user {UserId}";

        /// <summary>Log text: a circular could not be updated.</summary>
        public const string UpdateCircularFailed = "Error while updating circular {Id} by user {UserId}";

        /// <summary>Log text: the status of a circular could not be changed.</summary>
        public const string SetCircularStatusFailed = "Error while changing the status of circular {Id} by user {UserId}";

        /// <summary>Log text: a circular could not be acknowledged.</summary>
        public const string AcknowledgeCircularFailed = "Error while acknowledging circular {Id} for parish {ParishId} by user {UserId}";

        /// <summary>Log text: a circular could not be deleted.</summary>
        public const string DeleteCircularFailed = "Error while deleting circular {Id} by user {UserId}";

        /// <summary>Log text: a circular file or attachment could not be stored.</summary>
        public const string UploadCircularFileFailed = "Error while uploading a file to circular {CircularId} by user {UserId}";

        /// <summary>Log text: a circular file or attachment could not be removed.</summary>
        public const string DeleteCircularFileFailed = "Error while removing a file of circular {CircularId} by user {UserId}";

        /// <summary>Log text: a stale circular file could not be removed.</summary>
        public const string CircularFileCleanupFailed = "The circular file {FileName} could not be removed";

        /// <summary>Log text: GetInstitutionsFailed (an exception was caught).</summary>
        public const string GetInstitutionsFailed = "Error while reading the institutions of diocese {DioceseId}";

        /// <summary>Log text: GetInstitutionReportFailed (an exception was caught; Institutions report, phase IN4).</summary>
        public const string GetInstitutionReportFailed = "Error while reading the institutions report of user {UserId}";

        /// <summary>Log text: GetInstitutionReportSummaryFailed (an exception was caught; the Institutions card of a dashboard, phase IN4).</summary>
        public const string GetInstitutionReportSummaryFailed = "Error while reading the institutions summary of user {UserId}";

        /// <summary>Log text: GetInstitutionReportOptionsFailed (an exception was caught; the filters of the Institutions report, phase IN4).</summary>
        public const string GetInstitutionReportOptionsFailed = "Error while reading the institutions report filters of user {UserId}";

        /// <summary>Log text: GetInstitutionComplianceFailed (an exception was caught; the Safe Environment Compliance report or its totals, phase IN5).</summary>
        public const string GetInstitutionComplianceFailed = "Error while reading the safe environment compliance of user {UserId}";

        /// <summary>Log text: GetInstitutionFailed (an exception was caught).</summary>
        public const string GetInstitutionFailed = "Error while reading institution {Id} of diocese {DioceseId}";

        /// <summary>Log text: GetInstitutionOptionsFailed (an exception was caught).</summary>
        public const string GetInstitutionOptionsFailed = "Error while reading the institution options of diocese {DioceseId}";

        /// <summary>Log text: GetSimilarInstitutionsFailed (an exception was caught).</summary>
        public const string GetSimilarInstitutionsFailed = "Error while reading the similar institution names of diocese {DioceseId}";

        /// <summary>Log text: GetInstitutionAdministratorsFailed (an exception was caught).</summary>
        public const string GetInstitutionAdministratorsFailed = "Error while reading the administrators of institution {Id} of diocese {DioceseId}";

        /// <summary>Log text: SaveInstitutionFailed (an exception was caught).</summary>
        public const string SaveInstitutionFailed = "Error while saving an institution of diocese {DioceseId} by user {UserId}";

        /// <summary>Log text: the invitation of the Admin of a new institution failed with an exception (the institution stays saved; Institutions IN2).</summary>
        public const string InstitutionInvitationFailed = "Error while inviting the Admin of institution {InstitutionId} to the Institution portal";

        /// <summary>Log text: an institution was saved with an Admin e-mail but the procedure found nobody to invite (already invited, closed, or no e-mail).</summary>
        public const string InstitutionInvitationNothingToDo = "Institution {InstitutionId} has no Admin to invite to the Institution portal";

        /// <summary>Log text: the account of an institution's Admin was created or given access (the identifiers only, never the e-mail or the token).</summary>
        public const string InstitutionInvitationCreated = "User {UserId} got access to institution {InstitutionId} (new account: {IsNewAccount})";

        /// <summary>Log text: InstitutionPortal:SetPasswordUrl or SignInUrl is empty, so the invitation mail cannot carry its link and is not sent.</summary>
        public const string InstitutionPortalUrlMissing = "InstitutionPortal setting {Setting} is empty: the invitation mail of user {UserId} was not sent";

        /// <summary>Log text: the invitation mail was not sent (mail switched off by SMTPMailConfig:SendMailFlag, or the server refused it).</summary>
        public const string InstitutionInvitationMailNotSent = "The Institution portal invitation mail of user {UserId} was not sent";

        /// <summary>Log text: sending the invitation mail failed with an exception (the account and the token stay; Forgot Password sends a new link).</summary>
        public const string InstitutionInvitationMailFailed = "Sending the Institution portal invitation mail of user {UserId} failed";

        /// <summary>Log text: UpdateInstitutionFailed (an exception was caught).</summary>
        public const string UpdateInstitutionFailed = "Error while updating institution {Id} by user {UserId}";

        /// <summary>Log text: the Institution portal access of staff row(s) of an institution was revoked by an owner portal (identifiers only).</summary>
        public const string InstitutionAdminRevokedLog = "User {UserId} revoked the Institution portal access of {Count} staff row(s) of institution {InstitutionId}";

        /// <summary>Log text: an owner portal named a new Admin of an institution (identifiers only, never the e-mail).</summary>
        public const string InstitutionAdminReplacedLog = "User {UserId} named staff row {StaffId} the new Admin of institution {InstitutionId} (invitation: {Outcome})";

        /// <summary>Log text: RevokeInstitutionAdministratorFailed (an exception was caught).</summary>
        public const string RevokeInstitutionAdministratorFailed = "Error while revoking the Institution portal access of institution {InstitutionId} by user {UserId}";

        /// <summary>Log text: ReplaceInstitutionAdministratorFailed (an exception was caught).</summary>
        public const string ReplaceInstitutionAdministratorFailed = "Error while naming a new Admin of institution {InstitutionId} by user {UserId}";

        /// <summary>Log text: CloseInstitutionFailed (an exception was caught).</summary>
        public const string CloseInstitutionFailed = "Error while closing institution {Id} by user {UserId}";

        /// <summary>Log text: ReopenInstitutionFailed (an exception was caught).</summary>
        public const string ReopenInstitutionFailed = "Error while reopening institution {Id} by user {UserId}";

        /// <summary>Log text: DeleteInstitutionFailed (an exception was caught).</summary>
        public const string DeleteInstitutionFailed = "Error while deleting institution {Id} by user {UserId}";

        /// <summary>Log text: GetSupportingParishesFailed (an exception was caught).</summary>
        public const string GetSupportingParishesFailed = "Error while reading the supporting parishes of institution {InstitutionId}";

        /// <summary>Log text: SaveSupportingParishFailed (an exception was caught).</summary>
        public const string SaveSupportingParishFailed = "Error while saving a supporting parish of institution {InstitutionId} by user {UserId}";

        /// <summary>Log text: EndSupportingParishFailed (an exception was caught).</summary>
        public const string EndSupportingParishFailed = "Error while ending supporting parish link {Id} by user {UserId}";

        /// <summary>Log text: DeleteSupportingParishFailed (an exception was caught).</summary>
        public const string DeleteSupportingParishFailed = "Error while deleting supporting parish link {Id} by user {UserId}";

        /// <summary>Log text: InstitutionImportTemplateFailed (an exception was caught).</summary>
        public const string InstitutionImportTemplateFailed = "Error while building the institutions import template of diocese {DioceseId}";

        /// <summary>Log text: InstitutionImportValidateFailed (an exception was caught).</summary>
        public const string InstitutionImportValidateFailed = "Error while checking an institutions import of diocese {DioceseId}";

        /// <summary>Log text: InstitutionImportCommitFailed (an exception was caught).</summary>
        public const string InstitutionImportCommitFailed = "Error while saving an institutions import of diocese {DioceseId} by user {UserId}";
    }

    /// <summary>
    /// The file folders of the DPCommon library under the shared ApplicationFilePath:Doc_BasePath of the Diocese and Parish services (decision P28), and the
    /// content types of the images it serves.
    /// </summary>
    public static class DPCommonFilePaths
    {
        /// <summary>The photos of the religious people (server-chosen file names).</summary>
        public const string PeoplePhotoFolder = "People/Photos";

        /// <summary>The signatures of the sign-in accounts (dbo.UserDetails.SignatureFileName, script 691; server-chosen file names). The Parish API reads them for the
        /// certificates and the Report API reads them through its read-only access to this folder.</summary>
        public const string UserSignatureFolder = "Users/Signatures";

        /// <summary>The documents of the congregations present in a diocese (server-chosen file names; README 5.3).</summary>
        public const string CongregationDocumentFolder = "Congregations/Documents";

        /// <summary>The content type of a PNG image.</summary>
        public const string PngContentType = "image/png";

        /// <summary>The content type of a JPEG image.</summary>
        public const string JpegContentType = "image/jpeg";

        /// <summary>The banners, gallery images and attachments of the news items (server-chosen file names).</summary>
        public const string NewsFolder = "News";

        /// <summary>The banners, gallery images and flyers of the events (server-chosen file names).</summary>
        public const string EventsFolder = "Events";

        /// <summary>The covers and issue files of the newsletters (server-chosen file names; the migrated Parish newsletters keep their stored names, script 163).</summary>
        public const string NewslettersFolder = "Newsletters";

        /// <summary>The circular files and attachments of the circulars (server-chosen file names).</summary>
        public const string CircularsFolder = "Circulars";

        /// <summary>The content type of a PDF file.</summary>
        public const string PdfContentType = "application/pdf";
    }
}
