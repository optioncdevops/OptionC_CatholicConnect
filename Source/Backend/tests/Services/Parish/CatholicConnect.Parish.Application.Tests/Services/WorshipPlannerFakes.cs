namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// The shared recording of the hand-written worship planner repository fakes: a throw switch, the configured save outcome and a record of the calls.
    /// </summary>
    public abstract class WorshipPlannerRepositoryFake
    {
        /// <summary>Gets or sets the outcome answered by the add, update, save, delete, clone and remove methods.</summary>
        public WorshipPlannerSaveResult Outcome { get; set; } = new() { Result = (int)WorshipPlannerSaveStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the reads that take none.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records a call and answers the value, or throws when the switch is on.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="answer">The configured answer.</param>
        /// <returns>The configured answer.</returns>
        public Task<T> Answer<T>(string name, object? argument, T answer)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IWorshipServiceRepository (the services and the templates): configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeWorshipServiceRepository: WorshipPlannerRepositoryFake, IWorshipServiceRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<WorshipServiceListResult> Page { get; set; } = new() { Items = [new WorshipServiceListResult { Id = 3, Title = "Sunday Mass" }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the page answered by GetTemplatesAsync.</summary>
        public PagedResult<WorshipServiceListResult> Templates { get; set; } = new() { Items = [new WorshipServiceListResult { Id = 6, Title = "Easter Vigil", IsTemplate = true }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the service answered by GetByIdAsync.</summary>
        public WorshipServiceResult? Service { get; set; } = new() { Id = 3, Title = "Sunday Mass", ScheduleMemo = "<p>Entrance</p>" };

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<WorshipServiceListResult>> GetListAsync(WorshipServiceQueryDTO query)
        {
            return Answer(nameof(GetListAsync), query, Page);
        }

        /// <summary>Records the query and returns the configured templates page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<WorshipServiceListResult>> GetTemplatesAsync(WorshipTemplateQueryDTO query)
        {
            return Answer(nameof(GetTemplatesAsync), query, Templates);
        }

        /// <summary>Records the identifier and returns the configured service.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured service.</returns>
        public Task<WorshipServiceResult?> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), id, Service);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> AddAsync(WorshipServiceDTO input)
        {
            return Answer(nameof(AddAsync), input, Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> CloneAsync(WorshipServiceCloneDTO input)
        {
            return Answer(nameof(CloneAsync), input, Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> UpdateAsync(WorshipServiceUpdateDTO input)
        {
            return Answer(nameof(UpdateAsync), input, Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> DeleteAsync(int id)
        {
            return Answer(nameof(DeleteAsync), id, Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> RemoveTemplateAsync(int id)
        {
            return Answer(nameof(RemoveTemplateAsync), id, Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IWorshipSettingRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeWorshipSettingRepository: WorshipPlannerRepositoryFake, IWorshipSettingRepository
    {
        /// <summary>Gets or sets the settings answered by GetAsync, or null when the parish has saved none.</summary>
        public WorshipSettingResult? Setting { get; set; } = new() { SundayMassStartsAt = new TimeSpan(9, 0, 0), SundayMassEndsAt = new TimeSpan(10, 0, 0) };

        /// <summary>Records the call and returns the configured settings.</summary>
        /// <returns>The configured settings.</returns>
        public Task<WorshipSettingResult?> GetAsync()
        {
            return Answer(nameof(GetAsync), null, Setting);
        }

        /// <summary>Records the settings and returns the configured outcome.</summary>
        /// <param name="input">The settings.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> SaveAsync(WorshipSettingDTO input)
        {
            return Answer(nameof(SaveAsync), input, Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IWorshipServiceItemRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeWorshipServiceItemRepository: WorshipPlannerRepositoryFake, IWorshipServiceItemRepository
    {
        /// <summary>Gets or sets the items answered by GetListAsync.</summary>
        public List<WorshipServiceItemListResult> Items { get; set; } = [new WorshipServiceItemListResult { Id = 9, Title = "Entrance Hymn", OrderNo = 1, TeamName = "Choir" }];

        /// <summary>Gets or sets the item answered by GetByIdAsync.</summary>
        public WorshipServiceItemResult? Item { get; set; } = new() { Id = 9, ServiceId = 3, Title = "Entrance Hymn", SongIds = [5, 6] };

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public WorshipServiceItemOptionsResult Options { get; set; } = new() { Teams = [new LookupResult { Id = 4, Name = "Choir" }], Songs = [new LookupResult { Id = 5, Name = "Gloria" }] };

        /// <summary>Records the service and returns the configured items.</summary>
        /// <param name="serviceId">The service.</param>
        /// <returns>The configured items.</returns>
        public Task<List<WorshipServiceItemListResult>> GetListAsync(int serviceId)
        {
            return Answer(nameof(GetListAsync), serviceId, Items);
        }

        /// <summary>Records the identifier and returns the configured item.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured item.</returns>
        public Task<WorshipServiceItemResult?> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), id, Item);
        }

        /// <summary>Records the service and returns the configured lists.</summary>
        /// <param name="serviceId">The service.</param>
        /// <returns>The configured lists.</returns>
        public Task<WorshipServiceItemOptionsResult> GetOptionsAsync(int serviceId)
        {
            return Answer(nameof(GetOptionsAsync), serviceId, Options);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> AddAsync(WorshipServiceItemDTO input)
        {
            return Answer(nameof(AddAsync), input, Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> UpdateAsync(WorshipServiceItemUpdateDTO input)
        {
            return Answer(nameof(UpdateAsync), input, Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> DeleteAsync(int id)
        {
            return Answer(nameof(DeleteAsync), id, Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IRehearsalRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeRehearsalRepository: WorshipPlannerRepositoryFake, IRehearsalRepository
    {
        /// <summary>Gets or sets the rehearsals answered by GetListAsync.</summary>
        public List<RehearsalListResult> Rehearsals { get; set; } = [new RehearsalListResult { Id = 11, ItemId = 9, Title = "Choir Practice", ItemTitle = "Entrance Hymn" }];

        /// <summary>Gets or sets the rehearsal answered by GetByIdAsync.</summary>
        public RehearsalResult? Rehearsal { get; set; } = new() { Id = 11, ServiceId = 3, ItemId = 9, Title = "Choir Practice" };

        /// <summary>Gets or sets the items answered by GetOptionsAsync.</summary>
        public List<WorshipItemOptionResult> Options { get; set; } = [new WorshipItemOptionResult { Id = 9, OrderNo = 1, Title = "Entrance Hymn" }];

        /// <summary>Records the service and returns the configured rehearsals.</summary>
        /// <param name="serviceId">The service.</param>
        /// <returns>The configured rehearsals.</returns>
        public Task<List<RehearsalListResult>> GetListAsync(int serviceId)
        {
            return Answer(nameof(GetListAsync), serviceId, Rehearsals);
        }

        /// <summary>Records the identifier and returns the configured rehearsal.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured rehearsal.</returns>
        public Task<RehearsalResult?> GetByIdAsync(int id)
        {
            return Answer(nameof(GetByIdAsync), id, Rehearsal);
        }

        /// <summary>Records the service and returns the configured items.</summary>
        /// <param name="serviceId">The service.</param>
        /// <returns>The configured items.</returns>
        public Task<List<WorshipItemOptionResult>> GetOptionsAsync(int serviceId)
        {
            return Answer(nameof(GetOptionsAsync), serviceId, Options);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> AddAsync(RehearsalDTO input)
        {
            return Answer(nameof(AddAsync), input, Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> UpdateAsync(RehearsalUpdateDTO input)
        {
            return Answer(nameof(UpdateAsync), input, Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> DeleteAsync(int id)
        {
            return Answer(nameof(DeleteAsync), id, Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IWorshipTeamRepository: configured answers, a throw switch and a record of the calls with the scope each one received.
    /// </summary>
    public sealed class FakeWorshipTeamRepository: WorshipPlannerRepositoryFake, IWorshipTeamRepository
    {
        /// <summary>Gets or sets the teams answered by GetListAsync.</summary>
        public List<WorshipTeamListResult> Teams { get; set; } = [new WorshipTeamListResult { Id = 4, Name = "Choir", ActiveCount = 2, InactiveCount = 1 }];

        /// <summary>Gets or sets the team answered by GetByIdAsync.</summary>
        public WorshipTeamResult? Team { get; set; } = new() { Id = 4, Name = "Choir", Members = [new WorshipTeamMemberResult { UserId = 21, UserName = "Anna", RoleId = 2, RoleName = "Cantor", IsActive = true }] };

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public WorshipTeamOptionsResult Options { get; set; } = new() { Roles = [new LookupResult { Id = 2, Name = "Cantor" }], LoginRoles = [new LookupResult { Id = 1, Name = "Admin" }] };

        /// <summary>Gets or sets the users answered by GetUsersAsync.</summary>
        public List<LookupResult> Users { get; set; } = [new LookupResult { Id = 21, Name = "Anna" }];

        /// <summary>Gets the scopes received, in call order.</summary>
        public List<int?> Scopes { get; } = [];

        /// <summary>Gets the sign-in role the users read received.</summary>
        public int? ReceivedRoleId { get; private set; }

        /// <summary>Records the scope and returns the configured teams.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <returns>The configured teams.</returns>
        public Task<List<WorshipTeamListResult>> GetListAsync(int? serviceId)
        {
            Scopes.Add(serviceId);
            return Answer(nameof(GetListAsync), null, Teams);
        }

        /// <summary>Records the scope and the identifier and returns the configured team.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured team.</returns>
        public Task<WorshipTeamResult?> GetByIdAsync(int? serviceId, int id)
        {
            Scopes.Add(serviceId);
            return Answer(nameof(GetByIdAsync), id, Team);
        }

        /// <summary>Records the scope and returns the configured lists.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <returns>The configured lists.</returns>
        public Task<WorshipTeamOptionsResult> GetOptionsAsync(int? serviceId)
        {
            Scopes.Add(serviceId);
            return Answer(nameof(GetOptionsAsync), null, Options);
        }

        /// <summary>Records the scope and the sign-in role and returns the configured users.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="roleId">The sign-in role, or null.</param>
        /// <returns>The configured users.</returns>
        public Task<List<LookupResult>> GetUsersAsync(int? serviceId, int? roleId)
        {
            Scopes.Add(serviceId);
            ReceivedRoleId = roleId;
            return Answer(nameof(GetUsersAsync), roleId, Users);
        }

        /// <summary>Records the scope and the form and returns the configured outcome.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> AddAsync(int? serviceId, WorshipTeamDTO input)
        {
            Scopes.Add(serviceId);
            return Answer(nameof(AddAsync), input, Outcome);
        }

        /// <summary>Records the scope and the form and returns the configured outcome.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> UpdateAsync(int? serviceId, WorshipTeamUpdateDTO input)
        {
            Scopes.Add(serviceId);
            return Answer(nameof(UpdateAsync), input, Outcome);
        }

        /// <summary>Records the scope and the identifier and returns the configured outcome.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> DeleteAsync(int? serviceId, int id)
        {
            Scopes.Add(serviceId);
            return Answer(nameof(DeleteAsync), id, Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IWorshipRoleRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeWorshipRoleRepository: WorshipPlannerRepositoryFake, IWorshipRoleRepository
    {
        /// <summary>Gets or sets the roles answered by GetListAsync.</summary>
        public List<WorshipRoleResult> Roles { get; set; } = [new WorshipRoleResult { Id = 2, Name = "Cantor", InUse = true }];

        /// <summary>Records the call and returns the configured roles.</summary>
        /// <returns>The configured roles.</returns>
        public Task<List<WorshipRoleResult>> GetListAsync()
        {
            return Answer(nameof(GetListAsync), null, Roles);
        }

        /// <summary>Records the role and returns the configured outcome.</summary>
        /// <param name="input">The role.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> SaveAsync(WorshipRoleDTO input)
        {
            return Answer(nameof(SaveAsync), input, Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<WorshipPlannerSaveResult> DeleteAsync(int id)
        {
            return Answer(nameof(DeleteAsync), id, Outcome);
        }
    }

    /// <summary>
    /// Hand-written ILogger that keeps every entry written through it with its formatted message, so a test can read the parish, user or row the service logged.
    /// </summary>
    /// <typeparam name="T">The category type.</typeparam>
    public sealed class MessageLogger<T>: ILogger<T>
    {
        /// <summary>Gets the entries written, in order: the level, the message template (the event name AppLogger gives), the formatted message and the exception.</summary>
        public List<(LogLevel Level, string? Template, string Message, Exception? Exception)> Entries { get; } = [];

        /// <summary>Starts no scope.</summary>
        /// <typeparam name="TState">The scope state type.</typeparam>
        /// <param name="state">The scope state.</param>
        /// <returns>Null: scopes are not recorded.</returns>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        /// <summary>Every level is enabled.</summary>
        /// <param name="logLevel">The level.</param>
        /// <returns>Always true.</returns>
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        /// <summary>Records an entry with its formatted message.</summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="logLevel">The level.</param>
        /// <param name="eventId">The event; AppLogger names it with the message template.</param>
        /// <param name="state">The state.</param>
        /// <param name="exception">The exception, or null.</param>
        /// <param name="formatter">The formatter.</param>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            Entries.Add((logLevel, eventId.Name, formatter(state, exception), exception));
        }
    }
}
