namespace CatholicConnect.Diocese.Application.Tests.Services.LegacyDiocese
{
    /// <summary>
    /// Tests for <see cref="LegacyWriteCheckService"/>: the duplicate school group name (409, the edited group excluded, 503 when the legacy list
    /// cannot be read, 500 on an error) and the safe rich text of a training event, with the status code and message of every outcome.
    /// </summary>
    public class LegacyWriteCheckServiceTests
    {
        private readonly FakeLegacyDioceseReader _reader = new();

        private static readonly LegacyForwardResult _target = new() { Endpoint = "SchoolGroup/InsertSchoolGroup", Link = new LegacyDioceseLinkResult { LegacyDioceseId = 6, LegacySiteLoginId = 900 } };

        private LegacyWriteCheckService Service()
        {
            return new LegacyWriteCheckService(_reader, new UserContextData { UserId = 7, DioceseId = 1 }, NullLogger<LegacyWriteCheckService>.Instance);
        }

        private static LegacySchoolGroupSaveDTO Group(string name)
        {
            return new LegacySchoolGroupSaveDTO { Name = name, Schools = ["1"], Members = [] };
        }

        [Fact]
        public async Task CheckSchoolGroupNameAsync_NewName_ReturnsSuccess()
        {
            _reader.Groups = [new LegacySchoolGroupResult { Id = 12, Name = "North Deanery" }];

            var result = await Service().CheckSchoolGroupNameAsync(Group("South Deanery"), 0, _target);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.Success, result.StatusMessage);
            Assert.Same(_target, _reader.LastTarget);
        }

        [Theory]
        [InlineData("North Deanery")]
        [InlineData("  north deanery ")]
        public async Task CheckSchoolGroupNameAsync_NameOfAnotherGroup_ReturnsConflict(string name)
        {
            _reader.Groups = [new LegacySchoolGroupResult { Id = 12, Name = "North Deanery" }];

            var result = await Service().CheckSchoolGroupNameAsync(Group(name), 0, _target);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(LegacyDioceseMessages.SchoolGroupNameExists, result.StatusMessage);
        }

        [Fact]
        public async Task CheckSchoolGroupNameAsync_TheEditedGroupKeepsItsName_ReturnsSuccess()
        {
            _reader.Groups = [new LegacySchoolGroupResult { Id = 12, Name = "North Deanery" }];

            var result = await Service().CheckSchoolGroupNameAsync(Group("North Deanery"), 12, _target);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task CheckSchoolGroupNameAsync_LegacyListFails_Returns503()
        {
            _reader.Groups = null;

            var result = await Service().CheckSchoolGroupNameAsync(Group("North Deanery"), 0, _target);

            Assert.Equal(DioceseErrorCodes.LegacyApiUnavailable, result.StatusCode);
            Assert.Equal(DioceseMessages.LegacyApiUnavailable, result.StatusMessage);
        }

        [Fact]
        public async Task CheckSchoolGroupNameAsync_LegacyApiUnreachable_Returns503()
        {
            _reader.Throws = new HttpRequestException("connection refused");

            var result = await Service().CheckSchoolGroupNameAsync(Group("North Deanery"), 0, _target);

            Assert.Equal(DioceseErrorCodes.LegacyApiUnavailable, result.StatusCode);
            Assert.Equal(DioceseMessages.LegacyApiUnavailable, result.StatusMessage);
        }

        [Fact]
        public async Task CheckSchoolGroupNameAsync_LegacyApiTimesOut_Returns503()
        {
            _reader.Throws = new TaskCanceledException("timeout");

            var result = await Service().CheckSchoolGroupNameAsync(Group("North Deanery"), 0, _target);

            Assert.Equal(DioceseErrorCodes.LegacyApiUnavailable, result.StatusCode);
        }

        [Fact]
        public async Task CheckSchoolGroupNameAsync_Error_ReturnsInternalServerError()
        {
            _reader.Throws = new InvalidOperationException("bad answer");

            var result = await Service().CheckSchoolGroupNameAsync(Group("North Deanery"), 0, _target);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public void PrepareTrainingEvent_UnsafeContent_IsMadeSafe()
        {
            var input = new LegacyTrainingEventSaveDTO { Description = "<p onclick=\"steal()\">Agenda<script>alert(1)</script></p>" };

            var result = Service().PrepareTrainingEvent(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.Success, result.StatusMessage);
            Assert.Equal("<p>Agenda</p>", input.Description);
        }

        [Fact]
        public void PrepareTrainingEvent_SafeContent_IsKept()
        {
            var input = new LegacyTrainingEventSaveDTO { Description = "<p><strong>Agenda</strong></p>" };

            Service().PrepareTrainingEvent(input);

            Assert.Equal("<p><strong>Agenda</strong></p>", input.Description);
        }
    }
}
