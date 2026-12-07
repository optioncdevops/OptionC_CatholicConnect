namespace CatholicConnect.Donor.Application.Services.Category
{
    /// <summary>
    /// Business-logic implementation of ICategoryService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls ICategoryRepository, maps the outcome codes of the procedure (DonationOutcome) to a status and a catalog message (the legacy texts
    ///   "Could Not Save / Update, Category Already Exists."), and owns every ResultArgs. The global category (OrgId -1) and another
    ///   organisation's categories are never changed: the procedure answers NotFound.
    /// </summary>
    public class CategoryService(ICategoryRepository repository, UserContextData userContext, ILogger<CategoryService> logger): ICategoryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation's and the global categories.
        /// </summary>
        /// <remarks>
        /// Purpose: The Charitable Organization Donation list.
        /// Request Flow: CategoryController.GetList() -> CategoryService.GetListAsync() -> ICategoryRepository.GetListAsync().
        /// Validation Details: CategoryQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls ICategoryRepository.GetListAsync() (Donor.usp_Category_Manage ActionId 5).
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging and search (every category is listed with its status).</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetListAsync(CategoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetCategoriesFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one category of the organisation or the global one.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit load (legacy GetOrganizationCategory, which had no organisation check).
        /// Request Flow: CategoryController.GetById() -> CategoryService.GetByIdAsync() -> ICategoryRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: Another organisation's, a deleted or an unknown category is NotFound.
        /// Repository Interaction: Calls ICategoryRepository.GetByIdAsync() (Donor.usp_Category_Manage ActionId 4).
        /// Response Details: Success with a CategoryResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="categoryId">The category.</param>
        /// <returns>ResultArgs with the category.</returns>
        public async Task<ResultArgs> GetByIdAsync(int categoryId)
        {
            var result = new ResultArgs();
            try
            {
                var category = await repository.GetByIdAsync(categoryId);
                if (category is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.ResultData = category;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetCategoriesFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the organisation's and the global categories that are not deleted.
        /// </summary>
        /// <remarks>
        /// Purpose: The category selects of the donation screens (later slices of phase 2).
        /// Request Flow: CategoryController.GetPicker() -> CategoryService.GetPickerAsync() -> ICategoryRepository.GetPickerAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the procedure.
        /// Repository Interaction: Calls ICategoryRepository.GetPickerAsync() (Donor.usp_Category_Manage ActionId 6).
        /// Response Details: Success with the categories; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the categories.</returns>
        public async Task<ResultArgs> GetPickerAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetPickerAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetCategoriesFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Category (legacy getorgdonation-category ActionId 1, a GET).
        /// Request Flow: CategoryController.Create() -> CategoryService.CreateAsync() -> ICategoryRepository.CreateAsync().
        /// Validation Details: CategoryCreateDTOValidator ran before the action.
        /// Business Logic: One transaction in the procedure. Outcomes: Done Created; NameInUse Conflict "Could Not Save, Category Already
        /// Exists."; any other code InternalServerError.
        /// Repository Interaction: Calls ICategoryRepository.CreateAsync() (Donor.usp_Category_Manage ActionId 1).
        /// Response Details: Created "Saved Successfully." with a CategorySaveResult; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CreateAsync(CategoryCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.CreateAsync(input);
                switch ((DonationOutcome)saved.Outcome)
                {
                    case DonationOutcome.Done:
                        result.ResultData = saved;
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        break;
                    case DonationOutcome.NameInUse:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DonorMessages.CategorySaveExists;
                        break;
                    case DonationOutcome.NotFound:
                    case DonationOutcome.ImageLimit:
                    case DonationOutcome.InvalidReference:
                    case DonationOutcome.ExistingDonor:
                    case DonationOutcome.InvalidState:
                    case DonationOutcome.AccountUnavailable:
                    case DonationOutcome.InvalidReceiver:
                    case DonationOutcome.Paid:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveCategoryFailed, 0, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Category (legacy getorgdonation-category ActionId 2, a GET with no organisation check).
        /// Request Flow: CategoryController.Update() -> CategoryService.UpdateAsync() -> ICategoryRepository.UpdateAsync().
        /// Validation Details: CategoryUpdateDTOValidator ran before the action.
        /// Business Logic: Outcomes: Done Success; NotFound NotFound (the global row, another organisation's, unknown or deleted); NameInUse
        /// Conflict "Could Not Update, Category Already Exists."; any other code InternalServerError.
        /// Repository Interaction: Calls ICategoryRepository.UpdateAsync() (Donor.usp_Category_Manage ActionId 2).
        /// Response Details: Success "Updated Successfully."; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The category and its name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(CategoryUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.UpdateAsync(input);
                switch ((DonationOutcome)saved.Outcome)
                {
                    case DonationOutcome.Done:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                        break;
                    case DonationOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DonationOutcome.NameInUse:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DonorMessages.CategoryUpdateExists;
                        break;
                    case DonationOutcome.ImageLimit:
                    case DonationOutcome.InvalidReference:
                    case DonationOutcome.ExistingDonor:
                    case DonationOutcome.InvalidState:
                    case DonationOutcome.AccountUnavailable:
                    case DonationOutcome.InvalidReceiver:
                    case DonationOutcome.Paid:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveCategoryFailed, input.CategoryId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Activates or deactivates a category of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate in the action column of Charitable Organization Donation (owner review 2026-12-01; Deactivate is the former
        /// soft Delete, legacy: soft delete by id with no organisation check, so the global row was deletable by URL).
        /// Request Flow: CategoryController.ChangeStatus() -> CategoryService.ChangeStatusAsync() -> ICategoryRepository.ChangeStatusAsync().
        /// Validation Details: CategoryStatusDTOValidator ran before the action.
        /// Business Logic: Outcomes: Done Success; NotFound NotFound (the global row, another organisation's, unknown or deleted); any other code
        /// InternalServerError. Names are unique among the not-deleted categories, so an Activate is never refused for its name. A category used by
        /// donations can be deactivated; it only leaves the pickers.
        /// Repository Interaction: Calls ICategoryRepository.ChangeStatusAsync() (Donor.usp_Category_Manage ActionId 7).
        /// Response Details: Success "Activated Successfully." or "Deactivated Successfully."; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The category and its new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangeStatusAsync(CategoryStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.ChangeStatusAsync(input);
                switch ((DonationOutcome)saved.Outcome)
                {
                    case DonationOutcome.Done:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = input.IsActive ? DonorMessages.CategoryActivated : DonorMessages.CategoryDeactivated;
                        break;
                    case DonationOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DonationOutcome.NameInUse:
                    case DonationOutcome.ImageLimit:
                    case DonationOutcome.InvalidReference:
                    case DonationOutcome.ExistingDonor:
                    case DonationOutcome.InvalidState:
                    case DonationOutcome.AccountUnavailable:
                    case DonationOutcome.InvalidReceiver:
                    case DonationOutcome.Paid:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveCategoryFailed, input.CategoryId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a category of the organisation (soft).
        /// </summary>
        /// <remarks>
        /// Purpose: Delete Category (legacy: soft delete by id with no organisation check, so the global row was deletable by URL). Separate from the
        /// status since the owner review of 2026-12-02: a deleted category leaves the page.
        /// Request Flow: CategoryController.Delete() -> CategoryService.DeleteAsync() -> ICategoryRepository.DeleteAsync().
        /// Validation Details: None.
        /// Business Logic: Outcomes: Done Success; NotFound NotFound (the global row, another organisation's, unknown or already deleted); any
        /// other code InternalServerError. A category used by donations can be deleted (legacy); reports keep its name.
        /// Repository Interaction: Calls ICategoryRepository.DeleteAsync() (Donor.usp_Category_Manage ActionId 3).
        /// Response Details: Success "Deleted Successfully."; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="categoryId">The category.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(int categoryId)
        {
            var result = new ResultArgs();
            try
            {
                var saved = await repository.DeleteAsync(categoryId);
                switch ((DonationOutcome)saved.Outcome)
                {
                    case DonationOutcome.Done:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DeleteSuccess;
                        break;
                    case DonationOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DonationOutcome.NameInUse:
                    case DonationOutcome.ImageLimit:
                    case DonationOutcome.InvalidReference:
                    case DonationOutcome.ExistingDonor:
                    case DonationOutcome.InvalidState:
                    case DonationOutcome.AccountUnavailable:
                    case DonationOutcome.InvalidReceiver:
                    case DonationOutcome.Paid:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.DeleteFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveCategoryFailed, categoryId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
