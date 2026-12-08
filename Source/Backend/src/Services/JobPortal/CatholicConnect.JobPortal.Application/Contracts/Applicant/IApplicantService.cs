namespace CatholicConnect.JobPortal.Application.Contracts.Applicant
{
    /// <summary>
    /// The poster's side of the applications of a job (phase JP5, PHASE.md F1 to F5): applicants, details, files, status and notes, messages and interviews;
    /// always scoped to the posting unit of the signed-in account.
    /// </summary>
    public interface IApplicantService
    {
        #region GET Methods

        /// <summary>
        /// Returns the job title, state, openings and the count of each status of a job of the unit.
        /// </summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>ResultArgs with an ApplicantCountsResult, or NotFound.</returns>
        Task<ResultArgs> GetApplicantCountsAsync(int jobId);

        /// <summary>
        /// Returns one page of the applicants of a job of the unit.
        /// </summary>
        /// <param name="query">The job, the filters, the search, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of ApplicantRowResult, or the refusal.</returns>
        Task<ResultArgs> GetApplicantsAsync(ApplicantQueryDTO query);

        /// <summary>
        /// Returns one applicant of the unit and marks it viewed.
        /// </summary>
        /// <param name="id">The application id.</param>
        /// <returns>ResultArgs with an ApplicantResult, or NotFound.</returns>
        Task<ResultArgs> GetApplicantAsync(int id);

        /// <summary>
        /// Returns a stored file of an applicant of the unit as an attachment.
        /// </summary>
        /// <param name="applicationId">The application id.</param>
        /// <param name="fileId">The file id.</param>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound.</returns>
        Task<ResultArgs> GetApplicantFileAsync(int applicationId, int fileId);

        /// <summary>
        /// Returns one page of the thread of an application of the unit and marks the applicant's messages read.
        /// </summary>
        /// <param name="query">The application and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of MessageResult, or the refusal.</returns>
        Task<ResultArgs> GetApplicantMessagesAsync(MessageQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a private note of the unit to an application.
        /// </summary>
        /// <param name="input">The application and the note.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        Task<ResultArgs> AddApplicantNoteAsync(ApplicantNoteDTO input);

        /// <summary>
        /// Sends a message of the employer on an application of the unit.
        /// </summary>
        /// <param name="input">The application and the body.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        Task<ResultArgs> SendApplicantMessageAsync(MessageDTO input);

        /// <summary>
        /// Proposes an interview on a Shortlisted application of the unit.
        /// </summary>
        /// <param name="input">The application and the interview.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        Task<ResultArgs> ProposeInterviewAsync(InterviewDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the status of an application of the unit against the status the poster saw.
        /// </summary>
        /// <param name="input">The application, the expected and the new status, the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangeApplicantStatusAsync(ApplicantStatusDTO input);

        /// <summary>
        /// Cancels a Proposed or Accepted interview of the unit that has not started.
        /// </summary>
        /// <param name="input">The interview and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CancelInterviewAsync(InterviewCancelDTO input);

        #endregion PUT Methods
    }
}
