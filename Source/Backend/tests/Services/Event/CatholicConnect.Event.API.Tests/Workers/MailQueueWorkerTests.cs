
namespace CatholicConnect.Event.API.Tests.Workers
{
    /// <summary>
    /// Tests for <see cref="MailQueueWorker"/>: a queued mail is sent through the scoped mail service, and a failing send does not stop the worker.
    /// </summary>
    public class MailQueueWorkerTests
    {
        /// <summary>
        /// Hand-written fake of ISmtpMailService: records the recipients and throws for the address "bad@example.org".
        /// </summary>
        private sealed class RecordingMailService: ISmtpMailService
        {
            /// <summary>Gets the recipients of the mails sent.</summary>
            public List<string> Sent { get; } = [];

            /// <summary>Returns the content unchanged.</summary>
            /// <param name="mailContent">The content.</param>
            /// <returns>The same content.</returns>
            public string FormatMailContent(string mailContent)
            {
                return mailContent;
            }

            /// <summary>Records the recipient; throws for the bad address.</summary>
            /// <param name="mailSubject">Ignored.</param>
            /// <param name="mailContent">Ignored.</param>
            /// <param name="toAddress">The recipient.</param>
            /// <param name="cCAddress">Ignored.</param>
            /// <param name="attachmentFile">Ignored.</param>
            /// <param name="bCCAddress">Ignored.</param>
            /// <param name="cancellationToken">Ignored.</param>
            /// <returns>True.</returns>
            public Task<bool> SendMailAsync(string mailSubject, string mailContent, string toAddress, string cCAddress = "", string attachmentFile = "", string bCCAddress = "", CancellationToken cancellationToken = default)
            {
                Sent.Add(toAddress);
                return toAddress == "bad@example.org" ? throw new InvalidOperationException("test") : Task.FromResult(true);
            }
        }

        [Fact]
        public async Task Worker_SendsQueuedMails_AndSurvivesAFailingSend()
        {
            var mailService = new RecordingMailService();
            var services = new ServiceCollection();
            services.AddScoped<ISmtpMailService>(_ => mailService);
            using var provider = services.BuildServiceProvider();
            var outbox = new BackgroundMailOutbox();
            outbox.Enqueue(new QueuedMail("s", "b", "bad@example.org"));
            outbox.Enqueue(new QueuedMail("s", "b", "good@example.org"));
            using var worker = new MailQueueWorker(outbox, provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<MailQueueWorker>.Instance);

            await worker.StartAsync(CancellationToken.None);
            for (int i = 0; i < 100 && mailService.Sent.Count < 2; i++)
            {
                await Task.Delay(20);
            }

            await worker.StopAsync(CancellationToken.None);

            Assert.Equal(["bad@example.org", "good@example.org"], mailService.Sent);
        }
    }
}
