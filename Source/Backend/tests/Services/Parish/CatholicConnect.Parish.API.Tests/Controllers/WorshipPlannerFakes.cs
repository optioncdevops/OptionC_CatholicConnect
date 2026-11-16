namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// The shared recording of the hand-written worship planner service fakes: every method answers with the same configured ResultArgs and records its name
    /// and argument.
    /// </summary>
    public abstract class WorshipPlannerServiceFake
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the reads that take none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IWorshipServiceService: every method answers with the configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeWorshipServiceService: WorshipPlannerServiceFake, IWorshipServiceService
    {
        /// <summary>Records GetServicesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetServicesAsync(WorshipServiceQueryDTO query)
        {
            return Record(nameof(GetServicesAsync), query);
        }

        /// <summary>Records GetServiceAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetServiceAsync(int id)
        {
            return Record(nameof(GetServiceAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync), null);
        }

        /// <summary>Records AddServiceAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddServiceAsync(WorshipServiceDTO input)
        {
            return Record(nameof(AddServiceAsync), input);
        }

        /// <summary>Records CloneServiceAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CloneServiceAsync(WorshipServiceCloneDTO input)
        {
            return Record(nameof(CloneServiceAsync), input);
        }

        /// <summary>Records UpdateServiceAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateServiceAsync(WorshipServiceUpdateDTO input)
        {
            return Record(nameof(UpdateServiceAsync), input);
        }

        /// <summary>Records DeleteServiceAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteServiceAsync(int id)
        {
            return Record(nameof(DeleteServiceAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IWorshipTemplateService: every method answers with the configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeWorshipTemplateService: WorshipPlannerServiceFake, IWorshipTemplateService
    {
        /// <summary>Records GetTemplatesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTemplatesAsync(WorshipTemplateQueryDTO query)
        {
            return Record(nameof(GetTemplatesAsync), query);
        }

        /// <summary>Records RemoveTemplateAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveTemplateAsync(int id)
        {
            return Record(nameof(RemoveTemplateAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IWorshipSettingService: every method answers with the configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeWorshipSettingService: WorshipPlannerServiceFake, IWorshipSettingService
    {
        /// <summary>Records GetSettingAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSettingAsync()
        {
            return Record(nameof(GetSettingAsync), null);
        }

        /// <summary>Records SaveSettingAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveSettingAsync(WorshipSettingDTO input)
        {
            return Record(nameof(SaveSettingAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IWorshipServiceItemService: every method answers with the configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeWorshipServiceItemService: WorshipPlannerServiceFake, IWorshipServiceItemService
    {
        /// <summary>Records GetItemsAsync.</summary>
        /// <param name="serviceId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetItemsAsync(int serviceId)
        {
            return Record(nameof(GetItemsAsync), serviceId);
        }

        /// <summary>Records GetItemAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetItemAsync(int id)
        {
            return Record(nameof(GetItemAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="serviceId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(int serviceId)
        {
            return Record(nameof(GetOptionsAsync), serviceId);
        }

        /// <summary>Records AddItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddItemAsync(WorshipServiceItemDTO input)
        {
            return Record(nameof(AddItemAsync), input);
        }

        /// <summary>Records UpdateItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateItemAsync(WorshipServiceItemUpdateDTO input)
        {
            return Record(nameof(UpdateItemAsync), input);
        }

        /// <summary>Records DeleteItemAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteItemAsync(int id)
        {
            return Record(nameof(DeleteItemAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IRehearsalService: every method answers with the configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeRehearsalService: WorshipPlannerServiceFake, IRehearsalService
    {
        /// <summary>Records GetRehearsalsAsync.</summary>
        /// <param name="serviceId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRehearsalsAsync(int serviceId)
        {
            return Record(nameof(GetRehearsalsAsync), serviceId);
        }

        /// <summary>Records GetRehearsalAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRehearsalAsync(int id)
        {
            return Record(nameof(GetRehearsalAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="serviceId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(int serviceId)
        {
            return Record(nameof(GetOptionsAsync), serviceId);
        }

        /// <summary>Records AddRehearsalAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddRehearsalAsync(RehearsalDTO input)
        {
            return Record(nameof(AddRehearsalAsync), input);
        }

        /// <summary>Records UpdateRehearsalAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateRehearsalAsync(RehearsalUpdateDTO input)
        {
            return Record(nameof(UpdateRehearsalAsync), input);
        }

        /// <summary>Records DeleteRehearsalAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteRehearsalAsync(int id)
        {
            return Record(nameof(DeleteRehearsalAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IWorshipTeamService: every method answers with the configured ResultArgs and records its name, the scope the controller passed and
    /// its argument.
    /// </summary>
    public sealed class FakeWorshipTeamService: WorshipPlannerServiceFake, IWorshipTeamService
    {
        /// <summary>Gets the scope of the last call (null for the parish-level teams).</summary>
        public int? LastScope { get; private set; }

        /// <summary>Gets the scopes of every call, in order.</summary>
        public List<int?> Scopes { get; } = [];

        /// <summary>Records a call with its scope and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="scope">The scope received.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RecordScoped(string name, int? scope, object? argument)
        {
            LastScope = scope;
            Scopes.Add(scope);
            return Record(name, argument);
        }

        /// <summary>Records GetTeamsAsync.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTeamsAsync(int? serviceId)
        {
            return RecordScoped(nameof(GetTeamsAsync), serviceId, null);
        }

        /// <summary>Records GetTeamAsync.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTeamAsync(int? serviceId, int id)
        {
            return RecordScoped(nameof(GetTeamAsync), serviceId, id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(int? serviceId)
        {
            return RecordScoped(nameof(GetOptionsAsync), serviceId, null);
        }

        /// <summary>Records GetUsersAsync.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="roleId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetUsersAsync(int? serviceId, int? roleId)
        {
            return RecordScoped(nameof(GetUsersAsync), serviceId, roleId);
        }

        /// <summary>Records AddTeamAsync.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddTeamAsync(int? serviceId, WorshipTeamDTO input)
        {
            return RecordScoped(nameof(AddTeamAsync), serviceId, input);
        }

        /// <summary>Records UpdateTeamAsync.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateTeamAsync(int? serviceId, WorshipTeamUpdateDTO input)
        {
            return RecordScoped(nameof(UpdateTeamAsync), serviceId, input);
        }

        /// <summary>Records DeleteTeamAsync.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteTeamAsync(int? serviceId, int id)
        {
            return RecordScoped(nameof(DeleteTeamAsync), serviceId, id);
        }
    }

    /// <summary>
    /// Hand-written fake of IWorshipRoleService: every method answers with the configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeWorshipRoleService: WorshipPlannerServiceFake, IWorshipRoleService
    {
        /// <summary>Records GetRolesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRolesAsync()
        {
            return Record(nameof(GetRolesAsync), null);
        }

        /// <summary>Records SaveRoleAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveRoleAsync(WorshipRoleDTO input)
        {
            return Record(nameof(SaveRoleAsync), input);
        }

        /// <summary>Records DeleteRoleAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteRoleAsync(int id)
        {
            return Record(nameof(DeleteRoleAsync), id);
        }
    }
}
