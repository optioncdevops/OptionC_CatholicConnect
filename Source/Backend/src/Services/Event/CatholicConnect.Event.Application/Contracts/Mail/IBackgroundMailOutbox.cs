namespace CatholicConnect.Event.Application.Contracts.Mail
{
    /// <summary>
    /// A mail waiting in the background queue: the subject, the inner HTML of the body (the branded shell is added by the mail service) and the recipient.
    /// </summary>
    /// <param name="Subject">Subject line.</param>
    /// <param name="Body">Inner HTML of the mail.</param>
    /// <param name="To">Recipient address.</param>
    public sealed record QueuedMail(string Subject, string Body, string To);

    /// <summary>
    /// The queue a service puts a mail in so the request does not wait for the mail server (test report D65: the time of the forgot-password answer must not tell whether an
    /// e-mail address has an account).
    /// </summary>
    public interface IBackgroundMailOutbox
    {
        /// <summary>
        /// Puts a mail in the queue and returns at once; the MailQueueWorker sends it.
        /// </summary>
        /// <param name="mail">The mail to send.</param>
        void Enqueue(QueuedMail mail);
    }
}
