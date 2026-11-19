namespace CatholicConnect.Donor.Application.Services.Organization
{
    /// <summary>
    /// Business-logic implementation of IOrganizationService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls IOrganizationRepository, maps the outcome codes of the procedure (DirectoryOutcome) to a status and a catalog message, stores and
    ///   serves the logos through IFileHandlerService under ApplicationFilePath:Doc_BasePath, and owns every ResultArgs.
    /// </summary>
    public class OrganizationService(IOrganizationRepository repository, IFileHandlerService fileHandler, ILogger<OrganizationService> logger): IOrganizationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation list.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation list of the SuperAdmin.
        /// Request Flow: OrganizationController.GetList() -> OrganizationService.GetListAsync() -> IOrganizationRepository.GetListAsync().
        /// Validation Details: OrganizationQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls IOrganizationRepository.GetListAsync() (Donor.usp_Organization_Manage ActionId 5).
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetListAsync(OrganizationQueryDTO query)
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
                AppLogger.LogError(logger, ex, DonorLogMessages.GetOrganizationsListFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns every field of one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation form in edit mode.
        /// Request Flow: OrganizationController.GetById() -> OrganizationService.GetByIdAsync() -> IOrganizationRepository.GetByIdAsync().
        /// Validation Details: None.
        /// Business Logic: An unknown organisation is NotFound (404 with a message, not 204).
        /// Repository Interaction: Calls IOrganizationRepository.GetByIdAsync() (Donor.usp_Organization_Manage ActionId 4).
        /// Response Details: Success with "Data Retrieved Successfully." and an OrganizationDetailResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>ResultArgs with the organisation.</returns>
        public async Task<ResultArgs> GetByIdAsync(int organizationId)
        {
            var result = new ResultArgs();
            try
            {
                var organization = await repository.GetByIdAsync(organizationId);
                if (organization is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.ResultData = organization;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetOrganizationFailed, organizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the logo of an organisation as a file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo; the browser never receives a path.
        /// Request Flow: OrganizationController.GetLogo() -> OrganizationService.GetLogoAsync() -> IOrganizationRepository.GetLogoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: None.
        /// Business Logic: Reads the file from DonorFilePaths.OrganizationLogoFolder under the service file root; an unknown organisation, no logo
        /// or a file that is not in the folder (a legacy name) is NotFound; a missing file is logged. The media type follows the extension.
        /// Repository Interaction: Calls IOrganizationRepository.GetLogoFileNameAsync() (Donor.usp_Organization_Manage ActionId 4).
        /// Response Details: Success with a FileDownloadResult; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> GetLogoAsync(int organizationId)
        {
            var result = new ResultArgs();
            try
            {
                var stored = await repository.GetLogoFileNameAsync(organizationId);
                string? fileName = stored?.FileName;
                byte[]? content = string.IsNullOrEmpty(fileName) ? null : await fileHandler.GetFileAsync(DonorFilePaths.OrganizationLogoFolder, fileName);
                if (!string.IsNullOrEmpty(fileName) && content is null)
                {
                    AppLogger.LogWarning(logger, null, DonorLogMessages.LogoFileMissing, organizationId);
                }

                if (string.IsNullOrEmpty(fileName) || content is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    string extension = Path.GetExtension(fileName).ToLowerInvariant();
                    string contentType = DonorFilePaths.JpegContentType;
                    if (string.Equals(extension, ImageUploadLimits.PngExtension, StringComparison.Ordinal))
                    {
                        contentType = DonorFilePaths.PngContentType;
                    }
                    else if (string.Equals(extension, ImageUploadLimits.GifExtension, StringComparison.Ordinal))
                    {
                        contentType = DonorFilePaths.GifContentType;
                    }

                    result.ResultData = new FileDownloadResult { Content = content, ContentType = contentType };
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.LogoFailed, organizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the organisation access rights.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation access rights page.
        /// Request Flow: OrganizationController.GetAccessRights() -> OrganizationService.GetAccessRightsAsync() -> IOrganizationRepository.GetAccessRightsAsync().
        /// Validation Details: OrganizationQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; only organisations whose licence has not ended (legacy).
        /// Repository Interaction: Calls IOrganizationRepository.GetAccessRightsAsync() (Donor.usp_Organization_Manage ActionId 6).
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetAccessRightsAsync(OrganizationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetAccessRightsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetOrganizationsListFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an organisation and its first Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Organization (legacy save-organization, IsUpdate 0).
        /// Request Flow: OrganizationController.Create() -> OrganizationService.CreateAsync() -> IOrganizationRepository.CreateAsync().
        /// Validation Details: OrganizationCreateDTOValidator ran before the action (fields, dates, the strength rule of the Admin password).
        /// Business Logic: One transaction in the procedure. Outcomes: Done Created with the new id; EmailInUse Conflict (the legacy answered
        /// success); LookupInvalid UnprocessableEntity; any other code InternalServerError. No password is returned or mailed.
        /// Repository Interaction: Calls IOrganizationRepository.CreateAsync() (Donor.usp_Organization_Manage ActionId 1).
        /// Response Details: Created "Saved Successfully." with an OrganizationSaveResult; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CreateAsync(OrganizationCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.CreateAsync(input);
                switch ((DirectoryOutcome)saved.Outcome)
                {
                    case DirectoryOutcome.Done:
                        result.ResultData = saved;
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        break;
                    case DirectoryOutcome.EmailInUse:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DonorMessages.OrganizationEmailInUse;
                        break;
                    case DirectoryOutcome.LookupInvalid:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.LookupInvalid;
                        break;
                    case DirectoryOutcome.NotFound:
                    case DirectoryOutcome.AlreadyMember:
                    case DirectoryOutcome.Joined:
                    case DirectoryOutcome.Reactivated:
                    case DirectoryOutcome.NotADonor:
                    case DirectoryOutcome.NotPromotable:
                    case DirectoryOutcome.NotDemotable:
                    case DirectoryOutcome.CannotDemoteSelf:
                    case DirectoryOutcome.AccountUnavailable:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveOrganizationFailed, 0);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stores the logo of an organisation, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the organisation form (legacy UploadFiles, which kept the client's name and deleted a client-named file).
        /// Request Flow: OrganizationController.UploadLogo() -> OrganizationService.UploadLogoAsync() -> IFileHandlerService.SaveFileAsAsync() and IOrganizationRepository.SetLogoAsync().
        /// Validation Details: OrganizationLogoDTOValidator ran before the action (PNG, JPEG or GIF by extension and content, at most 1 MB).
        /// Business Logic: Saves the file as {organizationId}_{guid}{ext} in DonorFilePaths.OrganizationLogoFolder, records it, then deletes the
        /// file it replaced; when the organisation is unknown or the save fails, the new file is deleted instead.
        /// Repository Interaction: Calls IOrganizationRepository.SetLogoAsync() (Donor.usp_Organization_Manage ActionId 8).
        /// Response Details: Success "Updated Successfully."; BadRequest "Image Is Required."; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The organisation and the image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UploadLogoAsync(OrganizationLogoDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            string? storedName = null;
            string? staleFile = null;
            try
            {
                if (input.File is not { Length: > 0 })
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DonorMessages.ImageRequired;
                }
                else
                {
                    string wantedName = string.Format(CultureInfo.InvariantCulture, DonorFilePaths.StoredFileName, input.OrganizationId, Guid.NewGuid(), Path.GetExtension(input.File.FileName).ToLowerInvariant());
                    storedName = await fileHandler.SaveFileAsAsync(input.File, DonorFilePaths.OrganizationLogoFolder, wantedName);
                    var saved = await repository.SetLogoAsync(input.OrganizationId, storedName);
                    if ((DirectoryOutcome)saved.Outcome == DirectoryOutcome.Done)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                        staleFile = saved.PreviousFileName;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        staleFile = storedName;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.LogoFailed, input.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                staleFile = storedName;
            }

            if (!string.IsNullOrEmpty(staleFile))
            {
                try
                {
                    fileHandler.DeleteFile(Path.Combine(DonorFilePaths.OrganizationLogoFolder, staleFile));
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, DonorLogMessages.FileCleanupFailed, staleFile);
                }
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Organization (legacy save-organization, IsUpdate 1).
        /// Request Flow: OrganizationController.Update() -> OrganizationService.UpdateAsync() -> IOrganizationRepository.UpdateAsync().
        /// Validation Details: OrganizationUpdateDTOValidator ran before the action.
        /// Business Logic: One transaction in the procedure; with DMS on, the account with the organisation e-mail holds role Admin there;
        /// with the Event (EMS) access switched on from off, the Admin accounts become Event Managers (nothing is cleared when it goes off).
        /// Outcomes: Done Success; NotFound NotFound; LookupInvalid UnprocessableEntity; any other code InternalServerError.
        /// Repository Interaction: Calls IOrganizationRepository.UpdateAsync() (Donor.usp_Organization_Manage ActionId 2).
        /// Response Details: Success "Updated Successfully."; NotFound "No Record Found."; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(OrganizationUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.UpdateAsync(input);
                switch ((DirectoryOutcome)saved.Outcome)
                {
                    case DirectoryOutcome.Done:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                        break;
                    case DirectoryOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case DirectoryOutcome.LookupInvalid:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.LookupInvalid;
                        break;
                    case DirectoryOutcome.EmailInUse:
                    case DirectoryOutcome.AlreadyMember:
                    case DirectoryOutcome.Joined:
                    case DirectoryOutcome.Reactivated:
                    case DirectoryOutcome.NotADonor:
                    case DirectoryOutcome.NotPromotable:
                    case DirectoryOutcome.NotDemotable:
                    case DirectoryOutcome.CannotDemoteSelf:
                    case DirectoryOutcome.AccountUnavailable:
                    default:
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveOrganizationFailed, input.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the organisation access rights of one page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the organisation access rights (legacy get-ecosystem-accessrights ActionId 2, a WHILE loop over CSV lists).
        /// Request Flow: OrganizationController.SaveAccessRights() -> OrganizationService.SaveAccessRightsAsync() -> IOrganizationRepository.SaveAccessRightsAsync().
        /// Validation Details: OrganizationAccessDTOValidator ran before the action (1 to 100 distinct rows).
        /// Business Logic: One set-based statement over the Donor and Event access of each row; organisations whose licence has ended are not changed
        /// (they are changed through Edit); an organisation whose Event access goes on gets its Admin accounts as Event Managers.
        /// Repository Interaction: Calls IOrganizationRepository.SaveAccessRightsAsync() (Donor.usp_Organization_Manage ActionId 7).
        /// Response Details: Success "Updated Successfully."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveAccessRightsAsync(OrganizationAccessDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                await repository.SaveAccessRightsAsync(input);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveOrganizationAccessFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
