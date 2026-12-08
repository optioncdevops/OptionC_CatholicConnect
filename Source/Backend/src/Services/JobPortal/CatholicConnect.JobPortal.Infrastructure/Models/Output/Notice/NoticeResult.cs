namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Notice
{
    /// <summary>
    /// One in-app notice (NoticeController.GetNotices, usp_Notice_Manage 4, PHASE.md D5-11). No text is stored: the service builds Text from the catalog with the
    /// kind, the job title, the hiring name, the applicant's name, the status and the count, which are never answered themselves.
    /// </summary>
    public class NoticeResult
    {
        /// <summary>Gets or sets the notice id.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the kind (NoticeKind).</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the sentence (built by the service).</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets when it was raised or last raised (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets a value indicating whether it was read.</summary>
        public bool IsRead { get; set; }

        /// <summary>Gets or sets the job (the target of kind 1), or null.</summary>
        public int? JobId { get; set; }

        /// <summary>Gets or sets the application (the target of the other kinds), or null.</summary>
        public int? ApplicationId { get; set; }

        /// <summary>Gets or sets the job alert (the target of kind 9, phase JP6: the Alert Jobs page), or null.</summary>
        public int? JobAlertId { get; set; }

        /// <summary>Gets or sets the interview of kinds 5 to 8; only the service reads it.</summary>
        [JsonIgnore]
        public int? InterviewId { get; set; }

        /// <summary>Gets or sets the new status of kind 3; only the service reads it.</summary>
        [JsonIgnore]
        public int? Status { get; set; }

        /// <summary>Gets or sets the coalesced count of kinds 1 and 4; only the service reads it.</summary>
        [JsonIgnore]
        public int Count { get; set; }

        /// <summary>Gets or sets the job title; only the service reads it.</summary>
        [JsonIgnore]
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the hiring name; only the service reads it.</summary>
        [JsonIgnore]
        public string HiringName { get; set; } = string.Empty;

        /// <summary>Gets or sets the applicant's name; only the service reads it.</summary>
        [JsonIgnore]
        public string ApplicantName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the recipient is the applicant (decides the sentence of kind 4); only the service reads it.</summary>
        [JsonIgnore]
        public bool IsApplicantSide { get; set; }

        /// <summary>Gets or sets the alert's name of kind 9 (the seeker's own text); only the service reads it.</summary>
        [JsonIgnore]
        public string AlertName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The unread count (NoticeController.GetUnreadNoticeCount, usp_Notice_Manage 3): the badge.
    /// </summary>
    public class NoticeCountResult
    {
        /// <summary>Gets or sets 1, or -2 when the account is not current; only the service reads it.</summary>
        [JsonIgnore]
        public int Result { get; set; }

        /// <summary>Gets or sets the number of unread notices.</summary>
        public int Count { get; set; }
    }
}
