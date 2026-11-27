namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of the Donor services: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeServices: IAuthenticationService, IPasswordResetService, IRegistrationService, ILookupService, IOrganizationService, IDonorService, IProfileService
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

        /// <summary>Records CheckRoleAccessAsync.</summary>
        /// <param name="roles">The roles of the action.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckRoleAccessAsync(IReadOnlyCollection<DonorRole> roles)
        {
            return Record(nameof(CheckRoleAccessAsync), roles);
        }

        /// <summary>Records SignInAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            return Record(nameof(SignInAsync), input);
        }

        /// <summary>Records AuthenticateLaunchAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input)
        {
            return Record(nameof(AuthenticateLaunchAsync), input);
        }

        /// <summary>Records SelectOrganizationAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SelectOrganizationAsync(SelectOrganizationDTO input)
        {
            return Record(nameof(SelectOrganizationAsync), input);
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

        /// <summary>Records ForgotPasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ForgotPasswordAsync(ForgotPasswordDTO input)
        {
            return Record(nameof(ForgotPasswordAsync), input);
        }

        /// <summary>Records ResetPasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResetPasswordAsync(ResetPasswordDTO input)
        {
            return Record(nameof(ResetPasswordAsync), input);
        }

        /// <summary>Records GetOrganizationsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizationsAsync()
        {
            return Record(nameof(GetOrganizationsAsync));
        }

        /// <summary>Records CheckEmailAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckEmailAsync(CheckEmailDTO input)
        {
            return Record(nameof(CheckEmailAsync), input);
        }

        /// <summary>Records SignUpAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignUpAsync(SignUpDTO input)
        {
            return Record(nameof(SignUpAsync), input);
        }

        /// <summary>Records GetStatesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStatesAsync()
        {
            return Record(nameof(GetStatesAsync));
        }

        /// <summary>Records GetCountriesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCountriesAsync()
        {
            return Record(nameof(GetCountriesAsync));
        }

        /// <summary>Records GetRelationTypesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRelationTypesAsync()
        {
            return Record(nameof(GetRelationTypesAsync));
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(OrganizationQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="organizationId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int organizationId)
        {
            return Record(nameof(GetByIdAsync), organizationId);
        }

        /// <summary>Records GetLogoAsync.</summary>
        /// <param name="organizationId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLogoAsync(int organizationId)
        {
            return Record(nameof(GetLogoAsync), organizationId);
        }

        /// <summary>Records GetAccessRightsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAccessRightsAsync(OrganizationQueryDTO query)
        {
            return Record(nameof(GetAccessRightsAsync), query);
        }

        /// <summary>Records CreateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateAsync(OrganizationCreateDTO input)
        {
            return Record(nameof(CreateAsync), input);
        }

        /// <summary>Records UploadLogoAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadLogoAsync(OrganizationLogoDTO input)
        {
            return Record(nameof(UploadLogoAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(OrganizationUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records SaveAccessRightsAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAccessRightsAsync(OrganizationAccessDTO input)
        {
            return Record(nameof(SaveAccessRightsAsync), input);
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(DonorListQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetPhotoAsync.</summary>
        /// <param name="donorId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoAsync(int donorId)
        {
            return Record(nameof(GetPhotoAsync), donorId);
        }

        /// <summary>Records GetGroupsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGroupsAsync(DonorQueryDTO query)
        {
            return Record(nameof(GetGroupsAsync), query);
        }

        /// <summary>Records GetGroupMembersAsync.</summary>
        /// <param name="groupId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetGroupMembersAsync(int groupId)
        {
            return Record(nameof(GetGroupMembersAsync), groupId);
        }

        /// <summary>Records GetRightsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRightsAsync(DonorQueryDTO query)
        {
            return Record(nameof(GetRightsAsync), query);
        }

        /// <summary>Records GetDateRangeAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDateRangeAsync()
        {
            return Record(nameof(GetDateRangeAsync));
        }

        /// <summary>Records CreateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateAsync(DonorCreateDTO input)
        {
            return Record(nameof(CreateAsync), input);
        }

        /// <summary>Records UploadPhotoAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadPhotoAsync(DonorPhotoDTO input)
        {
            return Record(nameof(UploadPhotoAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(DonorUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records SetPasswordAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetPasswordAsync(DonorPasswordDTO input)
        {
            return Record(nameof(SetPasswordAsync), input);
        }

        /// <summary>Records ChangeRoleAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangeRoleAsync(DonorRoleDTO input)
        {
            return Record(nameof(ChangeRoleAsync), input);
        }

        /// <summary>Records SaveRightsAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveRightsAsync(DonorAccessDTO input)
        {
            return Record(nameof(SaveRightsAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="donorId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int donorId)
        {
            return Record(nameof(DeleteAsync), donorId);
        }

        /// <summary>Records GetAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAsync()
        {
            return Record(nameof(GetAsync));
        }

        /// <summary>Records GetPhotoAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoAsync()
        {
            return Record(nameof(GetPhotoAsync));
        }

        /// <summary>Records UploadPhotoAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadPhotoAsync(ImageUploadDTO input)
        {
            return Record(nameof(UploadPhotoAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(ProfileDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }
    }

    /// <summary>
    /// Reads the HTTP status of an action result and the attributes of a controller method.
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
