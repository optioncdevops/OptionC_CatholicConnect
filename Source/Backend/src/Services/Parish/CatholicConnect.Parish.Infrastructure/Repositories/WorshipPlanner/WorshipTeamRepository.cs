namespace CatholicConnect.Parish.Infrastructure.Repositories.WorshipPlanner
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IWorshipTeamRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_WorshipTeam_Manage through IDapperHandler for the parish of UserContextData in the scope the controller fixed (@ServiceId NULL for the
    ///   parish-level teams, else one worship service); the members travel as a table type; only Result DTOs leave this layer.
    /// </summary>
    public class WorshipTeamRepository(IDapperHandler dapperHandler, UserContextData userContext): IWorshipTeamRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the teams of the scope with their active and inactive member counts.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Teams grid (Teams and Roles page, or the Teams tab of a service).
        /// Request Flow: IWorshipTeamService.GetTeamsAsync() -> IWorshipTeamRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live teams of the scope by name; a service of another parish returns no result set, so no rows (a handful, unpaged).
        /// Repository Interaction: Runs StoredProcedure.WorshipTeamManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryAsync.
        /// Response Details: The teams.
        /// </remarks>
        /// <param name="serviceId">The scope: null for the parish-level teams, else the worship service.</param>
        /// <returns>The teams.</returns>
        public async Task<List<WorshipTeamListResult>> GetListAsync(int? serviceId)
        {
            var teams = await dapperHandler.QueryAsync<WorshipTeamListResult>(StoredProcedure.WorshipTeamManage, Scope(DefaultNumber.Five, serviceId), CommandType.StoredProcedure);
            return [.. teams];
        }

        /// <summary>
        /// Reads one team of the scope with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the team form.
        /// Request Flow: IWorshipTeamService.GetTeamAsync() -> IWorshipTeamRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A team of another parish or another scope returns no result set.
        /// Repository Interaction: Runs StoredProcedure.WorshipTeamManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The team, or null.
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The team identifier.</param>
        /// <returns>The team, or null.</returns>
        public async Task<WorshipTeamResult?> GetByIdAsync(int? serviceId, int id)
        {
            var parameters = Scope(DefaultNumber.Four, serviceId);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var team = await dapperHandler.QueryMultipleAsync(StoredProcedure.WorshipTeamManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<WorshipTeamResult>();
                row?.Members = [.. await grid.ReadAsync<WorshipTeamMemberResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return team;
        }

        /// <summary>
        /// Reads the lists of the team form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role select of a member row and the sign-in role filter of the user select.
        /// Request Flow: IWorshipTeamService.GetOptionsAsync() -> IWorshipTeamRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Two result sets in one round trip: the live worship roles of the parish and the sign-in roles held by its active users; a service of
        /// another parish returns no result set, so both lists are empty.
        /// Repository Interaction: Runs StoredProcedure.WorshipTeamManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists.
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <returns>The lists.</returns>
        public async Task<WorshipTeamOptionsResult> GetOptionsAsync(int? serviceId)
        {
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.WorshipTeamManage, Scope(DefaultNumber.Six, serviceId), async grid => grid.IsConsumed ? new WorshipTeamOptionsResult() : new WorshipTeamOptionsResult
            {
                Roles = [.. await grid.ReadAsync<LookupResult>()],
                LoginRoles = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the active users of the parish, only those holding a sign-in role when one is given.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the User select of a member row.
        /// Request Flow: IWorshipTeamService.GetUsersAsync() -> IWorshipTeamRepository.GetUsersAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active users of the parish (primary or additional role) by name; a service of another parish returns no rows.
        /// Repository Interaction: Runs StoredProcedure.WorshipTeamManage with ActionId DefaultNumber.Seven (users) through IDapperHandler.QueryAsync.
        /// Response Details: The users (Id, Name).
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <param name="roleId">The sign-in role (dbo.Role), or null for every user.</param>
        /// <returns>The users.</returns>
        public async Task<List<LookupResult>> GetUsersAsync(int? serviceId, int? roleId)
        {
            var parameters = Scope(DefaultNumber.Seven, serviceId);
            parameters.Add(Params.Common.RoleId, roleId, DbType.Int32);
            var users = await dapperHandler.QueryAsync<LookupResult>(StoredProcedure.WorshipTeamManage, parameters, CommandType.StoredProcedure);
            return [.. users];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a team with its members to the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the team form in add mode.
        /// Request Flow: IWorshipTeamService.AddTeamAsync() -> IWorshipTeamRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId, the scope and UserContextData.UserId as CreatedBy; the procedure checks the service, the members (active
        /// users of the parish), the roles (worship roles of the parish) and the name in the scope, and writes the team and its members in one transaction.
        /// Repository Interaction: Runs StoredProcedure.WorshipTeamManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> AddAsync(int? serviceId, WorshipTeamDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One, serviceId);
            using var members = ToMemberTable(input.Members);
            AddTeamParameters(parameters, input, members);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipTeamManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a team of the scope and replaces its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the team form in edit mode.
        /// Request Flow: IWorshipTeamService.UpdateTeamAsync() -> IWorshipTeamRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId, the scope and UserContextData.UserId as UpdatedBy; a team of another scope is not found; the name is
        /// checked without the row itself.
        /// Repository Interaction: Runs StoredProcedure.WorshipTeamManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> UpdateAsync(int? serviceId, WorshipTeamUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two, serviceId);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            using var members = ToMemberTable(input.Members);
            AddTeamParameters(parameters, input, members);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipTeamManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a team of the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Teams grid.
        /// Request Flow: IWorshipTeamService.DeleteTeamAsync() -> IWorshipTeamRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId, the scope and UserContextData.UserId as UpdatedBy; refused while a live item of a live service uses the
        /// team.
        /// Repository Interaction: Runs StoredProcedure.WorshipTeamManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The team identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> DeleteAsync(int? serviceId, int id)
        {
            var parameters = Scope(DefaultNumber.Three, serviceId);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.WorshipTeamManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish of the token and the scope.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="serviceId">The scope: null for the parish-level teams, else the worship service.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, int? serviceId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.WorshipPlanner.ServiceId, serviceId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the members (Parish.WorshipTeamMemberType: UserId, RoleId, IsActive).
        /// </summary>
        /// <param name="members">The members.</param>
        /// <returns>The table to pass as StoredProcedure.WorshipTeamMemberType.</returns>
        public static DataTable ToMemberTable(IEnumerable<WorshipTeamMemberDTO> members)
        {
            ArgumentNullException.ThrowIfNull(members);
            var table = new DataTable();
            table.Columns.Add(nameof(WorshipTeamMemberDTO.UserId), typeof(int));
            table.Columns.Add(nameof(WorshipTeamMemberDTO.RoleId), typeof(int));
            table.Columns.Add(nameof(WorshipTeamMemberDTO.IsActive), typeof(bool));
            foreach (var member in members)
            {
                table.Rows.Add(member.UserId, member.RoleId, member.IsActive);
            }

            return table;
        }

        /// <summary>
        /// Adds the columns an add and an update share, with the members.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        /// <param name="members">The members as Parish.WorshipTeamMemberType rows.</param>
        public static void AddTeamParameters(DynamicParameters parameters, WorshipTeamBaseDTO input, DataTable members)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(members);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: WorshipPlannerLimits.TeamNameMaxLength);
            parameters.Add(Params.WorshipPlanner.Description, input.Description, DbType.String, size: WorshipPlannerLimits.DescriptionMaxLength);
            parameters.Add(Params.WorshipPlanner.Members, members.AsTableValuedParameter(StoredProcedure.WorshipTeamMemberType));
        }

        #endregion Helpers
    }
}
