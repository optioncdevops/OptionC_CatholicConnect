namespace CatholicConnect.JobPortal.API.Tests.Controllers.Profile
{
    /// <summary>
    /// Hand-written fake of IProfileService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeProfileService: IProfileService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetMyProfileAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyProfileAsync()
        {
            Calls.Add(nameof(GetMyProfileAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetProfileOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProfileOptionsAsync()
        {
            Calls.Add(nameof(GetProfileOptionsAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records SaveProfileSummaryAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveProfileSummaryAsync(ProfileSummaryDTO input)
        {
            return Record(nameof(SaveProfileSummaryAsync), input);
        }

        /// <summary>Records SaveExperiencesAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveExperiencesAsync(ExperiencesDTO input)
        {
            return Record(nameof(SaveExperiencesAsync), input);
        }

        /// <summary>Records SaveEducationAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveEducationAsync(EducationListDTO input)
        {
            return Record(nameof(SaveEducationAsync), input);
        }

        /// <summary>Records SaveCertificationsAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveCertificationsAsync(CertificationsDTO input)
        {
            return Record(nameof(SaveCertificationsAsync), input);
        }

        /// <summary>Records SaveSkillsAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveSkillsAsync(ProfileSkillsDTO input)
        {
            return Record(nameof(SaveSkillsAsync), input);
        }

        /// <summary>Records SaveLanguagesAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveLanguagesAsync(LanguagesDTO input)
        {
            return Record(nameof(SaveLanguagesAsync), input);
        }

        /// <summary>Records SaveBadgesAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveBadgesAsync(BadgesDTO input)
        {
            return Record(nameof(SaveBadgesAsync), input);
        }

        /// <summary>Records one call with its argument.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        private Task<ResultArgs> Record(string name, object input)
        {
            Calls.Add(name);
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="ProfileController"/>: the class needs a token and a current Job Seeker; every action has its verb and catalog name, calls the service
    /// once with its body and maps the service status to the HTTP answer.
    /// </summary>
    public class ProfileControllerTests
    {
        private readonly FakeProfileService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private ProfileController Controller()
        {
            return new ProfileController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Controller_RequiresATokenAndASeeker()
        {
            Assert.NotNull(typeof(ProfileController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(ProfileController).GetCustomAttribute<SeekerAccessAttribute>());
            Assert.Null(typeof(ProfileController).GetCustomAttribute<PosterAccessAttribute>());
            Assert.DoesNotContain(typeof(ProfileController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(ProfileController.GetMyProfile), ApiActionName.JobPortal.GetMyProfile, "GET")]
        [InlineData(nameof(ProfileController.GetProfileOptions), ApiActionName.JobPortal.GetProfileOptions, "GET")]
        [InlineData(nameof(ProfileController.SaveProfileSummary), ApiActionName.JobPortal.SaveProfileSummary, "PUT")]
        [InlineData(nameof(ProfileController.SaveExperiences), ApiActionName.JobPortal.SaveExperiences, "PUT")]
        [InlineData(nameof(ProfileController.SaveEducation), ApiActionName.JobPortal.SaveEducation, "PUT")]
        [InlineData(nameof(ProfileController.SaveCertifications), ApiActionName.JobPortal.SaveCertifications, "PUT")]
        [InlineData(nameof(ProfileController.SaveSkills), ApiActionName.JobPortal.SaveSkills, "PUT")]
        [InlineData(nameof(ProfileController.SaveLanguages), ApiActionName.JobPortal.SaveLanguages, "PUT")]
        [InlineData(nameof(ProfileController.SaveBadges), ApiActionName.JobPortal.SaveBadges, "PUT")]
        public void Action_HasItsVerbAndCatalogName(string action, string name, string verb)
        {
            var verbs = ActionResults.AttributesOf<HttpMethodAttribute>(typeof(ProfileController), action);

            Assert.Equal(verb, Assert.Single(Assert.Single(verbs).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(ProfileController), action)).Name);
        }

        [Theory]
        [InlineData(nameof(ProfileController.SaveProfileSummary))]
        [InlineData(nameof(ProfileController.SaveExperiences))]
        [InlineData(nameof(ProfileController.SaveBadges))]
        public void SaveAction_LimitsTheRequestSize(string action)
        {
            Assert.Equal(ProfileLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(ProfileController), action))).MaxRequestBodySize);
        }

        [Fact]
        public async Task GetMyProfile_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMyProfile();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProfileService.GetMyProfileAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetProfileOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetProfileOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProfileService.GetProfileOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveSections_ServiceSucceeds_ReturnOkAndPassTheBody()
        {
            var summary = new ProfileSummaryDTO { Headline = "Teacher" };
            var experiences = new ExperiencesDTO();
            var education = new EducationListDTO();
            var certifications = new CertificationsDTO();
            var skills = new ProfileSkillsDTO { SkillIds = [1] };
            var languages = new LanguagesDTO();
            var badges = new BadgesDTO();
            var controller = Controller();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SaveProfileSummary(summary)));
            Assert.Same(summary, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SaveExperiences(experiences)));
            Assert.Same(experiences, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SaveEducation(education)));
            Assert.Same(education, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SaveCertifications(certifications)));
            Assert.Same(certifications, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SaveSkills(skills)));
            Assert.Same(skills, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SaveLanguages(languages)));
            Assert.Same(languages, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SaveBadges(badges)));
            Assert.Same(badges, _service.LastArgument);
            Assert.Equal([nameof(IProfileService.SaveProfileSummaryAsync), nameof(IProfileService.SaveExperiencesAsync), nameof(IProfileService.SaveEducationAsync), nameof(IProfileService.SaveCertificationsAsync), nameof(IProfileService.SaveSkillsAsync), nameof(IProfileService.SaveLanguagesAsync), nameof(IProfileService.SaveBadgesAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveSkills_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.ProfileLookupInvalid };

            var result = await Controller().SaveSkills(new ProfileSkillsDTO());

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }
    }
}
