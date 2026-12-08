namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Hiring
{
    /// <summary>
    /// Data access of the messages (JobPortal.usp_ApplicationMessage_Manage, script 720) and the interviews (JobPortal.usp_Interview_Manage, script 721) of an
    /// application, phase JP5; used by both sides; the procedures decide the side from the signed-in account.
    /// </summary>
    public interface IHiringRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the thread, newest first, and marks the other side's messages read (usp_ApplicationMessage_Manage ActionId 2).
        /// </summary>
        /// <param name="query">The application and the paging.</param>
        /// <returns>The Result (1, -1, -2) and the page.</returns>
        Task<HiringPageResult<MessageResult>> GetMessagesAsync(MessageQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends a message (usp_ApplicationMessage_Manage ActionId 1).
        /// </summary>
        /// <param name="input">The application and the body.</param>
        /// <returns>The new message id, or a HiringStatus code.</returns>
        Task<HiringResult> SendMessageAsync(MessageDTO input);

        /// <summary>
        /// Proposes an interview (usp_Interview_Manage ActionId 1).
        /// </summary>
        /// <param name="input">The application and the interview.</param>
        /// <returns>The new interview id, or a HiringStatus code.</returns>
        Task<HiringResult> ProposeInterviewAsync(InterviewDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Answers an interview proposal (usp_Interview_Manage ActionId 2).
        /// </summary>
        /// <param name="input">The interview and the note (required to ask for another time).</param>
        /// <param name="answer">InterviewStatus.Accepted or InterviewStatus.AnotherTimeAsked.</param>
        /// <returns>1, or a HiringStatus code.</returns>
        Task<HiringResult> AnswerInterviewAsync(InterviewRefDTO input, InterviewStatus answer);

        /// <summary>
        /// Cancels an interview (usp_Interview_Manage ActionId 3).
        /// </summary>
        /// <param name="input">The interview and the optional note.</param>
        /// <returns>1, or a HiringStatus code.</returns>
        Task<HiringResult> CancelInterviewAsync(InterviewCancelDTO input);

        #endregion PUT Methods
    }
}
