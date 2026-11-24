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

        /// <summary>The CFR launch cannot run because the CfrSync section of appsettings is incomplete.</summary>
        public const string CfrLaunchNotConfigured = "CFR Launch Is Not Configured.";
    }

    /// <summary>
    /// Log templates written by the DPCommon library.
    /// </summary>
    public static class DPCommonLogMessages
    {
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
    }

    /// <summary>
    /// The file folders of the DPCommon library under the shared ApplicationFilePath:Doc_BasePath of the Diocese and Parish services (decision P28), and the
    /// content types of the images it serves.
    /// </summary>
    public static class DPCommonFilePaths
    {
        /// <summary>The photos of the religious people (server-chosen file names).</summary>
        public const string PeoplePhotoFolder = "People/Photos";

        /// <summary>The content type of a PNG image.</summary>
        public const string PngContentType = "image/png";

        /// <summary>The content type of a JPEG image.</summary>
        public const string JpegContentType = "image/jpeg";
    }
}
