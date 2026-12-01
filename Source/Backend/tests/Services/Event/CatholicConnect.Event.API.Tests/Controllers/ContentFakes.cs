namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ISpeakerService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeSpeakerService: ISpeakerService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last body or query received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int LastEventId { get; private set; }

        /// <summary>Gets the last speaker identifier received.</summary>
        public int LastId { get; private set; }

        /// <summary>Records GetSpeakerListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSpeakerListAsync(EventContentQueryDTO query)
        {
            Calls.Add(nameof(GetSpeakerListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSpeakerByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSpeakerByIdAsync(int eventId, int id)
        {
            Calls.Add(nameof(GetSpeakerByIdAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetExistingUserListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetExistingUserListAsync(EventContentQueryDTO query)
        {
            Calls.Add(nameof(GetExistingUserListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSpeakerLogoAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSpeakerLogoAsync(int eventId, int id)
        {
            Calls.Add(nameof(GetSpeakerLogoAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }

        /// <summary>Records AddSpeakerAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddSpeakerAsync(int eventId, SpeakerDTO input)
        {
            Calls.Add(nameof(AddSpeakerAsync));
            LastEventId = eventId;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UploadSpeakerLogoAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadSpeakerLogoAsync(int eventId, int id, EventLogoDTO input)
        {
            Calls.Add(nameof(UploadSpeakerLogoAsync));
            (LastEventId, LastId) = (eventId, id);
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateSpeakerAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateSpeakerAsync(int eventId, int id, SpeakerDTO input)
        {
            Calls.Add(nameof(UpdateSpeakerAsync));
            (LastEventId, LastId) = (eventId, id);
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeleteSpeakerAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSpeakerAsync(int eventId, int id)
        {
            Calls.Add(nameof(DeleteSpeakerAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeleteSpeakerLogoAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The speaker identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSpeakerLogoAsync(int eventId, int id)
        {
            Calls.Add(nameof(DeleteSpeakerLogoAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of ISponsorService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakeSponsorService: ISponsorService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last body or query received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int LastEventId { get; private set; }

        /// <summary>Gets the last sponsor identifier received.</summary>
        public int LastId { get; private set; }

        /// <summary>Records GetSponsorListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSponsorListAsync(EventContentQueryDTO query)
        {
            Calls.Add(nameof(GetSponsorListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSponsorshipTypesAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSponsorshipTypesAsync(int eventId)
        {
            Calls.Add(nameof(GetSponsorshipTypesAsync));
            LastEventId = eventId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSponsorByIdAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSponsorByIdAsync(int eventId, int id)
        {
            Calls.Add(nameof(GetSponsorByIdAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSponsorLogoAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSponsorLogoAsync(int eventId, int id)
        {
            Calls.Add(nameof(GetSponsorLogoAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }

        /// <summary>Records AddSponsorAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddSponsorAsync(int eventId, SponsorDTO input)
        {
            Calls.Add(nameof(AddSponsorAsync));
            LastEventId = eventId;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UploadSponsorLogoAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="input">The file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadSponsorLogoAsync(int eventId, int id, EventLogoDTO input)
        {
            Calls.Add(nameof(UploadSponsorLogoAsync));
            (LastEventId, LastId) = (eventId, id);
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateSponsorAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateSponsorAsync(int eventId, int id, SponsorDTO input)
        {
            Calls.Add(nameof(UpdateSponsorAsync));
            (LastEventId, LastId) = (eventId, id);
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeleteSponsorAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSponsorAsync(int eventId, int id)
        {
            Calls.Add(nameof(DeleteSponsorAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeleteSponsorLogoAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The sponsor identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSponsorLogoAsync(int eventId, int id)
        {
            Calls.Add(nameof(DeleteSponsorLogoAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IPhotoGalleryService: every method answers with the same configured ResultArgs and records its name and arguments.
    /// </summary>
    public sealed class FakePhotoGalleryService: IPhotoGalleryService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last body or query received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the last event identifier received.</summary>
        public int LastEventId { get; private set; }

        /// <summary>Gets the last photo identifier received.</summary>
        public int LastId { get; private set; }

        /// <summary>Records GetPhotoListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoListAsync(EventContentQueryDTO query)
        {
            Calls.Add(nameof(GetPhotoListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetPhotoAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoAsync(int eventId, int id)
        {
            Calls.Add(nameof(GetPhotoAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }

        /// <summary>Records UploadPhotosAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The files.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadPhotosAsync(int eventId, EventPhotosDTO input)
        {
            Calls.Add(nameof(UploadPhotosAsync));
            LastEventId = eventId;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeletePhotoAsync.</summary>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The photo identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeletePhotoAsync(int eventId, int id)
        {
            Calls.Add(nameof(DeletePhotoAsync));
            (LastEventId, LastId) = (eventId, id);
            return Task.FromResult(Answer);
        }
    }
}
