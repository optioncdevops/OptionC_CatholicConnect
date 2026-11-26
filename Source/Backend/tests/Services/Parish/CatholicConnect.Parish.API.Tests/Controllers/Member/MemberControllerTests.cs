namespace CatholicConnect.Parish.API.Tests.Controllers.Member
{
    /// <summary>
    /// Tests for <see cref="MemberController"/>: the class is protected by the token and the Members feature, the archived list and the restore carry the
    /// Archive Users feature on the action, the save and update read the multipart form, each action calls its service method once with the request values
    /// and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class MemberControllerTests
    {
        private readonly FakeMemberService _service = new();

        private MemberController Controller()
        {
            return new MemberController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheMembersFeature()
        {
            Assert.NotNull(typeof(MemberController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Members, typeof(MemberController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void ArchivedActions_CarryTheArchiveUsersFeature()
        {
            Assert.Equal(ParishFeature.ArchivedMembers, Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MemberController), nameof(MemberController.GetArchivedMembers))).Feature);
            Assert.Equal(ParishFeature.ArchivedMembers, Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MemberController), nameof(MemberController.RestoreMember))).Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MemberController), nameof(MemberController.GetMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MemberController), nameof(MemberController.GetMember)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MemberController), nameof(MemberController.GetMemberOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MemberController), nameof(MemberController.GetMemberPhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MemberController), nameof(MemberController.GetArchivedMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MemberController), nameof(MemberController.SaveMember)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MemberController), nameof(MemberController.UpdateMember)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MemberController), nameof(MemberController.ArchiveMember)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MemberController), nameof(MemberController.RestoreMember)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MemberController), nameof(MemberController.DeleteMember)));
        }

        [Theory]
        [InlineData(nameof(MemberController.SaveMember))]
        [InlineData(nameof(MemberController.UpdateMember))]
        public void SaveAndUpdate_ReadTheirBodiesAsForms(string action)
        {
            var parameter = typeof(MemberController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetMembers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new MemberQueryDTO();

            var result = await Controller().GetMembers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMemberService.GetMemberListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetArchivedMembers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new MemberQueryDTO();

            var result = await Controller().GetArchivedMembers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMemberService.GetArchivedListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetMember_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetMember(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public async Task GetMemberOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMemberOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMemberService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetMemberPhoto_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/jpeg" } };

            var result = await Controller().GetMemberPhoto(3);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal(content, file.FileContents);
        }

        [Fact]
        public async Task GetMemberPhoto_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetMemberPhoto(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveMember_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 8 };
            var input = new MemberDTO { FirstName = "Ann" };

            var result = await Controller().SaveMember(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMemberService.AddMemberAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateMember_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new MemberUpdateDTO { Id = 8 };

            var result = await Controller().UpdateMember(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMemberService.UpdateMemberAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ArchiveMember_ServiceAnswersConflict_Returns409WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.MemberIsHead };

            var result = await Controller().ArchiveMember(8);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<ConflictObjectResult>(result).Value);
            Assert.Equal(8, _service.LastArgument);
        }

        [Fact]
        public async Task RestoreMember_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().RestoreMember(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMemberService.RestoreMemberAsync)], _service.Calls);
            Assert.Equal(8, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteMember_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().DeleteMember(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMemberService.DeleteMemberAsync)], _service.Calls);
            Assert.Equal(8, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict, ParishMessages.MemberCodeExists)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity, ParishMessages.FamilyInvalid)]
        public async Task UpdateMember_ServiceRefuses_ReturnsTheStatusWithTheBody(int code, int status, string message)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = message };

            var result = await Controller().UpdateMember(new MemberUpdateDTO { Id = 8 });

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict, ParishMessages.MemberIsHead)]
        public async Task DeleteMember_ServiceRefuses_ReturnsTheStatusWithTheBody(int code, int status, string message)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = message };

            var result = await Controller().DeleteMember(8);

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
            Assert.Equal(8, _service.LastArgument);
        }

        [Fact]
        public async Task RestoreMember_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().RestoreMember(8);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
            Assert.Equal(8, _service.LastArgument);
        }

        [Fact]
        public async Task ArchiveMember_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().ArchiveMember(8);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }
    }
}
