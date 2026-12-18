namespace CatholicConnect.Diocese.API.Tests.Legacy
{
    /// <summary>
    /// Tests for <see cref="LegacyWriteGuard"/>: the body of each legacy write endpoint is checked by its validator (400 with field errors), the
    /// school group name by ILegacyWriteCheckService (the edited group excluded), the training content is written back made safe, the body stays
    /// readable for the forwarder, and any other endpoint passes untouched.
    /// </summary>
    public class LegacyWriteGuardTests
    {
        private readonly FakeLegacyWriteCheckService _checks = new();

        private LegacyWriteGuard Guard()
        {
            return new LegacyWriteGuard(new LegacySchoolGroupSaveDTOValidator(), new LegacySchoolGroupUpdateDTOValidator(), new LegacyFileSaveDTOValidator(), new LegacyTrainingEventSaveDTOValidator(), new LegacyRegisterUsersDTOValidator(), new LegacyCertificationPeriodSaveDTOValidator(), _checks);
        }

        private static LegacyForwardResult Target(string endpoint)
        {
            return new LegacyForwardResult { Endpoint = endpoint, LegacyPath = "/api/v1/" + endpoint, Link = new LegacyDioceseLinkResult { LegacyDioceseId = 6, LegacySiteLoginId = 900 } };
        }

        private static DefaultHttpContext Json(string body)
        {
            var context = new DefaultHttpContext();
            context.Request.Method = HttpMethods.Post;
            context.Request.ContentType = "application/json";
            byte[] bytes = Encoding.UTF8.GetBytes(body);
            context.Request.Body = new MemoryStream(bytes);
            context.Request.ContentLength = bytes.Length;
            return context;
        }

        private static async Task<string> BodyAsync(HttpContext context)
        {
            return await new StreamReader(context.Request.Body).ReadToEndAsync();
        }

        private static async Task<DefaultHttpContext> MultipartAsync(Dictionary<string, string> fields, string? fileName, int fileBytes)
        {
            using var content = new MultipartFormDataContent();
            foreach (var field in fields)
            {
                content.Add(new StringContent(field.Value), field.Key);
            }

            if (fileName is not null)
            {
                content.Add(new ByteArrayContent(new byte[fileBytes]), "file", fileName);
            }

            var stream = new MemoryStream();
            await content.CopyToAsync(stream);
            stream.Position = 0;
            var context = new DefaultHttpContext();
            context.Request.Method = HttpMethods.Post;
            context.Request.ContentType = content.Headers.ContentType!.ToString();
            context.Request.Body = stream;
            context.Request.ContentLength = stream.Length;
            return context;
        }

        private static Dictionary<string, string> FileFields()
        {
            return new Dictionary<string, string>
            {
                ["Id"] = "0",
                ["Title"] = "Agenda",
                ["Description"] = string.Empty,
                ["StartDate"] = "2027-01-04T00:00:00",
                ["EndDate"] = "2027-01-31T00:00:00",
                ["TargetSchools"] = "1",
                ["TargetAudience"] = "2",
                ["IsAvailable"] = "true",
            };
        }

        [Fact]
        public async Task CheckAsync_AnotherEndpoint_PassesWithoutReadingTheBody()
        {
            var context = Json("{not json");

            var result = await Guard().CheckAsync(context, Target("Training/UpdateEventAttendance"));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("{not json", await BodyAsync(context));
        }

        [Fact]
        public async Task CheckAsync_ValidSchoolGroupInsert_ChecksTheNameAndKeepsTheBody()
        {
            const string body = "{\"schoolGroupId\":0,\"name\":\"North Deanery\",\"schools\":[\"11\",\"12\"],\"members\":[]}";
            var context = Json(body);

            var result = await Guard().CheckAsync(context, Target(LegacyDioceseWriteEndpoints.InsertSchoolGroup));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(0, _checks.LastSchoolGroupId);
            Assert.Equal("North Deanery", _checks.LastName);
            Assert.Equal(body, await BodyAsync(context));
        }

        [Fact]
        public async Task CheckAsync_SchoolGroupUpdate_ExcludesTheEditedGroup()
        {
            var context = Json("{\"schoolGroupId\":12,\"name\":\"North Deanery\",\"schools\":[\"11\"],\"members\":[\"900\"]}");

            await Guard().CheckAsync(context, Target(LegacyDioceseWriteEndpoints.UpdateSchoolGroup));

            Assert.Equal(12, _checks.LastSchoolGroupId);
        }

        [Fact]
        public async Task CheckAsync_DuplicateSchoolGroupName_ReturnsTheRefusalOfTheCheck()
        {
            _checks.NameAnswer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = LegacyDioceseMessages.SchoolGroupNameExists };

            var result = await Guard().CheckAsync(Json("{\"name\":\"North Deanery\",\"schools\":[\"11\"]}"), Target(LegacyDioceseWriteEndpoints.InsertSchoolGroup));

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(LegacyDioceseMessages.SchoolGroupNameExists, result.StatusMessage);
        }

        [Fact]
        public async Task CheckAsync_InvalidSchoolGroup_Returns400WithFieldErrorsAndSkipsTheCheck()
        {
            var context = Json("{\"schoolGroupId\":0,\"name\":\"\",\"schools\":[]}");

            var result = await Guard().CheckAsync(context, Target(LegacyDioceseWriteEndpoints.InsertSchoolGroup));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
            Assert.Contains(result.Errors, error => error.Field == "Name" && error.Message == LegacyDioceseMessages.SchoolGroupNameRequired);
            Assert.Contains(result.Errors, error => error.Field == "Schools" && error.Message == LegacyDioceseMessages.SchoolGroupSchoolsRequired);
            Assert.Null(_checks.LastName);
        }

        [Fact]
        public async Task CheckAsync_UpdateWithoutGroupId_Returns400()
        {
            var result = await Guard().CheckAsync(Json("{\"schoolGroupId\":0,\"name\":\"North\",\"schools\":[\"11\"]}"), Target(LegacyDioceseWriteEndpoints.UpdateSchoolGroup));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Contains(result.Errors, error => error.Message == LegacyDioceseMessages.SchoolGroupIdRequired);
        }

        [Theory]
        [InlineData("{not json")]
        [InlineData("[1,2]")]
        [InlineData("{\"name\":\"North\",\"schools\":[11]}")]
        [InlineData("")]
        public async Task CheckAsync_BodyOfAnotherShape_Returns400(string body)
        {
            var result = await Guard().CheckAsync(Json(body), Target(LegacyDioceseWriteEndpoints.InsertSchoolGroup));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Contains(result.Errors, error => error.Message == LegacyDioceseMessages.RequestBodyInvalid);
        }

        [Fact]
        public async Task CheckAsync_TrainingEvent_WritesThePreparedContentBack()
        {
            const string body = "{\"eventId\":0,\"title\":\"Day\",\"Description\":\"<p>Agenda</p>\",\"capacity\":40,\"categoryId\":3,\"registrationStartDate\":\"2027-01-10\",\"registrationEndDate\":\"2027-01-31\","
                + "\"sessions\":[{\"id\":0,\"instructor\":\"Sister Mary\",\"location\":\"Hall A\",\"startDateTime\":\"2027-02-01T09:00:00\",\"endDateTime\":\"2027-02-01T11:00:00\",\"creditHours\":\"2\"}]}";
            var context = Json(body);

            var result = await Guard().CheckAsync(context, Target(LegacyDioceseWriteEndpoints.SaveTrainingEvent));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var sent = JsonNode.Parse(await BodyAsync(context))!.AsObject();
            Assert.Equal(FakeLegacyWriteCheckService.SafeMark + "<p>Agenda</p>", sent["Description"]!.GetValue<string>());
            Assert.False(sent.ContainsKey("description"));
            Assert.Equal(3, sent["categoryId"]!.GetValue<int>());
            Assert.Equal(context.Request.Body.Length, context.Request.ContentLength);
        }

        [Fact]
        public async Task CheckAsync_TrainingEventWithOverlappingSessions_Returns400()
        {
            const string body = "{\"title\":\"Day\",\"description\":\"<p>Agenda</p>\",\"capacity\":40,\"registrationStartDate\":\"2027-01-10\",\"registrationEndDate\":\"2027-01-31\",\"sessions\":["
                + "{\"instructor\":\"A\",\"location\":\"B\",\"startDateTime\":\"2027-02-01T09:00:00\",\"endDateTime\":\"2027-02-01T11:00:00\",\"creditHours\":\"2\"},"
                + "{\"instructor\":\"A\",\"location\":\"B\",\"startDateTime\":\"2027-02-01T10:00:00\",\"endDateTime\":\"2027-02-01T12:00:00\",\"creditHours\":\"2\"}]}";

            var result = await Guard().CheckAsync(Json(body), Target(LegacyDioceseWriteEndpoints.SaveTrainingEvent));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Contains(result.Errors, error => error.Message == LegacyDioceseMessages.TrainingSessionsOverlap);
        }

        [Fact]
        public async Task CheckAsync_RegisterUsers_IsValidated()
        {
            Assert.Equal(ErrorCodes.Success, (await Guard().CheckAsync(Json("{\"eventId\":15,\"usersList\":\"12,34\"}"), Target(LegacyDioceseWriteEndpoints.RegisterUsers))).StatusCode);

            var refused = await Guard().CheckAsync(Json("{\"eventId\":15,\"usersList\":\"12,x\"}"), Target(LegacyDioceseWriteEndpoints.RegisterUsers));
            Assert.Equal(ErrorCodes.BadRequest, refused.StatusCode);
            Assert.Contains(refused.Errors, error => error.Message == LegacyDioceseMessages.TrainingUsersInvalid);
        }

        [Fact]
        public async Task CheckAsync_CertificationPeriod_IsValidated()
        {
            var refused = await Guard().CheckAsync(Json("{\"certificationPageID\":5,\"certificationPageUserID\":900,\"startYear\":\"2031\",\"endYear\":\"2030\"}"), Target(LegacyDioceseWriteEndpoints.UpdateCertificationPeriods));

            Assert.Equal(ErrorCodes.BadRequest, refused.StatusCode);
            Assert.Contains(refused.Errors, error => error.Message == LegacyDioceseMessages.CertificationRangeInvalid);
        }

        [Fact]
        public async Task CheckAsync_ValidFileUpload_PassesAndLeavesTheBodyReadable()
        {
            var context = await MultipartAsync(FileFields(), "Agenda_1a2b3c4d.pdf", 100);
            long length = context.Request.Body.Length;

            var result = await Guard().CheckAsync(context, Target(LegacyDioceseWriteEndpoints.SaveFile));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(0, context.Request.Body.Position);
            Assert.Equal(length, context.Request.Body.Length);
        }

        [Fact]
        public async Task CheckAsync_FileAdd_KeepsTheLegacySuccessMessageMapping()
        {
            var target = Target(LegacyDioceseWriteEndpoints.SaveFile);

            await Guard().CheckAsync(await MultipartAsync(FileFields(), "Agenda_1a2b3c4d.pdf", 100), target);

            Assert.Null(target.SuccessMessage);
        }

        [Fact]
        public async Task CheckAsync_FileEdit_AnswersUpdatedSuccessfully()
        {
            var fields = FileFields();
            fields["Id"] = "7";
            var target = Target(LegacyDioceseWriteEndpoints.SaveFile);

            await Guard().CheckAsync(await MultipartAsync(fields, "Agenda_1a2b3c4d.pdf", 100), target);

            Assert.Equal(ErrorMessages.UpdatedSuccessfully, target.SuccessMessage);
        }

        [Fact]
        public async Task CheckAsync_CertificationPeriodUpdate_AnswersUpdatedSuccessfully()
        {
            var target = Target(LegacyDioceseWriteEndpoints.UpdateCertificationPeriods);

            await Guard().CheckAsync(Json("{\"certificationPageID\":5,\"certificationPageUserID\":900,\"startYear\":\"2029\",\"endYear\":\"2030\"}"), target);

            Assert.Equal(ErrorMessages.UpdatedSuccessfully, target.SuccessMessage);
        }

        [Fact]
        public async Task CheckAsync_SchoolGroupInsert_LeavesNoSuccessOverride()
        {
            var target = Target(LegacyDioceseWriteEndpoints.InsertSchoolGroup);

            await Guard().CheckAsync(Json("{\"schoolGroupId\":0,\"name\":\"North Deanery\",\"schools\":[\"11\"],\"members\":[]}"), target);

            Assert.Null(target.SuccessMessage);
        }

        [Fact]
        public async Task CheckAsync_FileUploadOfAType_NotAllowed_Returns400()
        {
            var fields = FileFields();
            fields["TargetSchools"] = string.Empty;

            var result = await Guard().CheckAsync(await MultipartAsync(fields, "run.exe", 100), Target(LegacyDioceseWriteEndpoints.SaveFile));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Contains(result.Errors, error => error.Field == "FileName" && error.Message == LegacyDioceseMessages.FileTypeNotAllowed);
            Assert.Contains(result.Errors, error => error.Message == LegacyDioceseMessages.FileTargetSchoolsRequired);
        }

        [Fact]
        public async Task CheckAsync_FileAddWithoutFile_Returns400()
        {
            var result = await Guard().CheckAsync(await MultipartAsync(FileFields(), null, 0), Target(LegacyDioceseWriteEndpoints.SaveFile));

            Assert.Contains(result.Errors, error => error.Message == LegacyDioceseMessages.FileRequired);
        }
    }
}
