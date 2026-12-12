namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ILivestreamRepository, IVideoRepository and IAdorationRepository: records every call, answers the configured outcome and throws when configured.
    /// </summary>
    public sealed class FakeLivestreamRepository: ILivestreamRepository, IVideoRepository, IAdorationRepository
    {
        /// <summary>Gets or sets the outcome of the progress, the sign-up and the cancel.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records a call, throws when configured, otherwise returns the value.</summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="value">The value to return.</param>
        /// <returns>The value.</returns>
        public Task<T> Record<T>(string name, T value)
        {
            Calls.Add(name);
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(value);
        }

        /// <summary>Records GetLivestreamAsync.</summary>
        /// <returns>A tab with a featured event and one homily.</returns>
        public Task<LivestreamResult> GetLivestreamAsync()
        {
            return Record(nameof(GetLivestreamAsync), new LivestreamResult { Featured = new LivestreamEventResult { Id = 1, Status = 3 }, Homilies = [new HomilyResult { Id = 2 }] });
        }

        /// <summary>Records SaveProgressAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<VideoSaveResult> SaveProgressAsync(VideoProgressDTO input)
        {
            return Record(nameof(SaveProgressAsync), new VideoSaveResult { Result = Outcome });
        }

        /// <summary>Records GetAdorationAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A day with one hour.</returns>
        public Task<AdorationResult> GetAdorationAsync(AdorationQueryDTO query)
        {
            return Record(nameof(GetAdorationAsync), new AdorationResult { Location = "Church", Hours = [new AdorationHourResult { Id = 1, StartHour = 9, Adorers = 3 }] });
        }

        /// <summary>Records SignUpAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AdorationSaveResult> SignUpAsync(AdorationDTO input)
        {
            return Record(nameof(SignUpAsync), new AdorationSaveResult { Result = Outcome });
        }

        /// <summary>Records CancelAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AdorationSaveResult> CancelAsync(int id)
        {
            return Record(nameof(CancelAsync), new AdorationSaveResult { Result = Outcome });
        }
    }
}
