namespace CatholicConnect.Parish.API.Workers
{
    /// <summary>
    /// The background worker of the document due-date reminder (Documents Center phase DC2): every DocumentReminder:IntervalMinutes it lets IDocumentLibraryService
    /// notify the parishioners of the documents whose due date is near. Runs only in the Parish API; two instances never remind the same document twice (the
    /// procedure claims the rows with UPDLOCK and READPAST and stamps each document with the due date it reminded). The service never throws, so a failing round
    /// never stops the host; each round gets its own dependency injection scope. With DocumentReminder:Enabled false the worker does nothing.
    /// </summary>
    public sealed class DocumentReminderWorker(IServiceScopeFactory scopeFactory, IOptions<DocumentReminderSetting> options): BackgroundService
    {
        /// <summary>
        /// Runs the rounds until the host stops.
        /// </summary>
        /// <param name="stoppingToken">Signalled when the host stops.</param>
        /// <returns>A task that ends when the host stops, or at once when the job is switched off.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var setting = options.Value;
            if (!setting.Enabled)
            {
                return;
            }

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, setting.IntervalMinutes)));
            do
            {
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IDocumentLibraryService>();
                _ = await service.SendDueRemindersAsync(setting);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
