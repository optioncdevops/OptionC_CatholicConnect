namespace CatholicConnect.Seminary.Infrastructure.Constants
{
    /// <summary>
    /// Field limits, fixed values and procedure outcomes of module 3 (Admissions; scripts 616 and 629). The lengths equal the columns of Seminary.Application, Seminary.ApplicationItem and
    /// Seminary.Document; the validators (API) and the parameter sizes of the repository both use them; the frontend validators mirror them.
    /// </summary>
    public static class AdmissionLimits
    {
        /// <summary>Maximum length of a first, middle or last name.</summary>
        public const int NameMaxLength = 100;

        /// <summary>Maximum length of the address line and the home parish.</summary>
        public const int AddressMaxLength = 200;

        /// <summary>Maximum length of the city and the state.</summary>
        public const int CityMaxLength = 100;

        /// <summary>Maximum length of the sponsor contact and the guardian name.</summary>
        public const int ContactMaxLength = 150;

        /// <summary>Maximum length of a parent's occupation and of the ethnicity (script 866).</summary>
        public const int OccupationMaxLength = 100;

        /// <summary>Maximum length of the intended academic year ("2027-2028").</summary>
        public const int StartYearMaxLength = 20;

        /// <summary>Maximum length of the reason for a later starting stage and of a checklist note.</summary>
        public const int ReasonMaxLength = 500;

        /// <summary>Maximum length of the prior formation and of a return reason.</summary>
        public const int LongTextMaxLength = 1000;

        /// <summary>Maximum number of education rows.</summary>
        public const int EducationMaxRows = 10;

        /// <summary>Maximum length of a school, program or years text of an education row.</summary>
        public const int EducationTextMaxLength = 150;

        /// <summary>Maximum length of a stored or original file name.</summary>
        public const int FileNameMaxLength = 260;

        /// <summary>Maximum length of a content type.</summary>
        public const int ContentTypeMaxLength = 100;

        /// <summary>The largest paper accepted: 10 MB (URD 10.1 asks for a configured maximum and names no number; this value is an assumption to confirm).</summary>
        public const long FileMaxBytes = 10L * 1024 * 1024;

        /// <summary>The folder under Doc_BasePath that holds the Seminary.Document files, one sub-folder per seminary (Seminary/Application/Documents/{SeminaryId}); papers keep their folder after Accept.</summary>
        public const string DocumentFolder = "Seminary/Application/Documents";

        /// <summary>The youngest applicant.</summary>
        public const int MinimumAge = 12;

        /// <summary>The age under which a parent or guardian is required.</summary>
        public const int AdultAge = 18;

        /// <summary>The first path (1 Minor Seminary).</summary>
        public const int PathMinor = 1;

        /// <summary>The last path (3 Pre-Theology).</summary>
        public const int PathLast = 3;

        /// <summary>Sponsor type 1 Diocese.</summary>
        public const int SponsorDiocese = 1;

        /// <summary>Sponsor type 2 Congregation.</summary>
        public const int SponsorCongregation = 2;

        /// <summary>The first application status (1 New).</summary>
        public const int StatusFirst = 1;

        /// <summary>The last application status (5 Returned).</summary>
        public const int StatusLast = 5;

        /// <summary>Checklist status 1 Missing.</summary>
        public const int ItemMissing = 1;

        /// <summary>Checklist status 3 Waived.</summary>
        public const int ItemWaived = 3;

        /// <summary>Sort column of the list: received date (the default, newest first).</summary>
        public const string SortByReceivedOn = "ReceivedOn";

        /// <summary>Sort column of the list: applicant name.</summary>
        public const string SortByApplicant = "Applicant";

        /// <summary>Sort column of the list: status.</summary>
        public const string SortByStatus = "Status";

        /// <summary>Procedure outcome: the application, row or document is not found in the caller's seminary.</summary>
        public const int ResultNotFound = -6;

        /// <summary>Procedure outcome: the paper is confidential and the caller lacks the Confidential Documents right (the refusal is audited).</summary>
        public const int ResultConfidential = -9;

        /// <summary>Procedure outcome: the application is closed (Accepted or Returned).</summary>
        public const int ResultClosed = -10;

        /// <summary>Procedure outcome: the application is not Ready.</summary>
        public const int ResultNotReady = -11;

        /// <summary>Procedure outcome: the state is not an active state of the chosen country (script 645; nothing is saved).</summary>
        public const int ResultStateNotInCountry = -12;

        /// <summary>Length of the zip code (Seminary.Application.ZipCode, script 645).</summary>
        public const int ZipCodeMaxLength = 20;
    }
}
