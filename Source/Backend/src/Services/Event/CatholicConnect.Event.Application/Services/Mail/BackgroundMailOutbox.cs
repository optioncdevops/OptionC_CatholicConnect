using System.Threading.Channels;

namespace CatholicConnect.Event.Application.Services.Mail
{
    /// <summary>
    /// The in-memory queue of the mails the API sends in the background: one writer side for the services (<see cref="IBackgroundMailOutbox"/>) and one reader for the
    /// MailQueueWorker. Registered as a singleton; a mail that is still queued when the host stops is lost, which is acceptable for a mail the user can ask for again.
    /// </summary>
    public sealed class BackgroundMailOutbox: IBackgroundMailOutbox
    {
        private readonly Channel<QueuedMail> _channel = Channel.CreateUnbounded<QueuedMail>(new UnboundedChannelOptions { SingleReader = true });

        /// <summary>
        /// Puts a mail in the queue and returns at once.
        /// </summary>
        /// <param name="mail">The mail to send.</param>
        public void Enqueue(QueuedMail mail)
        {
            ArgumentNullException.ThrowIfNull(mail);
            _channel.Writer.TryWrite(mail);
        }

        /// <summary>
        /// Reads the queued mails one by one, waiting while the queue is empty, until the token is cancelled.
        /// </summary>
        /// <param name="cancellationToken">Signalled when the host stops.</param>
        /// <returns>The mails in the order they were queued.</returns>
        public IAsyncEnumerable<QueuedMail> ReadAllAsync(CancellationToken cancellationToken)
        {
            return _channel.Reader.ReadAllAsync(cancellationToken);
        }
    }
}
