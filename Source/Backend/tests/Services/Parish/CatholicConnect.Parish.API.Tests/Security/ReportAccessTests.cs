namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the report controllers (member reports, member directory, family and ministry reports): the real FeatureAccessFilter and AuthenticationService run against the
    /// attributes of the real actions. Each report checks its own feature (Read Only is enough), a right on another report is refused, no user is refused.
    /// </summary>
    public class ReportAccessTests
    {
        /// <summary>The actions of both controllers with the feature each checks.</summary>
        public static TheoryData<Type, string, ParishFeature> Actions { get; } = new()
        {
            { typeof(MemberReportController), nameof(MemberReportController.GetBirthdays), ParishFeature.BirthdayReport },
            { typeof(MemberReportController), nameof(MemberReportController.ExportBirthdays), ParishFeature.BirthdayReport },
            { typeof(MemberReportController), nameof(MemberReportController.PrintRegisteredMembers), ParishFeature.MemberStatistics },
            { typeof(MemberReportController), nameof(MemberReportController.GetParishMembers), ParishFeature.ParishMemberReport },
            { typeof(MemberReportController), nameof(MemberReportController.ExportMemberNotes), ParishFeature.MemberNotesReport },
            { typeof(DirectoryReportController), nameof(DirectoryReportController.GetDirectory), ParishFeature.MemberDirectory },
            { typeof(DirectoryReportController), nameof(DirectoryReportController.ExportDirectory), ParishFeature.MemberDirectory },
            { typeof(DirectoryReportController), nameof(DirectoryReportController.GetDirectoryFamily), ParishFeature.MemberDirectory },
            { typeof(ParishReportController), nameof(ParishReportController.GetFamilyStatisticsOptions), ParishFeature.FamilyStatistics },
            { typeof(ParishReportController), nameof(ParishReportController.ExportFamilyStatistics), ParishFeature.FamilyStatistics },
            { typeof(ParishReportController), nameof(ParishReportController.GetMinistryOptions), ParishFeature.Tags },
            { typeof(ParishReportController), nameof(ParishReportController.PrintMinistryMembers), ParishFeature.Tags },
            { typeof(ParishReportController), nameof(ParishReportController.GetMinistries), ParishFeature.ParishMinistryReport },
            { typeof(ParishReportController), nameof(ParishReportController.ExportMinistries), ParishFeature.ParishMinistryReport },
            { typeof(SacramentReportController), nameof(SacramentReportController.GetBaptismReport), ParishFeature.BaptismReport },
            { typeof(SacramentReportController), nameof(SacramentReportController.PrintEucharistReport), ParishFeature.EucharistReport },
            { typeof(SacramentReportController), nameof(SacramentReportController.ExportConfirmationReport), ParishFeature.ConfirmationReport },
            { typeof(SacramentReportController), nameof(SacramentReportController.GetMatrimonyReport), ParishFeature.MatrimonyReport },
            { typeof(SacramentReportController), nameof(SacramentReportController.ExportFuneralReport), ParishFeature.FuneralReport },
            { typeof(MailingLabelController), nameof(MailingLabelController.GetMailingLabels), ParishFeature.MailingLabels },
            { typeof(CustomReportController), nameof(CustomReportController.GetCustomReports), ParishFeature.CustomReports },
            { typeof(CustomReportController), nameof(CustomReportController.RunCustomReport), ParishFeature.CustomReports },
            { typeof(CustomReportController), nameof(CustomReportController.ExportCustomReport), ParishFeature.CustomReports }
        };

        /// <summary>Runs the real feature filter for an action with a user holding one right on one feature.</summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(Type controller, string action, ParishFeature feature, int userId = 7)
        {
            object[] metadata = [.. controller.GetCustomAttributes(true), .. controller.GetMethod(action)!.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = HttpMethods.Get;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)feature, (int)AccessRight.ReadOnly);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 2 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.CheckedFeatureId);
        }

        /// <summary>Read Only on the report's feature runs the action, and that feature is the one checked.</summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The action.</param>
        /// <param name="feature">The feature of the action.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Actions))]
        public async Task ReadOnlyOnTheReport_RunsAndChecksItsFeature(Type controller, string action, ParishFeature feature)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
        }

        /// <summary>A right on another report only is refused: each report has its own right.</summary>
        /// <param name="action">The action.</param>
        /// <param name="other">The feature the user holds instead.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(nameof(MemberReportController.GetBirthdays), ParishFeature.MemberStatistics)]
        [InlineData(nameof(MemberReportController.PrintRegisteredMembers), ParishFeature.BirthdayReport)]
        [InlineData(nameof(MemberReportController.ExportParishMembers), ParishFeature.Members)]
        [InlineData(nameof(MemberReportController.GetMemberNotes), ParishFeature.MemberDirectory)]
        public async Task RightOnAnotherFeatureOnly_Gets403(string action, ParishFeature other)
        {
            var (ran, refusal, _) = await Run(typeof(MemberReportController), action, other);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>A right on another report only is refused for the family and ministry reports too.</summary>
        /// <param name="action">The action.</param>
        /// <param name="other">The feature the user holds instead.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(nameof(ParishReportController.GetFamilyStatistics), ParishFeature.Families)]
        [InlineData(nameof(ParishReportController.GetMinistryMembers), ParishFeature.ParishMinistryReport)]
        [InlineData(nameof(ParishReportController.ExportMinistryMembers), ParishFeature.Associations)]
        [InlineData(nameof(ParishReportController.PrintMinistries), ParishFeature.Tags)]
        public async Task ParishReport_RightOnAnotherFeatureOnly_Gets403(string action, ParishFeature other)
        {
            var (ran, refusal, _) = await Run(typeof(ParishReportController), action, other);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>A right on another register or report only is refused for the sacramental reports too.</summary>
        /// <param name="action">The action.</param>
        /// <param name="other">The feature the user holds instead.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(nameof(SacramentReportController.GetBaptismReport), ParishFeature.Baptism)]
        [InlineData(nameof(SacramentReportController.PrintEucharistReport), ParishFeature.BaptismReport)]
        [InlineData(nameof(SacramentReportController.ExportConfirmationReport), ParishFeature.Confirmation)]
        [InlineData(nameof(SacramentReportController.GetMatrimonyReport), ParishFeature.FuneralReport)]
        [InlineData(nameof(SacramentReportController.PrintFuneralReport), ParishFeature.MatrimonyReport)]
        public async Task SacramentReport_RightOnAnotherFeatureOnly_Gets403(string action, ParishFeature other)
        {
            var (ran, refusal, _) = await Run(typeof(SacramentReportController), action, other);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>A right on a report only does not open the mailing labels.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task MailingLabel_RightOnAReportOnly_Gets403()
        {
            var (ran, refusal, _) = await Run(typeof(MailingLabelController), nameof(MailingLabelController.GetMailingLabels), ParishFeature.MemberDirectory);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>No user is refused.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_Gets401()
        {
            var (ran, refusal, _) = await Run(typeof(DirectoryReportController), nameof(DirectoryReportController.GetDirectory), ParishFeature.MemberDirectory, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }
    }
}
