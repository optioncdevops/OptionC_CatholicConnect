namespace CatholicConnect.Event.API.Workers
{
    /// <summary>
    /// Sends the mails of the background queue one by one, off the request thread, so a request never waits for the mail server (test report D65). A mail that cannot be sent is
    /// logged and dropped; the worker keeps running.
    /// </summary>
    /// <param name="queue">The queue the services put their mails in.</param>
    /// <param name="scopeFactory">Creates the scope of each send, because the mail service is scoped.</param>
    /// <param name="logger">Logger.</param>
    public sealed class MailQueueWorker(BackgroundMailOutbox queue, IServiceScopeFactory scopeFactory, ILogger<MailQueueWorker> logger): BackgroundService
    {
        /// <summary>
        /// Reads the queue until the host stops and sends each mail.
        /// </summary>
        /// <param name="stoppingToken">Signalled when the host stops.</param>
        /// <returns>A task that completes when the host stops.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await foreach (var mail in queue.ReadAllAsync(stoppingToken))
                {
                    try
                    {
                        using var scope = scopeFactory.CreateScope();
                        var mailService = scope.ServiceProvider.GetRequiredService<ISmtpMailService>();
                        bool sent = await mailService.SendMailAsync(mail.Subject, mail.Body, mail.To, cancellationToken: stoppingToken);
                        if (!sent)
                        {
                            AppLogger.LogInformation(logger, null, EventLogMessages.QueuedMailNotSent);
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        AppLogger.LogError(logger, ex, EventLogMessages.QueuedMailFailed);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // The host is stopping: nothing to send any more.
            }
        }
    }
}
