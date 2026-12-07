namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Seminarian
{
    /// <summary>
    /// The columns a seminarian shows in the list and on the profile header: number, sponsor, path, stage, year level, status and the caller's access.
    /// </summary>
    public class SeminarianBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the number (SEM-00001).</summary>
        public string SeminarianNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the sponsor's name.</summary>
        public string? SponsorName { get; set; }

        /// <summary>Gets or sets the sponsor type: 1 Diocese, 2 Congregation.</summary>
        public byte SponsorType { get; set; }

        /// <summary>Gets or sets the path: 1 Minor Seminary, 2 College, 3 Pre-Theology.</summary>
        public byte Path { get; set; }

        /// <summary>Gets or sets the current stage, or null.</summary>
        public byte? StageId { get; set; }

        /// <summary>Gets or sets the name of the current stage, or null.</summary>
        public string? StageName { get; set; }

        /// <summary>Gets or sets the current year level, or null.</summary>
        public string? YearLevel { get; set; }

        /// <summary>Gets or sets the name of the Formator, or null.</summary>
        public string? FormatorName { get; set; }

        /// <summary>Gets or sets the status: 1 Active, 2 On Leave, 3 Withdrawn, 4 Dismissed, 5 Ordained Deacon, 6 Ordained Priest, 7 Closed.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the day he entered.</summary>
        public DateTime EntryDate { get; set; }

        /// <summary>Gets or sets the caller's access: 1 Full, 2 Summary (0 None only on a refused profile).</summary>
        public byte Access { get; set; }
    }

    /// <summary>
    /// One row of the list of seminarians.
    /// </summary>
    public class SeminarianListResult: SeminarianBaseResult
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether a leave waits for the sponsor's approval ("Leave - Awaiting Sponsor").</summary>
        public bool LeaveAwaitingSponsor { get; set; }
    }

    /// <summary>
    /// The profile of a seminarian (Summary access: the personal contact, the spiritual director and the guardian are null).
    /// </summary>
    public class SeminarianProfileResult: SeminarianBaseResult
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the middle name, or null.</summary>
        public string? MiddleName { get; set; }

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the religious name, or null.</summary>
        public string? ReligiousName { get; set; }

        /// <summary>Gets or sets the date of birth.</summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>Gets or sets the age today.</summary>
        public int Age { get; set; }

        /// <summary>Gets or sets the e-mail, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the mobile number (Full access), or null.</summary>
        public string? Mobile { get; set; }

        /// <summary>Gets or sets the current year level identifier, or null.</summary>
        public int? YearLevelId { get; set; }

        /// <summary>Gets or sets a value indicating whether he is a professed religious (no Candidacy).</summary>
        public bool IsProfessedReligious { get; set; }

        /// <summary>Gets or sets the sponsor's contact person, or null.</summary>
        public string? SponsorContact { get; set; }

        /// <summary>Gets or sets the spiritual director's name (Full access; name and dates only), or null.</summary>
        public string? SpiritualDirector { get; set; }

        /// <summary>Gets or sets since when, or null.</summary>
        public DateTime? SpiritualDirectorFrom { get; set; }

        /// <summary>Gets or sets the address line (Full access), or null.</summary>
        public string? AddressLine { get; set; }

        /// <summary>Gets or sets the city (Full access), or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state (Full access), or null.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the home parish, or null.</summary>
        public string? HomeParish { get; set; }

        /// <summary>Gets or sets the parent or guardian (Full access), or null.</summary>
        public string? GuardianName { get; set; }

        /// <summary>Gets or sets the e-mail of the parent or guardian (Full access), or null.</summary>
        public string? GuardianEmail { get; set; }

        /// <summary>Gets or sets the phone of the parent or guardian (Full access), or null.</summary>
        public string? GuardianPhone { get; set; }

        /// <summary>Gets or sets the consent: 0 Not Signed, 1 Signed, 2 Revoked.</summary>
        public byte ConsentStatus { get; set; }

        /// <summary>Gets or sets when the consent was signed, or null.</summary>
        public DateTime? ConsentSignedOn { get; set; }

        /// <summary>Gets or sets when the consent was revoked, or null.</summary>
        public DateTime? ConsentRevokedOn { get; set; }

        /// <summary>Gets or sets the start of the open leave, or null.</summary>
        public DateTime? LeaveStart { get; set; }

        /// <summary>Gets or sets the expected return of the open leave, or null.</summary>
        public DateTime? LeaveExpectedReturn { get; set; }

        /// <summary>Gets or sets the sponsor's approval of the open leave: 1 Pending, 2 Approved, 3 Not Approved, or null.</summary>
        public byte? LeaveSponsorApproval { get; set; }

        /// <summary>Gets or sets the days in the current stage (approved leave excluded), or null.</summary>
        public int? DaysInStage { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may use Change Status (Full access and Formation Decisions).</summary>
        public bool CanChangeStatus { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller holds the Confidential Documents right.</summary>
        public bool CanSeeRestricted { get; set; }
    }

    /// <summary>
    /// One stage of the stage history.
    /// </summary>
    public class StageHistoryResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the stage.</summary>
        public byte StageId { get; set; }

        /// <summary>Gets or sets the stage name.</summary>
        public string StageName { get; set; } = string.Empty;

        /// <summary>Gets or sets the year level, or null.</summary>
        public string? YearLevel { get; set; }

        /// <summary>Gets or sets the first day, or null.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets the last day, or null while current.</summary>
        public DateTime? EndDate { get; set; }

        /// <summary>Gets or sets the status: 2 Current, 3 Completed.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the days of approved leave.</summary>
        public int PausedDays { get; set; }

        /// <summary>Gets or sets a value indicating whether the stage was skipped into.</summary>
        public bool IsSkip { get; set; }

        /// <summary>Gets or sets the reason (Full access), or null.</summary>
        public string? Reason { get; set; }

        /// <summary>Gets or sets the days in the stage (approved leave excluded).</summary>
        public int Days { get; set; }
    }

    /// <summary>
    /// One paper of the profile (the latest version).
    /// </summary>
    public class SeminarianDocumentResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the document name.</summary>
        public string DocumentName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name.</summary>
        public string? FileName { get; set; }

        /// <summary>Gets or sets the version.</summary>
        public int VersionNumber { get; set; }

        /// <summary>Gets or sets a value indicating whether the paper needs the Confidential Documents right.</summary>
        public bool IsConfidential { get; set; }

        /// <summary>Gets or sets the verification: 1 Pending, 2 Verified, 3 Rejected.</summary>
        public byte VerificationStatus { get; set; }

        /// <summary>Gets or sets when it was uploaded (UTC).</summary>
        public DateTime UploadedAt { get; set; }
    }

    /// <summary>
    /// One entry of the history of a seminarian (his audit rows, newest first).
    /// </summary>
    public class SeminarianHistoryResult
    {
        /// <summary>Gets or sets when it happened (UTC).</summary>
        public DateTime At { get; set; }

        /// <summary>Gets or sets who did it.</summary>
        public string? By { get; set; }

        /// <summary>Gets or sets what happened.</summary>
        public string? Text { get; set; }
    }

    /// <summary>
    /// The Minor Seminary transition of a seminarian.
    /// </summary>
    public class MinorTransitionResult
    {
        /// <summary>Gets or sets the day of the transition.</summary>
        public DateTime TransitionDate { get; set; }

        /// <summary>Gets or sets the minor seminary.</summary>
        public string? FromSeminary { get; set; }

        /// <summary>Gets or sets where he went, or null.</summary>
        public string? ToSeminary { get; set; }

        /// <summary>Gets or sets a value indicating whether the minor seminary was completed.</summary>
        public bool IsCompleted { get; set; }

        /// <summary>Gets or sets when it was completed, or null.</summary>
        public DateTime? CompletionDate { get; set; }

        /// <summary>Gets or sets the recommendation, or null.</summary>
        public string? Recommendation { get; set; }

        /// <summary>Gets or sets the new path: 2 College, 3 Pre-Theology, or null.</summary>
        public byte? NewPath { get; set; }

        /// <summary>Gets or sets the outcome: 1 Continued, 2 Not Continued.</summary>
        public byte Outcome { get; set; }

        /// <summary>Gets or sets why he did not continue, or null.</summary>
        public string? NotContinuedReason { get; set; }
    }

    /// <summary>
    /// The profile page: the profile, the stage history, the papers, the history and the transition.
    /// </summary>
    public class SeminarianDetailResult
    {
        /// <summary>Gets or sets the profile.</summary>
        public SeminarianProfileResult Profile { get; set; } = new();

        /// <summary>Gets or sets the stage history (Summary access: the current stage).</summary>
        public List<StageHistoryResult> StageHistory { get; set; } = [];

        /// <summary>Gets or sets the papers (Full access).</summary>
        public List<SeminarianDocumentResult> Documents { get; set; } = [];

        /// <summary>Gets or sets the history (Full access).</summary>
        public List<SeminarianHistoryResult> History { get; set; } = [];

        /// <summary>Gets or sets the Minor Seminary transition, or null.</summary>
        public MinorTransitionResult? Transition { get; set; }
    }

    /// <summary>
    /// A status change reason with the changes it is offered for.
    /// </summary>
    public class ReasonOptionResult: AdmissionOptionResult
    {
        /// <summary>Gets or sets the change types it applies to, comma separated, or null for every type.</summary>
        public string? AppliesTo { get; set; }
    }

    /// <summary>
    /// The lists of the Seminarians pages: stages, year levels, Formators, status change reasons and the other seminaries.
    /// </summary>
    public class SeminarianLookupsResult
    {
        /// <summary>Gets or sets the stages.</summary>
        public List<AdmissionOptionResult> Stages { get; set; } = [];

        /// <summary>Gets or sets the active year levels.</summary>
        public List<YearLevelOptionResult> YearLevels { get; set; } = [];

        /// <summary>Gets or sets the Formators whose access has not ended.</summary>
        public List<AdmissionOptionResult> Formators { get; set; } = [];

        /// <summary>Gets or sets the status change reasons.</summary>
        public List<ReasonOptionResult> Reasons { get; set; } = [];

        /// <summary>Gets or sets the other active seminaries of the portal.</summary>
        public List<AdmissionOptionResult> Seminaries { get; set; } = [];
    }
}
