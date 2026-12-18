namespace CatholicConnect.Diocese.API.Legacy
{
    /// <summary>
    /// Checks the body of an allowed legacy write call before LegacyDioceseForwarder sends it on. The legacy API validates almost nothing (Inventory D
    /// section 4, Inventory E sections 5, 13, 14 and 21): a wrong value is cut silently or ends in a 500. So the body of each write endpoint of
    /// LegacyDioceseWriteEndpoints is read into its typed DTO and checked by its FluentValidation validator (400 with field errors, the same body
    /// as FluentValidationFilter), then by the business rules of ILegacyWriteCheckService (409 for a duplicate school group name), and the rich-text
    /// content of a training event is made safe. The body stays readable for the forwarder: a JSON body is passed on unchanged except for the safe
    /// content; a multipart body is passed on as it came. Any other endpoint passes untouched.
    /// It runs after ILegacyDioceseService allowed the call (the right and the diocese link are checked first), which is why the rules are applied
    /// here and not by FluentValidationFilter: the controller binds no body, so the multipart upload can be streamed (NoFormValueBindingAttribute).
    /// </summary>
    public sealed class LegacyWriteGuard(IValidator<LegacySchoolGroupSaveDTO> schoolGroupValidator, IValidator<LegacySchoolGroupUpdateDTO> schoolGroupUpdateValidator, IValidator<LegacyFileSaveDTO> fileValidator, IValidator<LegacyTrainingEventSaveDTO> trainingEventValidator, IValidator<LegacyRegisterUsersDTO> registerUsersValidator, IValidator<LegacyCertificationPeriodSaveDTO> certificationValidator, ILegacyWriteCheckService checks): ILegacyWriteGuard
    {
        /// <summary>The field name of an error that concerns the whole body.</summary>
        private const string RequestField = "request";

        /// <summary>The JSON property of the training event content.</summary>
        private const string DescriptionProperty = "description";

        /// <summary>The multipart form fields of FileLibraryInputs.FileSave (the form reader ignores the letter case).</summary>
        private const string IdField = "Id";

        /// <summary>The title form field.</summary>
        private const string TitleField = "Title";

        /// <summary>The description form field.</summary>
        private const string DescriptionField = "Description";

        /// <summary>The start date form field.</summary>
        private const string StartDateField = "StartDate";

        /// <summary>The end date form field.</summary>
        private const string EndDateField = "EndDate";

        /// <summary>The Target Schools form field.</summary>
        private const string TargetSchoolsField = "TargetSchools";

        /// <summary>The Target Audience form field.</summary>
        private const string TargetAudienceField = "TargetAudience";

        /// <summary>The Is Available form field.</summary>
        private const string IsAvailableField = "IsAvailable";

        /// <summary>The JSON reading of the legacy API (ASP.NET Core web defaults: names in any letter case, numbers also from text).</summary>
        private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

        /// <summary>
        /// Checks, and where needed rewrites, the body of the current request for the endpoint the guard allowed.
        /// </summary>
        /// <remarks>
        /// SchoolGroup/InsertSchoolGroup and UpdateSchoolGroup: LegacySchoolGroupSaveDTOValidator or LegacySchoolGroupUpdateDTOValidator, then
        /// ILegacyWriteCheckService.CheckSchoolGroupNameAsync (the group being edited is not compared with itself). FileLibrary/SaveFile: the form
        /// fields and the first form file, LegacyFileSaveDTOValidator. Training/SaveEvent: LegacyTrainingEventSaveDTOValidator, then
        /// ILegacyWriteCheckService.PrepareTrainingEvent and the safe content written back into the JSON body. Training/RegisterUsers:
        /// LegacyRegisterUsersDTOValidator. CertificationPeriods/UpdateCertificationPeriodsList: LegacyCertificationPeriodSaveDTOValidator. A body that
        /// is not JSON of the expected shape (or not a readable form) is 400 with "The Request Body Is Not Valid.".
        /// Success message: the legacy API answers "Saved Successfully." for a File Library edit (an Id above 0) and for the certification period
        /// update, so target.SuccessMessage is set to ErrorMessages.UpdatedSuccessfully for them and LegacyDioceseTransformer writes it in the answer.
        /// </remarks>
        /// <param name="context">The current request; its body is left readable from the start for the forwarder.</param>
        /// <param name="target">The allowed call (endpoint, legacy diocese and login).</param>
        /// <returns>Success when the call may be forwarded; 400 with field errors; the refusal of ILegacyWriteCheckService.</returns>
        public async Task<ResultArgs> CheckAsync(HttpContext context, LegacyForwardResult target)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(target);
            var result = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };
            string endpoint = target.Endpoint;
            bool isFile = endpoint == LegacyDioceseWriteEndpoints.SaveFile;
            bool isJson = endpoint is LegacyDioceseWriteEndpoints.InsertSchoolGroup or LegacyDioceseWriteEndpoints.UpdateSchoolGroup or LegacyDioceseWriteEndpoints.SaveTrainingEvent or LegacyDioceseWriteEndpoints.RegisterUsers or LegacyDioceseWriteEndpoints.UpdateCertificationPeriods;
            if (!isFile && !isJson)
            {
                return result;
            }

            var request = context.Request;
            var cancellationToken = context.RequestAborted;
            request.EnableBuffering();
            List<ErrorDetail> errors = [];
            JsonObject? json = null;
            LegacySchoolGroupUpdateDTO? schoolGroup = null;
            LegacyTrainingEventSaveDTO? trainingEvent = null;
            try
            {
                if (isFile)
                {
                    var form = request.HasFormContentType ? await request.ReadFormAsync(cancellationToken) : FormCollection.Empty;
                    var file = form.Files.Count > 0 ? form.Files[0] : null;
                    var input = new LegacyFileSaveDTO
                    {
                        Id = form[IdField].ToString(),
                        Title = form[TitleField].ToString(),
                        Description = form[DescriptionField].ToString(),
                        StartDate = form[StartDateField].ToString(),
                        EndDate = form[EndDateField].ToString(),
                        TargetSchools = form[TargetSchoolsField].ToString(),
                        TargetAudience = form[TargetAudienceField].ToString(),
                        IsAvailable = form[IsAvailableField].ToString(),
                        FileCount = form.Files.Count,
                        FileName = file?.FileName,
                        FileLength = file?.Length ?? 0,
                    };
                    errors.AddRange((await fileValidator.ValidateAsync(input, cancellationToken)).Errors.Select(failure => new ErrorDetail(failure.PropertyName, failure.ErrorMessage)));
                    target.SuccessMessage = ConversionHelper.ToInt32(input.Id) > 0 ? ErrorMessages.UpdatedSuccessfully : null;
                }
                else
                {
                    json = await JsonNode.ParseAsync(request.Body, cancellationToken: cancellationToken) as JsonObject;
                    if (json is null)
                    {
                        errors.Add(new ErrorDetail(RequestField, LegacyDioceseMessages.RequestBodyInvalid));
                    }
                    else if (endpoint is LegacyDioceseWriteEndpoints.InsertSchoolGroup or LegacyDioceseWriteEndpoints.UpdateSchoolGroup)
                    {
                        schoolGroup = json.Deserialize<LegacySchoolGroupUpdateDTO>(_json) ?? new LegacySchoolGroupUpdateDTO();
                        var outcome = endpoint == LegacyDioceseWriteEndpoints.UpdateSchoolGroup ? await schoolGroupUpdateValidator.ValidateAsync(schoolGroup, cancellationToken) : await schoolGroupValidator.ValidateAsync(schoolGroup, cancellationToken);
                        errors.AddRange(outcome.Errors.Select(failure => new ErrorDetail(failure.PropertyName, failure.ErrorMessage)));
                    }
                    else if (endpoint == LegacyDioceseWriteEndpoints.SaveTrainingEvent)
                    {
                        trainingEvent = json.Deserialize<LegacyTrainingEventSaveDTO>(_json) ?? new LegacyTrainingEventSaveDTO();
                        errors.AddRange((await trainingEventValidator.ValidateAsync(trainingEvent, cancellationToken)).Errors.Select(failure => new ErrorDetail(failure.PropertyName, failure.ErrorMessage)));
                    }
                    else if (endpoint == LegacyDioceseWriteEndpoints.RegisterUsers)
                    {
                        var registration = json.Deserialize<LegacyRegisterUsersDTO>(_json) ?? new LegacyRegisterUsersDTO();
                        errors.AddRange((await registerUsersValidator.ValidateAsync(registration, cancellationToken)).Errors.Select(failure => new ErrorDetail(failure.PropertyName, failure.ErrorMessage)));
                    }
                    else
                    {
                        var period = json.Deserialize<LegacyCertificationPeriodSaveDTO>(_json) ?? new LegacyCertificationPeriodSaveDTO();
                        errors.AddRange((await certificationValidator.ValidateAsync(period, cancellationToken)).Errors.Select(failure => new ErrorDetail(failure.PropertyName, failure.ErrorMessage)));
                        target.SuccessMessage = ErrorMessages.UpdatedSuccessfully;
                    }
                }
            }
            catch (JsonException)
            {
                errors.Add(new ErrorDetail(RequestField, LegacyDioceseMessages.RequestBodyInvalid));
            }
            catch (InvalidDataException)
            {
                errors.Add(new ErrorDetail(RequestField, LegacyDioceseMessages.RequestBodyInvalid));
            }

            request.Body.Position = 0;
            if (errors.Count > 0)
            {
                return new ResultArgs { StatusCode = ErrorCodes.BadRequest, StatusMessage = ErrorMessages.BadRequest, Errors = errors, TraceId = context.TraceIdentifier };
            }

            if (schoolGroup is not null)
            {
                result = await checks.CheckSchoolGroupNameAsync(schoolGroup, endpoint == LegacyDioceseWriteEndpoints.UpdateSchoolGroup ? schoolGroup.SchoolGroupId : 0, target);
            }
            else if (trainingEvent is not null && json is not null)
            {
                result = checks.PrepareTrainingEvent(trainingEvent);
                if (result.StatusCode == ErrorCodes.Success)
                {
                    string key = json.Select(property => property.Key).FirstOrDefault(name => string.Equals(name, DescriptionProperty, StringComparison.OrdinalIgnoreCase)) ?? DescriptionProperty;
                    json[key] = trainingEvent.Description;
                    byte[] body = Encoding.UTF8.GetBytes(json.ToJsonString());
                    request.Body = new MemoryStream(body);
                    request.ContentLength = body.Length;
                }
            }

            return result;
        }
    }
}
