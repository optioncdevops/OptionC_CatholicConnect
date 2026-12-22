namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of the Diocese services: every method answers with the same configured ResultArgs and records its name.
    /// </summary>
    public sealed class FakeServices: IAuthenticationService, IDioceseService, IVicariateService, IParishService, IClusterService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSessionAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSessionAsync()
        {
            return Record(nameof(GetSessionAsync));
        }

        /// <summary>Records CheckFeatureAccessAsync.</summary>
        /// <param name="feature">The feature.</param>
        /// <param name="requiresWrite">Whether the action writes.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckFeatureAccessAsync(DioceseFeature feature, bool requiresWrite)
        {
            return Record(nameof(CheckFeatureAccessAsync), (feature, requiresWrite));
        }

        /// <summary>Records SignInAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            return Record(nameof(SignInAsync), input);
        }

        /// <summary>Records SwitchRoleAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SwitchRoleAsync(SwitchRoleDTO input)
        {
            return Record(nameof(SwitchRoleAsync), input);
        }

        /// <summary>Records ChangePasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            return Record(nameof(ChangePasswordAsync), input);
        }

        /// <summary>Records a call of ConsumeLoginTransferAsync.</summary>
        /// <param name="input">The transfer id body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ConsumeLoginTransferAsync(ConsumeLoginTransferDTO input)
        {
            return Record(nameof(ConsumeLoginTransferAsync), input);
        }

        /// <summary>Records a call of SignOutAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignOutAsync()
        {
            return Record(nameof(SignOutAsync));
        }

        /// <summary>Records GetDioceseAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDioceseAsync()
        {
            return Record(nameof(GetDioceseAsync));
        }

        /// <summary>Records GetDioceseOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDioceseOptionsAsync()
        {
            return Record(nameof(GetDioceseOptionsAsync));
        }

        /// <summary>Records UpdateDioceseAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateDioceseAsync(DioceseDTO input)
        {
            return Record(nameof(UpdateDioceseAsync), input);
        }

        /// <summary>Records GetVicariateListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetVicariateListAsync(VicariateQueryDTO query)
        {
            return Record(nameof(GetVicariateListAsync), query);
        }

        /// <summary>Records GetVicariateByIdAsync.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetVicariateByIdAsync(int id)
        {
            return Record(nameof(GetVicariateByIdAsync), id);
        }

        /// <summary>Records GetVicariateOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetVicariateOptionsAsync()
        {
            return Record(nameof(GetVicariateOptionsAsync));
        }

        /// <summary>Records AddVicariateAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddVicariateAsync(VicariateDTO input)
        {
            return Record(nameof(AddVicariateAsync), input);
        }

        /// <summary>Records UpdateVicariateAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateVicariateAsync(VicariateUpdateDTO input)
        {
            return Record(nameof(UpdateVicariateAsync), input);
        }

        /// <summary>Records DeleteVicariateAsync.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteVicariateAsync(int id)
        {
            return Record(nameof(DeleteVicariateAsync), id);
        }

        /// <summary>Records GetVicariateParishOptionsAsync.</summary>
        /// <param name="id">The vicariate id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetVicariateParishOptionsAsync(int id)
        {
            return Record(nameof(GetVicariateParishOptionsAsync), id);
        }

        /// <summary>Records AddParishesToVicariateAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddParishesToVicariateAsync(VicariateParishDTO input)
        {
            return Record(nameof(AddParishesToVicariateAsync), input);
        }

        /// <summary>Records GetParishListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishListAsync(ParishQueryDTO query)
        {
            return Record(nameof(GetParishListAsync), query);
        }

        /// <summary>Records GetParishByIdAsync.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishByIdAsync(int id)
        {
            return Record(nameof(GetParishByIdAsync), id);
        }

        /// <summary>Records GetParishOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishOptionsAsync()
        {
            return Record(nameof(GetParishOptionsAsync));
        }

        /// <summary>Records AddParishAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddParishAsync(ParishDTO input)
        {
            return Record(nameof(AddParishAsync), input);
        }

        /// <summary>Records UpdateParishAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateParishAsync(ParishUpdateDTO input)
        {
            return Record(nameof(UpdateParishAsync), input);
        }

        /// <summary>Records DeleteParishAsync.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteParishAsync(int id)
        {
            return Record(nameof(DeleteParishAsync), id);
        }

        /// <summary>Records GetParishLogoAsync.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishLogoAsync(int id)
        {
            return Record(nameof(GetParishLogoAsync), id);
        }

        /// <summary>Records SaveParishLogoAsync.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveParishLogoAsync(ParishLogoDTO input)
        {
            return Record(nameof(SaveParishLogoAsync), input);
        }

        /// <summary>Records DeleteParishLogoAsync.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteParishLogoAsync(int id)
        {
            return Record(nameof(DeleteParishLogoAsync), id);
        }

        /// <summary>Records GetClusterListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetClusterListAsync(ClusterQueryDTO query)
        {
            return Record(nameof(GetClusterListAsync), query);
        }

        /// <summary>Records GetClusterByIdAsync.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetClusterByIdAsync(int id)
        {
            return Record(nameof(GetClusterByIdAsync), id);
        }

        /// <summary>Records GetClusterOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetClusterOptionsAsync()
        {
            return Record(nameof(GetClusterOptionsAsync));
        }

        /// <summary>Records AddClusterAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddClusterAsync(ClusterDTO input)
        {
            return Record(nameof(AddClusterAsync), input);
        }

        /// <summary>Records UpdateClusterAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateClusterAsync(ClusterUpdateDTO input)
        {
            return Record(nameof(UpdateClusterAsync), input);
        }

        /// <summary>Records DeleteClusterAsync.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteClusterAsync(int id)
        {
            return Record(nameof(DeleteClusterAsync), id);
        }
    }

    /// <summary>
    /// Reads the HTTP status of an action result.
    /// </summary>
    public static class ActionResults
    {
        /// <summary>The status code of a result that carries one.</summary>
        /// <param name="result">The action result.</param>
        /// <returns>The HTTP status code.</returns>
        public static int? StatusOf(IActionResult result)
        {
            return result switch
            {
                IStatusCodeActionResult status => status.StatusCode,
                _ => null
            };
        }

        /// <summary>The attributes of a controller method.</summary>
        /// <typeparam name="T">The attribute type.</typeparam>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The method name.</param>
        /// <returns>The attributes found.</returns>
        public static T[] AttributesOf<T>(Type controller, string action)
            where T : Attribute
        {
            ArgumentNullException.ThrowIfNull(controller);
            return [.. controller.GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.GetCustomAttributes<T>()];
        }
    }
}
