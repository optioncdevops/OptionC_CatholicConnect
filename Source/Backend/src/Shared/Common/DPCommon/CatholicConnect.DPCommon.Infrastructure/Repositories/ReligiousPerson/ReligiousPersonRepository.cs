namespace CatholicConnect.DPCommon.Infrastructure.Repositories.ReligiousPerson
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IReligiousPersonRepository for the DPCommon library (the religious women, religious men and seminarians shared by the
    /// Diocese and Parish portals).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_ReligiousPerson_Manage through IDapperHandler for the diocese of UserContextData, narrowed to its parish for a Parish portal user (a
    ///   diocese user has no parish); only Result DTOs leave this layer; a password travels in its parameter and is encrypted by the procedure.
    /// </summary>
    public class ReligiousPersonRepository(IDapperHandler dapperHandler, UserContextData userContext): IReligiousPersonRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the live people of the type in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the page of the type.
        /// Request Flow: IReligiousPersonService.GetListAsync() -> IReligiousPersonRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the scope and the type, the paging, search and sort as given, and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ReligiousPersonManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ReligiousPersonBaseResult.
        /// </remarks>
        /// <param name="personType">The type (8, 9 or 35).</param>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ReligiousPersonBaseResult>> GetListAsync(int personType, ReligiousPersonQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, personType);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReligiousPersonManage, parameters, async grid => new PagedResult<ReligiousPersonBaseResult>
            {
                Items = [.. await grid.ReadAsync<ReligiousPersonBaseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one person of the type in the scope with the sacraments and the two grids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IReligiousPersonService.GetByIdAsync() -> IReligiousPersonRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A person of another scope or type is not found; the password is never read.
        /// Repository Interaction: Runs StoredProcedure.ReligiousPersonManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The person, the sacraments and the grids, or null.
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The person, or null.</returns>
        public async Task<ReligiousPersonDetailResult?> GetByIdAsync(int personType, int id)
        {
            var parameters = Scope(DefaultNumber.Four, personType);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReligiousPersonManage, parameters, async grid =>
            {
                var person = await grid.ReadFirstOrDefaultAsync<ReligiousPersonResult>();
                if (person is null)
                {
                    return null;
                }

                return new ReligiousPersonDetailResult
                {
                    Person = person,
                    Sacrament = await grid.ReadFirstOrDefaultAsync<ReligiousPersonSacramentResult>() ?? new ReligiousPersonSacramentResult { PersonId = person.Id },
                    Educations = [.. await grid.ReadAsync<ReligiousEducationResult>()],
                    Formations = [.. await grid.ReadAsync<ReligiousFormationResult>()]
                };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the lists of the form for the type.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and of the two grid dialogs.
        /// Request Flow: IReligiousPersonService.GetOptionsAsync() -> IReligiousPersonRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Ten result sets read in one round trip; the parishes are the own one for a Parish portal user.
        /// Repository Interaction: Runs StoredProcedure.ReligiousPersonManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists.
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <returns>The lists.</returns>
        public async Task<ReligiousPersonOptionsResult> GetOptionsAsync(int personType)
        {
            var parameters = Scope(DefaultNumber.Six, personType);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReligiousPersonManage, parameters, async grid => new ReligiousPersonOptionsResult
            {
                Prefixes = [.. await grid.ReadAsync<ReligiousLookupResult>()],
                BloodGroups = [.. await grid.ReadAsync<ReligiousBloodGroupResult>()],
                Designations = [.. await grid.ReadAsync<ReligiousLookupResult>()],
                FormationStages = [.. await grid.ReadAsync<ReligiousLookupResult>()],
                EducationLevels = [.. await grid.ReadAsync<ReligiousLookupResult>()],
                Programs = [.. await grid.ReadAsync<ReligiousProgramResult>()],
                Parishes = [.. await grid.ReadAsync<ReligiousLookupResult>()],
                MissionParishes = [.. await grid.ReadAsync<ReligiousMissionParishResult>()],
                Countries = [.. await grid.ReadAsync<ReligiousCountryResult>()],
                States = [.. await grid.ReadAsync<ReligiousStateResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the stored photo file name of a person of the type in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the photo.
        /// Request Flow: IReligiousPersonService.GetPhotoAsync() -> IReligiousPersonRepository.GetPhotoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A person of another scope or type, or one without a photo, gives null.
        /// Repository Interaction: Runs StoredProcedure.ReligiousPersonManage with ActionId DefaultNumber.Seven (photo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The file name, or null.</returns>
        public async Task<string?> GetPhotoFileNameAsync(int personType, int id)
        {
            var parameters = Scope(DefaultNumber.Seven, personType);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.ReligiousPersonManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a person of the type with the sacraments, the grids and the sign-in account when access is given.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IReligiousPersonService.AddAsync() -> IReligiousPersonRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the grids go as the table types StoredProcedure.ReligiousEducationType and ReligiousFormationType.
        /// Business Logic: Passes the scope, UserContextData.UserId as CreatedBy and the chosen parish (used by the Diocese portal only); the procedure checks the
        /// parish, the mission parish, the designation, the addresses, the grids and the e-mails and inserts in one transaction.
        /// Repository Interaction: Runs StoredProcedure.ReligiousPersonManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a ReligiousPersonSaveStatus.
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<ReligiousPersonSaveResult> AddAsync(int personType, ReligiousPersonDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var educations = CreateEducationTable(input.Educations);
            using var formations = CreateFormationTable(input.Formations);
            var parameters = Scope(DefaultNumber.One, personType);
            AddPersonParameters(parameters, input);
            parameters.Add(Params.ReligiousPerson.Educations, educations.AsTableValuedParameter(StoredProcedure.ReligiousEducationType));
            parameters.Add(Params.ReligiousPerson.Formations, formations.AsTableValuedParameter(StoredProcedure.ReligiousFormationType));
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<ReligiousPersonSaveResult>(StoredProcedure.ReligiousPersonManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a person of the type in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IReligiousPersonService.UpdateAsync() -> IReligiousPersonRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope and UserContextData.UserId as UpdatedBy; the procedure checks the same rules, creates or changes the sign-in account
        /// (the password only when given), replaces the grids and saves in one transaction; the photo is not touched.
        /// Repository Interaction: Runs StoredProcedure.ReligiousPersonManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ReligiousPersonSaveStatus.
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<ReligiousPersonSaveResult> UpdateAsync(int personType, ReligiousPersonUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var educations = CreateEducationTable(input.Educations);
            using var formations = CreateFormationTable(input.Formations);
            var parameters = Scope(DefaultNumber.Two, personType);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddPersonParameters(parameters, input);
            parameters.Add(Params.ReligiousPerson.Educations, educations.AsTableValuedParameter(StoredProcedure.ReligiousEducationType));
            parameters.Add(Params.ReligiousPerson.Formations, formations.AsTableValuedParameter(StoredProcedure.ReligiousFormationType));
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<ReligiousPersonSaveResult>(StoredProcedure.ReligiousPersonManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Sets the photo of a person of the type in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an uploaded photo.
        /// Request Flow: IReligiousPersonService.UploadPhotoAsync() -> IReligiousPersonRepository.SetPhotoAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the stored file name and UserContextData.UserId as UpdatedBy; the procedure returns the replaced file.
        /// Repository Interaction: Runs StoredProcedure.ReligiousPersonManage with ActionId DefaultNumber.Eight (set photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous photo file name.
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <param name="photoFileName">The stored file name.</param>
        /// <returns>The outcome with the replaced file to remove.</returns>
        public async Task<ReligiousPersonSaveResult> SetPhotoAsync(int personType, int id, string photoFileName)
        {
            var parameters = Scope(DefaultNumber.Eight, personType);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.ReligiousPerson.PhotoFileName, photoFileName, DbType.String, size: ReligiousPersonLimits.PhotoFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<ReligiousPersonSaveResult>(StoredProcedure.ReligiousPersonManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a person of the type in the scope with the sign-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IReligiousPersonService.DeleteAsync() -> IReligiousPersonRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope and UserContextData.UserId as UpdatedBy; the procedure returns the photo file the service removes.
        /// Repository Interaction: Runs StoredProcedure.ReligiousPersonManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the photo file name.
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome with the photo file to remove.</returns>
        public async Task<ReligiousPersonSaveResult> DeleteAsync(int personType, int id)
        {
            var parameters = Scope(DefaultNumber.Three, personType);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<ReligiousPersonSaveResult>(StoredProcedure.ReligiousPersonManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Removes the photo of a person of the type in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Photo button of the form.
        /// Request Flow: IReligiousPersonService.RemovePhotoAsync() -> IReligiousPersonRepository.RemovePhotoAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope and UserContextData.UserId as UpdatedBy; the procedure answers 0 when there is no photo.
        /// Repository Interaction: Runs StoredProcedure.ReligiousPersonManage with ActionId DefaultNumber.Nine (remove photo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the removed file name.
        /// </remarks>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome with the removed file.</returns>
        public async Task<ReligiousPersonSaveResult> RemovePhotoAsync(int personType, int id)
        {
            var parameters = Scope(DefaultNumber.Nine, personType);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<ReligiousPersonSaveResult>(StoredProcedure.ReligiousPersonManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user, the parish of a Parish portal user (NULL for a diocese user) and the type.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="personType">The type.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, int personType)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId > 0 ? userContext.ParishId : null, DbType.Int32);
            parameters.Add(Params.ReligiousPerson.PersonType, personType, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the person columns an add and an update share (the fields of ReligiousPersonBaseDTO without the grids).
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddPersonParameters(DynamicParameters parameters, ReligiousPersonBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.ReligiousPerson.TargetParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.ReligiousPerson.MissionParishId, input.MissionParishId, DbType.Int32);
            parameters.Add(Params.ReligiousPerson.PrefixId, input.PrefixId, DbType.Int32);
            parameters.Add(Params.ReligiousPerson.FirstName, input.FirstName, DbType.String, size: ReligiousPersonLimits.NameMaxLength);
            parameters.Add(Params.ReligiousPerson.MiddleName, input.MiddleName, DbType.String, size: ReligiousPersonLimits.NameMaxLength);
            parameters.Add(Params.ReligiousPerson.LastName, input.LastName, DbType.String, size: ReligiousPersonLimits.NameMaxLength);
            parameters.Add(Params.ReligiousPerson.DateOfBirth, input.DateOfBirth, DbType.Date);
            parameters.Add(Params.ReligiousPerson.BloodGroupId, input.BloodGroupId, DbType.Int32);
            parameters.Add(Params.ReligiousPerson.DesignationId, input.DesignationId, DbType.Int32);
            parameters.Add(Params.ReligiousPerson.Consecrators, input.Consecrators, DbType.String, size: ReligiousPersonLimits.ConsecratorsMaxLength);
            parameters.Add(Params.ReligiousPerson.Mobile, input.Mobile, DbType.String, size: ReligiousPersonLimits.PhoneMaxLength);
            parameters.Add(Params.ReligiousPerson.Email, input.Email, DbType.String, size: ReligiousPersonLimits.EmailMaxLength);
            parameters.Add(Params.ReligiousPerson.AddressLine1, input.AddressLine1, DbType.String, size: ReligiousPersonLimits.AddressMaxLength);
            parameters.Add(Params.ReligiousPerson.AddressLine2, input.AddressLine2, DbType.String, size: ReligiousPersonLimits.AddressMaxLength);
            parameters.Add(Params.ReligiousPerson.City, input.City, DbType.String, size: ReligiousPersonLimits.CityMaxLength);
            parameters.Add(Params.ReligiousPerson.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.ReligiousPerson.ZipCode, input.ZipCode, DbType.String, size: ReligiousPersonLimits.ZipMaxLength);
            parameters.Add(Params.ReligiousPerson.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.ReligiousPerson.Fax, input.Fax, DbType.String, size: ReligiousPersonLimits.PhoneMaxLength);
            parameters.Add(Params.ReligiousPerson.IsMailingSameAsPhysical, input.IsMailingSameAsPhysical, DbType.Boolean);
            parameters.Add(Params.ReligiousPerson.MailingAddressLine1, input.MailingAddressLine1, DbType.String, size: ReligiousPersonLimits.AddressMaxLength);
            parameters.Add(Params.ReligiousPerson.MailingAddressLine2, input.MailingAddressLine2, DbType.String, size: ReligiousPersonLimits.AddressMaxLength);
            parameters.Add(Params.ReligiousPerson.MailingCity, input.MailingCity, DbType.String, size: ReligiousPersonLimits.CityMaxLength);
            parameters.Add(Params.ReligiousPerson.MailingStateId, input.MailingStateId, DbType.Int32);
            parameters.Add(Params.ReligiousPerson.MailingZipCode, input.MailingZipCode, DbType.String, size: ReligiousPersonLimits.ZipMaxLength);
            parameters.Add(Params.ReligiousPerson.MailingCountryId, input.MailingCountryId, DbType.Int32);
            parameters.Add(Params.ReligiousPerson.MailingFax, input.MailingFax, DbType.String, size: ReligiousPersonLimits.PhoneMaxLength);
            parameters.Add(Params.ReligiousPerson.Notes, input.Notes, DbType.String, size: ReligiousPersonLimits.NotesMaxLength);
            parameters.Add(Params.ReligiousPerson.HasPortalAccess, input.HasPortalAccess, DbType.Boolean);
            parameters.Add(Params.ReligiousPerson.LoginEmail, input.LoginEmail, DbType.String, size: ReligiousPersonLimits.EmailMaxLength);
            parameters.Add(Params.ReligiousPerson.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.ReligiousPerson.IsLocked, input.IsLocked, DbType.Boolean);
            parameters.Add(Params.ReligiousPerson.BaptismDate, input.BaptismDate, DbType.Date);
            parameters.Add(Params.ReligiousPerson.BaptismGodfather, input.BaptismGodfather, DbType.String, size: ReligiousPersonLimits.SacramentNameMaxLength);
            parameters.Add(Params.ReligiousPerson.BaptismGodmother, input.BaptismGodmother, DbType.String, size: ReligiousPersonLimits.SacramentNameMaxLength);
            parameters.Add(Params.ReligiousPerson.BaptismParish, input.BaptismParish, DbType.String, size: ReligiousPersonLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.BaptismPastor, input.BaptismPastor, DbType.String, size: ReligiousPersonLimits.SacramentNameMaxLength);
            parameters.Add(Params.ReligiousPerson.BaptismPlace, input.BaptismPlace, DbType.String, size: ReligiousPersonLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.EucharistDate, input.EucharistDate, DbType.Date);
            parameters.Add(Params.ReligiousPerson.ReconciliationDate, input.ReconciliationDate, DbType.Date);
            parameters.Add(Params.ReligiousPerson.EucharistParish, input.EucharistParish, DbType.String, size: ReligiousPersonLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.EucharistPastor, input.EucharistPastor, DbType.String, size: ReligiousPersonLimits.SacramentNameMaxLength);
            parameters.Add(Params.ReligiousPerson.EucharistPlace, input.EucharistPlace, DbType.String, size: ReligiousPersonLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.ConfirmationDate, input.ConfirmationDate, DbType.Date);
            parameters.Add(Params.ReligiousPerson.ConfirmationParish, input.ConfirmationParish, DbType.String, size: ReligiousPersonLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.ConfirmationPastor, input.ConfirmationPastor, DbType.String, size: ReligiousPersonLimits.SacramentNameMaxLength);
            parameters.Add(Params.ReligiousPerson.ConfirmationPlace, input.ConfirmationPlace, DbType.String, size: ReligiousPersonLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.OrdinationDate, input.OrdinationDate, DbType.Date);
            parameters.Add(Params.ReligiousPerson.OrdinationParish, input.OrdinationParish, DbType.String, size: ReligiousPersonLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.OrdinationBishop, input.OrdinationBishop, DbType.String, size: ReligiousPersonLimits.SacramentNameMaxLength);
            parameters.Add(Params.ReligiousPerson.OrdinationPlace, input.OrdinationPlace, DbType.String, size: ReligiousPersonLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.OrdinationWitness1, input.OrdinationWitness1, DbType.String, size: ReligiousPersonLimits.SacramentNameMaxLength);
            parameters.Add(Params.ReligiousPerson.OrdinationWitness2, input.OrdinationWitness2, DbType.String, size: ReligiousPersonLimits.SacramentNameMaxLength);
            parameters.Add(Params.ReligiousPerson.AnointingDate, input.AnointingDate, DbType.Date);
            parameters.Add(Params.ReligiousPerson.AnointingPlace, input.AnointingPlace, DbType.String, size: ReligiousPersonLimits.AnointingPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.AnointingParish, input.AnointingParish, DbType.String, size: ReligiousPersonLimits.AnointingPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.AnointingPastor, input.AnointingPastor, DbType.String, size: ReligiousPersonLimits.SacramentNameMaxLength);
            parameters.Add(Params.ReligiousPerson.BurialPlace, input.BurialPlace, DbType.String, size: ReligiousPersonLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.BurialRites, input.BurialRites, DbType.String, size: ReligiousPersonLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.ReligiousPerson.Password, string.IsNullOrWhiteSpace(input.Password) ? null : input.Password, DbType.String, size: ReligiousPersonLimits.PasswordMaxLength);
        }

        /// <summary>
        /// Builds the table-valued parameter of the education grid (table type StoredProcedure.ReligiousEducationType), one row per grid row in order.
        /// </summary>
        /// <param name="rows">The education rows of the form.</param>
        /// <returns>The table; the caller disposes it after the query ran.</returns>
        public static DataTable CreateEducationTable(IReadOnlyList<ReligiousEducationDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var table = new DataTable();
            table.Columns.Add("RowNo", typeof(int));
            table.Columns.Add(nameof(ReligiousEducationDTO.EducationLevelId), typeof(int));
            table.Columns.Add(nameof(ReligiousEducationDTO.EducationProgramId), typeof(int));
            table.Columns.Add(nameof(ReligiousEducationDTO.Institution), typeof(string));
            table.Columns.Add(nameof(ReligiousEducationDTO.YearOfPassing), typeof(short));
            table.Columns.Add(nameof(ReligiousEducationDTO.Notes), typeof(string));
            for (int index = 0; index < rows.Count; index++)
            {
                var row = rows[index];
                table.Rows.Add(index + 1, row.EducationLevelId, (object?)row.EducationProgramId ?? DBNull.Value, row.Institution, (short)row.YearOfPassing, (object?)row.Notes ?? DBNull.Value);
            }

            return table;
        }

        /// <summary>
        /// Builds the table-valued parameter of the formation grid (table type StoredProcedure.ReligiousFormationType), one row per grid row in order.
        /// </summary>
        /// <param name="rows">The formation rows of the form.</param>
        /// <returns>The table; the caller disposes it after the query ran.</returns>
        public static DataTable CreateFormationTable(IReadOnlyList<ReligiousFormationDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var table = new DataTable();
            table.Columns.Add("RowNo", typeof(int));
            table.Columns.Add(nameof(ReligiousFormationDTO.FormationStageId), typeof(int));
            table.Columns.Add(nameof(ReligiousFormationDTO.Institution), typeof(string));
            table.Columns.Add(nameof(ReligiousFormationDTO.HeadOfInstitution), typeof(string));
            table.Columns.Add(nameof(ReligiousFormationDTO.DateFrom), typeof(DateTime));
            table.Columns.Add(nameof(ReligiousFormationDTO.DateTo), typeof(DateTime));
            table.Columns.Add(nameof(ReligiousFormationDTO.Place), typeof(string));
            for (int index = 0; index < rows.Count; index++)
            {
                var row = rows[index];
                table.Rows.Add(index + 1, row.FormationStageId, row.Institution, row.HeadOfInstitution, (object?)row.DateFrom ?? DBNull.Value, (object?)row.DateTo ?? DBNull.Value, (object?)row.Place ?? DBNull.Value);
            }

            return table;
        }

        #endregion Helpers
    }
}
