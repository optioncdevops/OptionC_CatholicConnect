namespace CatholicConnect.Donor.Application.Services.Wishlist
{
    /// <summary>
    /// Business-logic implementation of IWishlistService for the Donor microservice.
    /// Service Responsibility:
    /// - Reads, adds and removes the caller's wishlist rows; sets CanPay of each row through IPaymentGateway (the set-up of the event's
    ///   organisation; it never leaves the server).
    /// - Pays the wishlist as the legacy did (PHASE.md 1.1 Q10), with its defects fixed (D-A.41, defects 15 and 17): a typed list of rows instead
    ///   of a delimited string, decimal amounts checked on the server, every row checked (the event and the group are the caller's, the
    ///   organisation can take the payment) before anything is charged, each row saved as a one-time donation of the event's organisation through
    ///   the slice A save path (Donor.usp_Giving_Manage ActionId 1), charged to the donor's Primary method through IPaymentGateway.ChargeAsync and its answer applied
    ///   through Donor.usp_Payment_Manage ActionId 1 with the donation id it was saved under; a summary per row with the amount the donor typed.
    /// </summary>
    public class WishlistService(IWishlistRepository repository, IGivingRepository giving, IPaymentRepository payments, IPaymentMethodRepository methods, IPaymentGateway gateway, UserContextData userContext, ILogger<WishlistService> logger): IWishlistService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's wishlist with the joined groups; each row says whether it can be paid.
        /// </summary>
        /// <remarks>
        /// Purpose: My Wishlist (legacy donor-wishlist: the donor from the browser, the provider set-up of every row sent to the browser, "Raised"
        /// with cheques of any status and without gifts, defects 4 and 21).
        /// Request Flow: WishlistController.GetList() -> WishlistService.GetListAsync() -> IWishlistRepository.GetListAsync().
        /// Validation Details: WishlistQueryDTOValidator ran before the action.
        /// Business Logic: CanPay = the event is still fund-raising, not deleted and of the caller's organisations, and IPaymentGateway.CanPay
        /// answers true for the event's organisation and the caller's account.
        /// Repository Interaction: Calls IWishlistRepository.GetListAsync() (Donor.usp_Wishlist_Manage ActionId 3).
        /// Response Details: Success "Data Retrieved Successfully." with the WishlistPagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetListAsync(WishlistQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetListAsync(query);
                foreach (var item in page.Items)
                {
                    item.CanPay = item.IsAvailable && gateway.CanPay(new PaymentSetupResult { OrganizationId = item.OrganizationId, ProviderOrganizationId = item.ProviderOrganizationId, ProviderUserId = item.ProviderUserId });
                }

                result.ResultData = page;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetWishlistFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the number of listed rows of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The "events in your wishlist" check (legacy check-wishlist-exists, inline SQL with the donor from the browser).
        /// Request Flow: WishlistController.GetCount() -> WishlistService.GetCountAsync() -> IWishlistRepository.GetCountAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IWishlistRepository.GetCountAsync() (Donor.usp_Wishlist_Manage ActionId 4).
        /// Response Details: Success "Data Retrieved Successfully." with the WishlistCountResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the count.</returns>
        public async Task<ResultArgs> GetCountAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetCountAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetWishlistFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event to the caller's wishlist.
        /// </summary>
        /// <remarks>
        /// Purpose: Interested on an event card (legacy AddWishList, a GET with the donor from the browser and any event, defects 4 and 5).
        /// Request Flow: WishlistController.Add() -> WishlistService.AddAsync() -> IWishlistRepository.AddAsync().
        /// Validation Details: WishlistAddDTOValidator ran before the action.
        /// Business Logic: Outcome Done (added, or a removed row restored) -> Created "Added To Wishlist Successfully."; AlreadyAdded -> Success
        /// "Already Added To Wishlist." (the add stays idempotent); NotFound (not a fund-raising, not-deleted event of the caller's organisations)
        /// -> NotFound "No Record Found."; any other code -> InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls IWishlistRepository.AddAsync() (Donor.usp_Wishlist_Manage ActionId 1).
        /// Response Details: ResultArgs with the WishlistSaveResult (Done and AlreadyAdded), else no data.
        /// </remarks>
        /// <param name="input">The event.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddAsync(WishlistAddDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.AddAsync(input);
                var outcome = (WishlistOutcome)saved.Outcome;
                result.ResultData = outcome is WishlistOutcome.Done or WishlistOutcome.AlreadyAdded ? saved : null;
                result.StatusCode = outcome switch
                {
                    WishlistOutcome.Done => ErrorCodes.Created,
                    WishlistOutcome.AlreadyAdded => ErrorCodes.Success,
                    WishlistOutcome.NotFound => ErrorCodes.NotFound,
                    _ => ErrorCodes.InternalServerError
                };
                result.StatusMessage = outcome switch
                {
                    WishlistOutcome.Done => DonorMessages.WishlistAdded,
                    WishlistOutcome.AlreadyAdded => DonorMessages.WishlistAlreadyAdded,
                    WishlistOutcome.NotFound => ErrorMessages.NoRecordFound,
                    _ => ErrorMessages.SaveFailed
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveWishlistFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Pays rows of the wishlist: each row is saved as a one-time donation and charged through the payment gateway.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay on My Wishlist (legacy update-wishlist: a "$" / "," delimited GET string, float amounts, the session's provider id, the
        /// donation saved with OrgId 0, an empty provider answer taken as success, mismatched ids on the success and failure branches, defect 15).
        /// Request Flow: WishlistController.Pay() -> WishlistService.PayAsync() -> IGivingRepository.GetFormAsync() per row -> IGivingRepository.CreateAsync()
        /// -> IPaymentMethodRepository.GetPrimaryAsync() -> IPaymentGateway.ChargeAsync() -> IPaymentRepository.ApplyResultAsync() per row.
        /// Validation Details: WishlistPayDTOValidator ran before the action (1 to 50 rows, an event once, amount 1.00 to 999,999.99 with two
        /// decimals, Donate As 1 / 2 with its group).
        /// Business Logic: (1) Every row is checked before anything is charged: an event that is not a fund-raising, not-deleted event of the
        /// caller's organisations, or a group the caller has not joined -> NotFound "No Record Found."; an organisation that cannot take the
        /// payment (IPaymentGateway.CanPay false) -> UnprocessableEntity "Online Payment Is Not Available For This Organization."; a donor who
        /// has no Primary payment method of the organisation -> UnprocessableEntity "Add A Payment Method Before Paying." (contract v3: Wishlist
        /// Pay charges the Primary method, as MattMoney's own auto-withdrawal). (2) Each row in
        /// turn is saved as a one-time donation (Pending) and charged to that Primary method; the answer is applied to that donation. A row whose
        /// save or apply is refused keeps status Pending and the details "Failed To Save Record." (logged). (3) The answer: every row Funded ->
        /// Created "Your Payment Has Been Processed Successfully."; every row Rejected -> UnprocessableEntity "Your Payment Was Rejected." (with
        /// the summary); some rows not funded -> Created "Some Of Your Payments Were Not Successful."; otherwise -> Created "Your Payment Is Being
        /// Processed."; no row saved and charged -> InternalServerError "Failed To Save Record." (with the summary). An exception is
        /// InternalServerError (logged); rows charged before it keep their result. MattMoney unreachable, answering an HTTP error or rate-limiting (HttpRequestException) -> 503 "The Payment Provider Is Not Available. Please Try Again Later." (logged).
        /// Repository Interaction: Calls IGivingRepository.GetFormAsync() (Donor.usp_Giving_Manage ActionId 4), IGivingRepository.CreateAsync()
        /// (ActionId 1) and IPaymentRepository.ApplyResultAsync() (Donor.usp_Payment_Manage ActionId 1).
        /// Response Details: ResultArgs with the WishlistPayResult (Event, Amount, Payment Status, Payment Details per row, and the total).
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>ResultArgs with the summary.</returns>
        public async Task<ResultArgs> PayAsync(WishlistPayDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var forms = new List<DonationFormResult>();
                var primaries = new List<PaymentMethodChargeResult>();
                foreach (var line in input.Lines)
                {
                    var form = await giving.GetFormAsync(new DonationTargetDTO { EventId = line.EventId });
                    if (form is null || (line.DonorTypeId == DonationLimits.DonorTypeGroup && !form.Groups.Exists(group => group.GroupId == line.GroupId)))
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        return result;
                    }

                    if (!gateway.CanPay(form.Setup))
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.PaymentNotAvailable;
                        return result;
                    }

                    var primary = await methods.GetPrimaryAsync(new PaymentMethodPrimaryQueryDTO { DonorId = userContext.UserId, OrganizationId = form.Setup.OrganizationId });
                    if (primary is null)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.PaymentMethodRequired;
                        return result;
                    }

                    forms.Add(form);
                    primaries.Add(primary);
                }

                var summary = new WishlistPayResult();
                for (int index = 0; index < input.Lines.Count; index++)
                {
                    var line = input.Lines[index];
                    var form = forms[index];
                    var row = new WishlistPaymentRowResult { EventId = line.EventId, EventName = form.Header.EventName, OrganizationName = form.Header.OrganizationName, Amount = line.Amount, PaymentDetails = ErrorMessages.SaveFailed };
                    summary.Rows.Add(row);
                    summary.TotalAmount += line.Amount;

                    var saved = await giving.CreateAsync(new DonationSaveDTO { EventId = line.EventId, DonorTypeId = line.DonorTypeId, GroupId = line.DonorTypeId == DonationLimits.DonorTypeGroup ? line.GroupId : null, Amount = line.Amount, DonationFrequency = GivingLimits.FrequencyOneTime });
                    if (saved.Outcome != (int)GivingOutcome.Done)
                    {
                        AppLogger.LogError(logger, null, DonorLogMessages.WishlistRowRefused, line.EventId, saved.Outcome);
                        continue;
                    }

                    row.DonationId = saved.DonationId;
                    var payer = userContext.UserDetails.FirstOrDefault() ?? new UserDetails();
                    var payment = await gateway.ChargeAsync(new PaymentChargeDTO { DonationId = saved.DonationId, Amount = line.Amount, OrganizationId = saved.OrganizationId, Method = primaries[index], Email = payer.Email });
                    var applied = await payments.ApplyResultAsync(new PaymentApplyDTO { DonationId = saved.DonationId, PaymentStatusId = payment.PaymentStatusId, ProviderReference = payment.ProviderReference, ProviderFuzeId = payment.ProviderFuzeId, PaymentMethodId = primaries[index].PaymentMethodId, FailedReason = payment.FailedReason });
                    if (applied.Outcome != (int)GivingOutcome.Done)
                    {
                        AppLogger.LogError(logger, null, DonorLogMessages.PaymentApplyRefused, saved.DonationId, applied.Outcome);
                        continue;
                    }

                    var status = (PaymentStatus)applied.PaymentStatusId;
                    row.PaymentStatusId = applied.PaymentStatusId;
                    row.ProviderReference = applied.ProviderReference;
                    row.PaymentDetails = status switch
                    {
                        PaymentStatus.Funded => DonorMessages.PaymentSucceeded,
                        PaymentStatus.Rejected => string.IsNullOrWhiteSpace(payment.FailedReason) ? DonorMessages.PaymentRejected : payment.FailedReason,
                        PaymentStatus.New or PaymentStatus.Processing or PaymentStatus.Pending or PaymentStatus.Cancelled or PaymentStatus.Reversal or PaymentStatus.Disputed => DonorMessages.PaymentProcessing,
                        _ => DonorMessages.PaymentProcessing
                    };
                }

                int funded = summary.Rows.Count(row => row.PaymentStatusId == (int)PaymentStatus.Funded);
                int rejected = summary.Rows.Count(row => row.PaymentStatusId == (int)PaymentStatus.Rejected);
                int failed = summary.Rows.Count(row => row.DonationId == 0 || row.ProviderReference is null);
                result.ResultData = summary;
                result.StatusCode = rejected == summary.Rows.Count ? ErrorCodes.UnprocessableEntity
                    : failed == summary.Rows.Count ? ErrorCodes.InternalServerError
                    : ErrorCodes.Created;
                result.StatusMessage = funded == summary.Rows.Count ? DonorMessages.PaymentSucceeded
                    : rejected == summary.Rows.Count ? DonorMessages.PaymentRejected
                    : failed == summary.Rows.Count ? ErrorMessages.SaveFailed
                    : rejected > 0 || failed > 0 ? DonorMessages.WishlistPaymentPartial
                    : DonorMessages.PaymentProcessing;
            }
            catch (HttpRequestException ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PayWishlistFailed, userContext.UserId);
                result.StatusCode = DonorErrorCodes.ServiceUnavailable;
                result.StatusMessage = DonorMessages.PaymentProviderUnavailable;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PayWishlistFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a listed row of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove on My Wishlist (legacy remove-donor-wishlist: inline SQL by concatenation, any row of any donor, defect 17).
        /// Request Flow: WishlistController.Remove() -> WishlistService.RemoveAsync() -> IWishlistRepository.RemoveAsync().
        /// Validation Details: WishlistKeyDTOValidator ran before the action.
        /// Business Logic: Outcome Done -> Success "Removed Successfully."; NotFound (not a listed row of the caller) -> NotFound "No Record
        /// Found."; any other code -> InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls IWishlistRepository.RemoveAsync() (Donor.usp_Wishlist_Manage ActionId 2).
        /// Response Details: ResultArgs with the WishlistSaveResult on Done, else no data.
        /// </remarks>
        /// <param name="key">The wishlist row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveAsync(WishlistKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.RemoveAsync(key);
                var outcome = (WishlistOutcome)saved.Outcome;
                result.ResultData = outcome == WishlistOutcome.Done ? saved : null;
                result.StatusCode = outcome switch
                {
                    WishlistOutcome.Done => ErrorCodes.Success,
                    WishlistOutcome.NotFound => ErrorCodes.NotFound,
                    WishlistOutcome.AlreadyAdded => ErrorCodes.InternalServerError,
                    _ => ErrorCodes.InternalServerError
                };
                result.StatusMessage = outcome switch
                {
                    WishlistOutcome.Done => DonorMessages.WishlistRemoved,
                    WishlistOutcome.NotFound => ErrorMessages.NoRecordFound,
                    WishlistOutcome.AlreadyAdded => ErrorMessages.SaveFailed,
                    _ => ErrorMessages.SaveFailed
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveWishlistFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
