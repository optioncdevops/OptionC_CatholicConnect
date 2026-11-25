namespace CatholicConnect.Congregation.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of <see cref="IAuthenticationService"/>: every method records its call and answers the configured ResultArgs; the access check also records the
    /// request it was asked for.
    /// </summary>
    public sealed class FakeCongregationAuthenticationService: RecordingFake, IAuthenticationService
    {
        /// <summary>Gets the requests the access check was asked for, in order.</summary>
        public List<FeatureAccessRequest> CheckedRequests { get; } = [];

        /// <summary>Records a call of GetProfileAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProfileAsync()
        {
            return Record(nameof(GetProfileAsync));
        }

        /// <summary>Records a call of GetSessionAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSessionAsync()
        {
            return Record(nameof(GetSessionAsync));
        }

        /// <summary>Records a call of CheckFeatureAccessAsync.</summary>
        /// <param name="access">The feature, verb and role rule of the action.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckFeatureAccessAsync(FeatureAccessRequest access)
        {
            CheckedRequests.Add(access);
            return Record(nameof(CheckFeatureAccessAsync), access);
        }

        /// <summary>Records a call of SignInAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            return Record(nameof(SignInAsync), input);
        }

        /// <summary>Records a call of ChangePasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            return Record(nameof(ChangePasswordAsync), input);
        }

        /// <summary>Records a call of ForgotPasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ForgotPasswordAsync(ForgotPasswordDTO input)
        {
            return Record(nameof(ForgotPasswordAsync), input);
        }

        /// <summary>Records a call of ResetPasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResetPasswordAsync(ResetPasswordDTO input)
        {
            return Record(nameof(ResetPasswordAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of the read services of the Congregation portal (<see cref="IDashboardService"/>, <see cref="IPresenceService"/>,
    /// <see cref="IHouseService"/>): every method records its call and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakePortalReadService: RecordingFake, IDashboardService, IPresenceService, IHouseService
    {
        /// <summary>Records a call of GetDashboardAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDashboardAsync()
        {
            return Record(nameof(GetDashboardAsync));
        }

        /// <summary>Records a call of GetPresenceListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPresenceListAsync(PresenceQueryDTO query)
        {
            return Record(nameof(GetPresenceListAsync), query);
        }

        /// <summary>Records a call of GetPresenceByIdAsync.</summary>
        /// <param name="id">The presence identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPresenceByIdAsync(int id)
        {
            return Record(nameof(GetPresenceByIdAsync), id);
        }

        /// <summary>Records a call of GetHouseOptionsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHouseOptionsAsync(HouseOptionQueryDTO query)
        {
            return Record(nameof(GetHouseOptionsAsync), query);
        }

        /// <summary>Records a call of GetHouseListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHouseListAsync(HouseQueryDTO query)
        {
            return Record(nameof(GetHouseListAsync), query);
        }

        /// <summary>Records a call of GetHouseByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHouseByIdAsync(int id)
        {
            return Record(nameof(GetHouseByIdAsync), id);
        }

        /// <summary>Records a call of AddHouseAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddHouseAsync(CongregationHouseDTO input)
        {
            return Record(nameof(AddHouseAsync), input);
        }

        /// <summary>Records a call of UpdateHouseAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateHouseAsync(CongregationHouseUpdateDTO input)
        {
            return Record(nameof(UpdateHouseAsync), input);
        }

        /// <summary>Records a call of DeleteHouseAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteHouseAsync(int id)
        {
            return Record(nameof(DeleteHouseAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of <see cref="IUserService"/>: every method records its call and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakePortalUserService: RecordingFake, IUserService
    {
        /// <summary>Records a call of GetUserListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetUserListAsync(UserQueryDTO query)
        {
            return Record(nameof(GetUserListAsync), query);
        }

        /// <summary>Records a call of GetUserByIdAsync.</summary>
        /// <param name="id">The account identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetUserByIdAsync(int id)
        {
            return Record(nameof(GetUserByIdAsync), id);
        }

        /// <summary>Records a call of AddUserAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddUserAsync(UserBaseDTO input)
        {
            return Record(nameof(AddUserAsync), input);
        }

        /// <summary>Records a call of UpdateUserAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateUserAsync(UserDTO input)
        {
            return Record(nameof(UpdateUserAsync), input);
        }

        /// <summary>Records a call of DeactivateUserAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeactivateUserAsync(UserIdDTO input)
        {
            return Record(nameof(DeactivateUserAsync), input);
        }

        /// <summary>Records a call of ResetUserPasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResetUserPasswordAsync(UserIdDTO input)
        {
            return Record(nameof(ResetUserPasswordAsync), input);
        }
    }
}
