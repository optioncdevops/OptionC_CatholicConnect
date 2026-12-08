namespace CatholicConnect.JobPortal.Application.Contracts.Application
{
    /// <summary>
    /// Business contract of Easy Apply, My Applications and Apply on the employer's website (phase JP4, D4-8 to D4-11) of the signed-in Job Seeker.
    /// </summary>
    public interface IApplicationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the apply form of a visible job with apply method 1.
        /// </summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>ResultArgs with an ApplyFormResult, NotFound for a job out of reach, or Conflict when the seeker already applied.</returns>
        Task<ResultArgs> GetApplyFormAsync(int jobId);

        /// <summary>
        /// Returns one page of My Applications.
        /// </summary>
        /// <param name="query">The status filter and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of MyApplicationRowResult.</returns>
        Task<ResultArgs> GetMyApplicationsAsync(MyApplicationsQueryDTO query);

        /// <summary>
        /// Returns one application of the seeker.
        /// </summary>
        /// <param name="id">The application id.</param>
        /// <returns>ResultArgs with a MyApplicationResult, or NotFound.</returns>
        Task<ResultArgs> GetMyApplicationAsync(int id);

        /// <summary>
        /// Returns one page of the thread of the seeker's application (phase JP5, D5-8) and marks the employer's messages read.
        /// </summary>
        /// <param name="query">The application and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of MessageResult, or the refusal.</returns>
        Task<ResultArgs> GetApplicationMessagesAsync(MessageQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the files of an application and records it.
        /// </summary>
        /// <param name="input">The multipart input of Apply.</param>
        /// <returns>ResultArgs with the new id (Created), or the refusal.</returns>
        Task<ResultArgs> ApplyAsync(ApplyDTO input);

        /// <summary>
        /// Records a click on the employer's link and returns the link.
        /// </summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>ResultArgs with an ExternalLinkResult, or the refusal.</returns>
        Task<ResultArgs> OpenExternalLinkAsync(int jobId);

        /// <summary>
        /// Sends a message of the seeker on the own application (phase JP5, D5-8).
        /// </summary>
        /// <param name="input">The application and the body.</param>
        /// <returns>ResultArgs with the new id, or the refusal.</returns>
        Task<ResultArgs> SendApplicationMessageAsync(MessageDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets or clears "I applied" on a job whose link the seeker opened.
        /// </summary>
        /// <param name="input">The job and the mark.</param>
        /// <returns>ResultArgs with the job id, or the refusal.</returns>
        Task<ResultArgs> MarkExternalAppliedAsync(MarkExternalAppliedDTO input);

        /// <summary>
        /// Withdraws an application of the seeker.
        /// </summary>
        /// <param name="id">The application id.</param>
        /// <returns>ResultArgs with the application id, or the refusal.</returns>
        Task<ResultArgs> WithdrawApplicationAsync(int id);

        /// <summary>
        /// Accepts an interview proposal of the seeker's application (phase JP5, D5-9).
        /// </summary>
        /// <param name="id">The interview id.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AcceptInterviewAsync(int id);

        /// <summary>
        /// Asks for another time for an interview proposal, with the times that suit the seeker (phase JP5, D5-9).
        /// </summary>
        /// <param name="input">The interview and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AskAnotherTimeAsync(InterviewAnswerDTO input);

        #endregion PUT Methods
    }
}
