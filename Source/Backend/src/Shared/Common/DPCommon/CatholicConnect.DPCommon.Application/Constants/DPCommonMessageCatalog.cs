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

        /// <summary>Assignments: the kind is not 1 to 6.</summary>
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

        /// <summary>Works: the name is missing.</summary>
        public const string WorkNameRequired = "Work Name Is Required.";

        /// <summary>Works: the name is longer than the column.</summary>
        public const string WorkNameTooLong = "Work Name Must Be 200 Characters Or Fewer.";

        /// <summary>Works: the work type is missing.</summary>
        public const string WorkTypeRequired = "Work Type Is Required.";

        /// <summary>Works: the work type is not an active type (work -6).</summary>
        public const string WorkTypeInvalid = "The Selected Work Type Is Not Valid.";

        /// <summary>Works: the start date is in the future.</summary>
        public const string WorkStartedOnInFuture = "Started On Cannot Be In The Future.";

        /// <summary>Works: the end date is before the start date (validator, work -7).</summary>
        public const string WorkEndedBeforeStarted = "Ended On Cannot Be Before Started On.";

        /// <summary>Works: the parish or the parish institution is not of the diocese, or the institution is not of the chosen parish (work -5).</summary>
        public const string WorkParishInvalid = "The Selected Parish Or Parish Institution Is Not Valid For This Diocese.";

        /// <summary>Works: a live work of the presence has the name (work -99).</summary>
        public const string WorkNameExists = "A Work With This Name Already Exists In This Congregation.";

        /// <summary>Works: the work has current assignments (work -4).</summary>
        public const string WorkHasAssignments = "This Work Has Current Assignments And Cannot Be Deleted.";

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

        /// <summary>Approvals (RC8): the assignment kind filter is not 3, 4 or 5.</summary>
        public const string ApprovalAssignmentKindInvalid = "The Selected Assignment Kind Does Not Need Approval.";

        /// <summary>Read-only switch (RC20): the congregation has an active portal user covering the presence.</summary>
        public const string PortalManagesRecords = "This Congregation Manages These Records In Its Portal.";

        /// <summary>The CFR launch cannot run because the CfrSync section of appsettings is incomplete.</summary>
        public const string CfrLaunchNotConfigured = "CFR Launch Is Not Configured.";
    }

    /// <summary>
    /// Log templates written by the DPCommon library.
    /// </summary>
    public static class DPCommonLogMessages
    {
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

        /// <summary>Log text: the works of a presence could not be read.</summary>
        public const string GetCongregationWorksFailed = "Error while reading the works of congregation presence {PresenceId} of type {CongregationType}";

        /// <summary>Log text: a work could not be read.</summary>
        public const string GetCongregationWorkFailed = "Error while reading congregation work {Id} of type {CongregationType}";

        /// <summary>Log text: the work options could not be read.</summary>
        public const string GetCongregationWorkOptionsFailed = "Error while reading the congregation work options of type {CongregationType}";

        /// <summary>Log text: a work could not be saved.</summary>
        public const string SaveCongregationWorkFailed = "Error while saving a work of congregation presence {PresenceId} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: a work could not be updated.</summary>
        public const string UpdateCongregationWorkFailed = "Error while updating congregation work {Id} of type {CongregationType} by user {UserId}";

        /// <summary>Log text: a work could not be deleted.</summary>
        public const string DeleteCongregationWorkFailed = "Error while deleting congregation work {Id} of type {CongregationType} by user {UserId}";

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
    }

    /// <summary>
    /// The file folders of the DPCommon library under the shared ApplicationFilePath:Doc_BasePath of the Diocese and Parish services (decision P28), and the
    /// content types of the images it serves.
    /// </summary>
    public static class DPCommonFilePaths
    {
        /// <summary>The photos of the religious people (server-chosen file names).</summary>
        public const string PeoplePhotoFolder = "People/Photos";

        /// <summary>The documents of the congregations present in a diocese (server-chosen file names; README 5.3).</summary>
        public const string CongregationDocumentFolder = "Congregations/Documents";

        /// <summary>The content type of a PNG image.</summary>
        public const string PngContentType = "image/png";

        /// <summary>The content type of a JPEG image.</summary>
        public const string JpegContentType = "image/jpeg";
    }
}
