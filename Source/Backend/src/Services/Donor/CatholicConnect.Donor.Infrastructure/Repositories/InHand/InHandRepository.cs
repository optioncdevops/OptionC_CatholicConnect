namespace CatholicConnect.Donor.Infrastructure.Repositories.InHand
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInHandRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_InHand_Manage through IDapperHandler with the names of Params. Every call passes @OrgId = UserContextData.OrganizationId
    ///   and @UserId = UserContextData.UserId (the receiver of the donation); no organisation, receiver or creator comes from the body.
    /// - Sends the item lines of an in-kind gift as the table type Donor.InKindLineList, each line with its item id (legacy defect 4).
    /// </summary>
    public class InHandRepository(IDapperHandler dapperHandler, UserContextData userContext): IInHandRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the donors and the groups of the In Hand form.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor and group selects.
        /// Request Flow: InHandService.GetFormDataAsync() -> InHandRepository.GetPeopleAsync() -> Donor.usp_InHand_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token.
        /// Repository Interaction: Donor.usp_InHand_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The donors and the groups.
        /// </remarks>
        /// <returns>The donors and the groups.</returns>
        public async Task<(List<InHandPersonResult> Donors, List<InHandGroupResult> Groups)> GetPeopleAsync()
        {
            var people = await dapperHandler.QueryMultipleAsync(StoredProcedure.InHandManage, Scoped(DefaultNumber.Two), async grid =>
            {
                List<InHandPersonResult> donors = [.. await grid.ReadAsync<InHandPersonResult>()];
                List<InHandGroupResult> groups = [.. await grid.ReadAsync<InHandGroupResult>()];
                return (donors, groups);
            }, CommandType.StoredProcedure);
            return people;
        }

        /// <summary>
        /// Returns the joined members of a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Member select.
        /// Request Flow: InHandService.GetGroupMembersAsync() -> InHandRepository.GetGroupMembersAsync() -> Donor.usp_InHand_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token and the group; result set 1 tells whether the group is the organisation's.
        /// Repository Interaction: Donor.usp_InHand_Manage ActionId 3 (DefaultNumber.Three) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The members, or null when the group is not found.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The members, or null.</returns>
        public async Task<List<InHandPersonResult>?> GetGroupMembersAsync(int groupId)
        {
            var parameters = Scoped(DefaultNumber.Three);
            parameters.Add(Params.Common.GroupId, groupId, DbType.Int32);
            var members = await dapperHandler.QueryMultipleAsync(StoredProcedure.InHandManage, parameters, async grid => await grid.ReadSingleAsync<bool>() ? [.. await grid.ReadAsync<InHandPersonResult>()] : (List<InHandPersonResult>?)null, CommandType.StoredProcedure);
            return members;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an in-hand donation in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the In Hand form (legacy SaveInHandsByAdmin, a GET with every id from the browser).
        /// Request Flow: InHandService.CreateAsync() -> InHandRepository.CreateAsync() -> Donor.usp_InHand_Manage.
        /// Validation Details: None; InHandCreateDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the trimmed texts, the typed money and the item lines as a table type; texts that do not
        /// belong to the chosen donation type are not sent.
        /// Repository Interaction: Donor.usp_InHand_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, InHandId, DonorId).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<InHandSaveResult> CreateAsync(InHandCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            bool isGift = input.DonationTypeId == DonationLimits.DonationTypeGift;
            bool isCheque = input.DonationTypeId == DonationLimits.DonationTypeCheque;
            bool isFreeTextGift = isGift && input.Lines.Count == 0;
            var parameters = Scoped(DefaultNumber.One);
            parameters.Add(Params.InHand.IsNewDonor, input.IsNewDonor, DbType.Boolean);
            parameters.Add(Params.Common.DonorId, input.IsNewDonor ? null : input.DonorId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.IsNewDonor ? input.FirstName?.Trim() : null, DbType.AnsiString, size: AuthenticationLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.IsNewDonor ? input.LastName?.Trim() : null, DbType.AnsiString, size: AuthenticationLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.IsNewDonor ? input.Email?.Trim() : null, DbType.AnsiString, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.PhoneNumber, input.IsNewDonor ? input.PhoneNumber?.Trim() : null, DbType.AnsiString, size: ProfileLimits.PhoneDigits);
            parameters.Add(Params.Common.DonorTypeId, input.IsNewDonor ? DonationLimits.DonorTypeIndividual : input.DonorTypeId, DbType.Int32);
            parameters.Add(Params.Common.GroupId, !input.IsNewDonor && input.DonorTypeId == DonationLimits.DonorTypeGroup ? input.GroupId : null, DbType.Int32);
            parameters.Add(Params.InHand.IsOrgDonation, input.IsOrgDonation, DbType.Boolean);
            parameters.Add(Params.Common.EventId, input.IsOrgDonation ? null : input.EventId, DbType.Int32);
            parameters.Add(Params.Common.CategoryId, input.IsOrgDonation ? input.CategoryId : null, DbType.Int32);
            parameters.Add(Params.InHand.DonationType, input.DonationTypeId, DbType.Int32);
            parameters.Add(Params.Common.Amount, isGift && !isFreeTextGift ? null : input.Amount, DbType.Decimal, precision: 18, scale: DonationLimits.MoneyDecimals);
            parameters.Add(Params.InHand.GiftType, isFreeTextGift ? input.GiftType?.Trim() : null, DbType.AnsiString, size: DonationLimits.GiftTypeMaxLength);
            parameters.Add(Params.InHand.GiftQuantity, isFreeTextGift ? input.GiftQuantity : null, DbType.Int32);
            parameters.Add(Params.InHand.Lines, BuildLines(isGift ? input.Lines : []).AsTableValuedParameter(StoredProcedure.InKindLineListType));
            parameters.Add(Params.InHand.ChequeNumber, isCheque ? input.ChequeNumber?.Trim() : null, DbType.AnsiString, size: DonationLimits.ChequeColumnLength);
            parameters.Add(Params.InHand.AccountNumber, isCheque ? input.AccountNumber?.Trim() : null, DbType.AnsiString, size: DonationLimits.ChequeColumnLength);
            parameters.Add(Params.InHand.ChequeDate, isCheque ? input.ChequeDate?.Date : null, DbType.Date);
            parameters.Add(Params.Common.Description, string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(), DbType.AnsiString, size: DonationLimits.DescriptionColumnLength);
            var outcome = await dapperHandler.QuerySingleAsync<InHandSaveResult>(StoredProcedure.InHandManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// The parameters every call starts with: the action and the scope of the token (the organisation and the user).
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameters.</returns>
        private DynamicParameters Scoped(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Builds the rows of the table type Donor.InKindLineList (ItemId, Quantity, EstimatedAmount), one per line with its own item id.
        /// </summary>
        /// <param name="lines">The lines.</param>
        /// <returns>The table.</returns>
        private static DataTable BuildLines(List<InKindLineDTO> lines)
        {
            var rows = new DataTable();
            rows.Columns.Add(nameof(InKindLineDTO.ItemId), typeof(int));
            rows.Columns.Add(nameof(InKindLineDTO.Quantity), typeof(int));
            rows.Columns.Add(nameof(InKindLineDTO.EstimatedAmount), typeof(decimal));
            foreach (var line in lines)
            {
                rows.Rows.Add(line.ItemId, line.Quantity, line.EstimatedAmount);
            }

            return rows;
        }

        #endregion Helpers
    }
}
