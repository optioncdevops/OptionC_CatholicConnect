namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// User-facing texts of the checks the Diocese API runs on the legacy write calls before it forwards them (School Group, File Library,
    /// Training and PD Certification Periods), and of the legacy refusals it passes on. Title Case, like DioceseMessages.
    /// </summary>
    public static class LegacyDioceseMessages
    {
        /// <summary>The body of a legacy write call is missing or is not of the expected shape.</summary>
        public const string RequestBodyInvalid = "The Request Body Is Not Valid.";

        /// <summary>The legacy API refused the call with a 4xx answer other than 404.</summary>
        public const string LegacyRequestRejected = "The School System Could Not Accept This Request. Please Check The Values And Try Again.";

        /// <summary>The legacy API answered 404.</summary>
        public const string LegacyRecordNotFound = "The Record Or File Was Not Found In The School System.";

        /// <summary>
        /// The legacy API's own success text of an add (Title Case); LegacyDioceseTransformer replaces it by ErrorMessages.SavedSuccessfully so the
        /// toast reads like every other Diocese page.
        /// </summary>
        public const string LegacySavedSuccessfully = "Saved Successfully.";

        /// <summary>The legacy API's own success text of an edit; LegacyDioceseTransformer replaces it by ErrorMessages.UpdatedSuccessfully.</summary>
        public const string LegacyUpdatedSuccessfully = "Updated Successfully.";

        /// <summary>The legacy API's own success text of a delete; LegacyDioceseTransformer replaces it by ErrorMessages.DeleteSuccess.</summary>
        public const string LegacyDeletedSuccessfully = "Deleted Successfully.";

        /// <summary>School group: the name is empty.</summary>
        public const string SchoolGroupNameRequired = "Name Is Required.";

        /// <summary>School group: the name is longer than LegacyDioceseWriteLimits.SchoolGroupNameMaxLength.</summary>
        public const string SchoolGroupNameTooLong = "Name Must Be At Most 50 Characters.";

        /// <summary>School group: no school was chosen.</summary>
        public const string SchoolGroupSchoolsRequired = "Select At Least One School.";

        /// <summary>School group: more schools than LegacyDioceseWriteLimits.SchoolGroupIdsMaxCount.</summary>
        public const string SchoolGroupSchoolsTooMany = "Too Many Schools Were Selected.";

        /// <summary>School group: more members than LegacyDioceseWriteLimits.SchoolGroupIdsMaxCount.</summary>
        public const string SchoolGroupMembersTooMany = "Too Many Group Members Were Selected.";

        /// <summary>School group: a school id is not a positive whole number.</summary>
        public const string SchoolGroupSchoolInvalid = "Every School Must Be A Valid School.";

        /// <summary>School group: a member id is not a positive whole number.</summary>
        public const string SchoolGroupMemberInvalid = "Every Group Member Must Be A Valid User.";

        /// <summary>School group: the same school was chosen twice.</summary>
        public const string SchoolGroupSchoolDuplicate = "A School Was Selected More Than Once.";

        /// <summary>School group: the same member was chosen twice.</summary>
        public const string SchoolGroupMemberDuplicate = "A Group Member Was Selected More Than Once.";

        /// <summary>School group: an update without the group's id.</summary>
        public const string SchoolGroupIdRequired = "School Group Is Required.";

        /// <summary>School group: another group of the diocese has the same name.</summary>
        public const string SchoolGroupNameExists = "A School Group With This Name Already Exists.";

        /// <summary>File library: an add without a file.</summary>
        public const string FileRequired = "File Is Required.";

        /// <summary>File library: more than one file was sent.</summary>
        public const string FileTooMany = "Only One File Can Be Uploaded.";

        /// <summary>File library: the file type is not in LegacyDioceseWriteLimits.FileExtensions.</summary>
        public const string FileTypeNotAllowed = "File Must Be A PDF, Word, Excel, PowerPoint, Text, CSV Or Image File.";

        /// <summary>File library: the file is larger than LegacyDioceseWriteLimits.FileMaxSizeBytes.</summary>
        public const string FileTooLarge = "File Must Be 5 MB Or Smaller.";

        /// <summary>File library: the stored file name would be longer than LegacyDioceseWriteLimits.FileNameMaxLength.</summary>
        public const string FileNameTooLong = "File Name Must Be At Most 100 Characters.";

        /// <summary>File library: the id is not a whole number of zero or more.</summary>
        public const string FileIdInvalid = "File Is Not Valid.";

        /// <summary>File library: the title is empty.</summary>
        public const string FileTitleRequired = "Title Is Required.";

        /// <summary>File library: the title is longer than LegacyDioceseWriteLimits.FileTitleMaxLength.</summary>
        public const string FileTitleTooLong = "Title Must Be At Most 50 Characters.";

        /// <summary>File library: the description is longer than LegacyDioceseWriteLimits.FileDescriptionMaxLength.</summary>
        public const string FileDescriptionTooLong = "Description Must Be At Most 2000 Characters.";

        /// <summary>File library: the start date is empty.</summary>
        public const string FileStartDateRequired = "Start Date Is Required.";

        /// <summary>File library: the start date is not a date.</summary>
        public const string FileStartDateInvalid = "Start Date Is Not A Valid Date.";

        /// <summary>File library: the end date is empty.</summary>
        public const string FileEndDateRequired = "End Date Is Required.";

        /// <summary>File library: the end date is not a date.</summary>
        public const string FileEndDateInvalid = "End Date Is Not A Valid Date.";

        /// <summary>File library: the end date is before the start date.</summary>
        public const string FileEndDateBeforeStart = "End Date Cannot Be Before Start Date.";

        /// <summary>File library: Target Schools is empty.</summary>
        public const string FileTargetSchoolsRequired = "Target Schools Is Required.";

        /// <summary>File library: Target Schools is not one of the offered values.</summary>
        public const string FileTargetSchoolsInvalid = "Select Target Schools From The List.";

        /// <summary>File library: Target Audience is empty.</summary>
        public const string FileTargetAudienceRequired = "Target Audience Is Required.";

        /// <summary>File library: Target Audience is not one of the offered values.</summary>
        public const string FileTargetAudienceInvalid = "Select Target Audience From The List.";

        /// <summary>File library: Is Available is neither true nor false.</summary>
        public const string FileIsAvailableInvalid = "Is Available Must Be True Or False.";

        /// <summary>Training: the event name is empty.</summary>
        public const string TrainingTitleRequired = "Event Name Is Required.";

        /// <summary>Training: the event name is longer than LegacyDioceseWriteLimits.TrainingTitleMaxLength.</summary>
        public const string TrainingTitleTooLong = "Event Name Must Be At Most 100 Characters.";

        /// <summary>Training: the content holds no text once it is made safe.</summary>
        public const string TrainingContentRequired = "Content Is Required.";

        /// <summary>Training: the capacity is outside 1 to 32767.</summary>
        public const string TrainingCapacityInvalid = "Capacity Must Be A Whole Number From 1 To 32767.";

        /// <summary>Training: the registration start is empty.</summary>
        public const string TrainingRegistrationStartRequired = "Registration Starts Is Required.";

        /// <summary>Training: the registration start is not a date.</summary>
        public const string TrainingRegistrationStartInvalid = "Registration Starts Is Not A Valid Date.";

        /// <summary>Training: the registration end is empty.</summary>
        public const string TrainingRegistrationEndRequired = "Registration Ends Is Required.";

        /// <summary>Training: the registration end is not a date.</summary>
        public const string TrainingRegistrationEndInvalid = "Registration Ends Is Not A Valid Date.";

        /// <summary>Training: the registration end is before its start.</summary>
        public const string TrainingRegistrationEndBeforeStart = "Registration Ends Cannot Be Before Registration Starts.";

        /// <summary>Training: the event has no session.</summary>
        public const string TrainingSessionsRequired = "Add At Least One Session.";

        /// <summary>Training: two sessions of the event overlap.</summary>
        public const string TrainingSessionsOverlap = "Sessions Must Not Overlap.";

        /// <summary>Training: a session start is empty.</summary>
        public const string TrainingSessionStartRequired = "Start Time Is Required.";

        /// <summary>Training: a session start is not a date and time.</summary>
        public const string TrainingSessionStartInvalid = "Start Time Is Not A Valid Date And Time.";

        /// <summary>Training: a session end is empty.</summary>
        public const string TrainingSessionEndRequired = "End Time Is Required.";

        /// <summary>Training: a session end is not a date and time.</summary>
        public const string TrainingSessionEndInvalid = "End Time Is Not A Valid Date And Time.";

        /// <summary>Training: a session ends at or before its start.</summary>
        public const string TrainingSessionEndNotAfterStart = "End Time Must Be After Start Time.";

        /// <summary>Training: a session starts before the registration start.</summary>
        public const string TrainingSessionStartBeforeRegistration = "Start Time Must Be On Or After Registration Starts.";

        /// <summary>Training: the credit hours of a session are empty.</summary>
        public const string TrainingCreditHoursRequired = "Credit Hours Is Required.";

        /// <summary>Training: the credit hours are not a number above zero with at most two decimals and five characters.</summary>
        public const string TrainingCreditHoursInvalid = "Credit Hours Must Be A Number Greater Than Zero With At Most Two Decimals And Five Characters.";

        /// <summary>Training: the instructor of a session is empty.</summary>
        public const string TrainingInstructorRequired = "Instructor Is Required.";

        /// <summary>Training: the instructor is longer than LegacyDioceseWriteLimits.TrainingInstructorMaxLength.</summary>
        public const string TrainingInstructorTooLong = "Instructor Must Be At Most 100 Characters.";

        /// <summary>Training: the location of a session is empty.</summary>
        public const string TrainingLocationRequired = "Location Is Required.";

        /// <summary>Training: the location is longer than LegacyDioceseWriteLimits.TrainingLocationMaxLength.</summary>
        public const string TrainingLocationTooLong = "Location Must Be At Most 100 Characters.";

        /// <summary>Training: a registration call without an event.</summary>
        public const string TrainingEventRequired = "Training Event Is Required.";

        /// <summary>Training: a registration call without staff members.</summary>
        public const string TrainingUsersRequired = "Select At Least One Staff Member.";

        /// <summary>Training: the user id list is longer than LegacyDioceseWriteLimits.TrainingUsersListMaxLength.</summary>
        public const string TrainingUsersTooMany = "Too Many Staff Members Were Selected: Add Them In Smaller Groups.";

        /// <summary>Training: a user id of the list is not a positive whole number.</summary>
        public const string TrainingUsersInvalid = "Every Staff Member Must Be A Valid User.";

        /// <summary>Certification periods: no staff member.</summary>
        public const string CertificationUserRequired = "Staff Member Is Required.";

        /// <summary>Certification periods: a negative period id.</summary>
        public const string CertificationPeriodInvalid = "Certification Period Is Not Valid.";

        /// <summary>Certification periods: the start year is not a year.</summary>
        public const string CertificationStartYearInvalid = "Start Year Must Be A Valid Year.";

        /// <summary>Certification periods: the end year is not a year.</summary>
        public const string CertificationEndYearInvalid = "End Year Must Be A Valid Year.";

        /// <summary>Certification periods: the start year is after the end year.</summary>
        public const string CertificationRangeInvalid = "The Start Year Cannot Be After The End Year.";
    }

    /// <summary>
    /// Log templates of the checks the Diocese API runs on the legacy write calls.
    /// </summary>
    public static class LegacyDioceseLogMessages
    {
        /// <summary>A legacy 4xx answer (other than 401 and 403) was replaced by a catalog message.</summary>
        public const string LegacyAnswerRejected = "The legacy call {Endpoint} of diocese {DioceseId} answered {LegacyStatus}; the caller got the catalog message";

        /// <summary>The school group list could not be read for the duplicate name check.</summary>
        public const string SchoolGroupListUnavailable = "The legacy school group list of diocese {DioceseId} could not be read; the save of a school group was refused";

        /// <summary>The duplicate name check of a school group failed.</summary>
        public const string SchoolGroupNameCheckFailed = "Error while checking the school group name of diocese {DioceseId}";

        /// <summary>A school group save was refused because the name is taken.</summary>
        public const string SchoolGroupNameTaken = "User {UserId} of diocese {DioceseId} tried to save a second school group with the same name";

        /// <summary>The preparation of a training event save failed.</summary>
        public const string TrainingEventPrepareFailed = "Error while preparing the training event save of diocese {DioceseId}";
    }
}
