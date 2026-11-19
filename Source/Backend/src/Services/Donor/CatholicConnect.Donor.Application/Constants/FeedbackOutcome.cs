namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The outcome codes of Donor.usp_Feedback_Manage (column Outcome, script 028). The values are written by the procedure and never change;
    /// FeedbackService maps them to a status and a message.
    /// </summary>
    public enum FeedbackOutcome
    {
        /// <summary>The feedback or the reply was saved.</summary>
        Done = 1,

        /// <summary>The organisation, the event or the feedback is not the caller's.</summary>
        NotFound = 2,

        /// <summary>The feedback has a reply already.</summary>
        AlreadyReplied = 3
    }
}
