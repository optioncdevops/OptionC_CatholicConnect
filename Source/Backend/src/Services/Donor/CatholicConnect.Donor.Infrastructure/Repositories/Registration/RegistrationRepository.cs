namespace CatholicConnect.Donor.Infrastructure.Repositories.Registration
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IRegistrationRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Registration_Manage through IDapperHandler with the names of Params.
    /// </summary>
    public class RegistrationRepository(IDapperHandler dapperHandler): IRegistrationRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the organisations open for public sign-up.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation list of the sign-up form.
        /// Request Flow: RegistrationService.GetOrganizationsAsync() -> RegistrationRepository.GetOrganizationsAsync() -> Donor.usp_Registration_Manage.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Registration_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The organisations with an active Donor licence, by name.
        /// </remarks>
        /// <returns>The organisations.</returns>
        public async Task<List<OrganizationResult>> GetOrganizationsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<OrganizationResult>(StoredProcedure.RegistrationManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Tells whether an e-mail is new, an existing account or already a member of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The e-mail step of the sign-up form.
        /// Request Flow: RegistrationService.CheckEmailAsync() -> RegistrationRepository.CheckEmailAsync() -> Donor.usp_Registration_Manage.
        /// Validation Details: None; CheckEmailDTOValidator ran before.
        /// Business Logic: Passes the e-mail as varchar(50), the column type.
        /// Repository Interaction: Donor.usp_Registration_Manage ActionId 2 (DefaultNumber.Two) with @Email and @OrgId.
        /// Response Details: The status.
        /// </remarks>
        /// <param name="input">The organisation and the e-mail.</param>
        /// <returns>The status, or null.</returns>
        public async Task<EmailCheckResult?> CheckEmailAsync(CheckEmailDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.AnsiString, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.OrgId, input.OrganizationId, DbType.Int32);
            var status = await dapperHandler.QueryFirstOrDefaultAsync<EmailCheckResult>(StoredProcedure.RegistrationManage, parameters, CommandType.StoredProcedure);
            return status;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a user up to an organisation with the role Donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form.
        /// Request Flow: RegistrationService.SignUpAsync() -> RegistrationRepository.SignUpAsync() -> Donor.usp_Registration_Manage.
        /// Validation Details: None; SignUpDTOValidator ran before.
        /// Business Logic: Passes the names and the e-mail trimmed, as varchar(50); the password as typed, as nvarchar(50); the phone number (10 digits) as varchar(10). No role is passed.
        /// Repository Interaction: Donor.usp_Registration_Manage ActionId 3 (DefaultNumber.Three) with @OrgId, @Email, @FirstName, @LastName, @Password and @PhoneNumber (050).
        /// Response Details: The outcome code (SignUpOutcome).
        /// </remarks>
        /// <param name="input">The sign-up form.</param>
        /// <returns>The outcome code.</returns>
        public async Task<int> SignUpAsync(SignUpDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.OrgId, input.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.AnsiString, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.FirstName, input.FirstName.Trim(), DbType.AnsiString, size: AuthenticationLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName.Trim(), DbType.AnsiString, size: AuthenticationLimits.NameMaxLength);
            parameters.Add(Params.Common.Password, input.Password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.PhoneNumber, input.PhoneNumber, DbType.AnsiString, size: ProfileLimits.PhoneDigits);
            int outcome = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.RegistrationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
