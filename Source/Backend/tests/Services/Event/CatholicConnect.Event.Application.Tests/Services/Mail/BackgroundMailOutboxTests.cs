namespace CatholicConnect.Event.Application.Tests.Services.Mail
{
    /// <summary>
    /// Tests for <see cref="BackgroundMailOutbox"/>: a mail is accepted at once and read back in the order it was queued.
    /// </summary>
    public class BackgroundMailOutboxTests
    {
        [Fact]
        public async Task Enqueue_ReturnsAtOnceAndTheMailsAreReadInOrder()
        {
            var queue = new BackgroundMailOutbox();
            queue.Enqueue(new QueuedMail("one", "body one", "a@example.org"));
            queue.Enqueue(new QueuedMail("two", "body two", "b@example.org"));
            using var source = new CancellationTokenSource();
            var read = new List<string>();

            await foreach (var mail in queue.ReadAllAsync(source.Token))
            {
                read.Add(mail.Subject);
                if (read.Count == 2)
                {
                    await source.CancelAsync();
                    break;
                }
            }

            Assert.Equal(["one", "two"], read);
        }

        [Fact]
        public void Enqueue_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new BackgroundMailOutbox().Enqueue(null!));
        }
    }
}
