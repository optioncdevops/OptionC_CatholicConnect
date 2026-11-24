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

        /// <summary>News: the category is not a live system category or one of the diocese.</summary>
        public const string NewsCategoryInvalid = "The Selected Category Is Not Valid.";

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

        /// <summary>Events: the recurrence is not 0, 1 or 2.</summary>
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

        /// <summary>Circulars: no issuer was chosen.</summary>
        public const string CircularIssuedByRequired = "Issued By Is Required.";

        /// <summary>Circulars: the content is too long after sanitizing.</summary>
        public const string CircularContentTooLong = "Content Must Be 100,000 Characters Or Fewer.";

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
