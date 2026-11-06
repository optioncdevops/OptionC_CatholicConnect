namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="SwaggerDocsInspector"/>: what it reports for controllers and actions that lack Swagger text.
    /// </summary>
    public sealed class SwaggerDocsInspectorTests
    {
        [Fact]
        public void FindMissingDocs_DocumentedController_ReportsNothing()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs([typeof(DocumentedSampleController)]);

            Assert.Empty(problems);
        }

        [Fact]
        public void FindMissingDocs_ControllerWithoutGroupAndTag_ReportsBoth()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs([typeof(BareSampleController)]);

            Assert.Equal(
                [
                    $"{nameof(BareSampleController)}: {SwaggerDocsMessages.MissingGroupName}",
                    $"{nameof(BareSampleController)}: {SwaggerDocsMessages.MissingTagDescription}"
                ],
                problems);
        }

        [Fact]
        public void FindMissingDocs_BlankTagDescription_IsReportedAsMissing()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs([typeof(BlankTagSampleController)]);

            Assert.Equal([$"{nameof(BlankTagSampleController)}: {SwaggerDocsMessages.MissingTagDescription}"], problems);
        }

        [Fact]
        public void FindMissingDocs_UndocumentedActions_ReportsEachMissingSummaryAndDescription()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs([typeof(UndocumentedActionsSampleController)]);

            string controller = nameof(UndocumentedActionsSampleController);
            Assert.Equal(
                [
                    $"{controller}.{nameof(UndocumentedActionsSampleController.NoAttribute)}: {SwaggerDocsMessages.MissingSummary}",
                    $"{controller}.{nameof(UndocumentedActionsSampleController.NoAttribute)}: {SwaggerDocsMessages.MissingDescription}",
                    $"{controller}.{nameof(UndocumentedActionsSampleController.OnlyDescription)}: {SwaggerDocsMessages.MissingSummary}",
                    $"{controller}.{nameof(UndocumentedActionsSampleController.OnlySummary)}: {SwaggerDocsMessages.MissingDescription}"
                ],
                problems);
        }

        [Fact]
        public void FindMissingDocs_ActionsMarkedNonActionOrIgnoreApi_AreNotChecked()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs([typeof(DocumentedSampleController)]);

            Assert.DoesNotContain(problems, problem => problem.Contains(nameof(DocumentedSampleController.Helper), StringComparison.Ordinal));
            Assert.DoesNotContain(problems, problem => problem.Contains(nameof(DocumentedSampleController.Hidden), StringComparison.Ordinal));
        }

        [Fact]
        public void FindMissingDocs_MembersInheritedFromBaseController_AreNotChecked()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs([typeof(BareSampleController)]);

            Assert.DoesNotContain(problems, problem => problem.Contains(nameof(BaseController.AuditSeriLog), StringComparison.Ordinal));
        }

        [Fact]
        public void FindMissingDocs_Assembly_FindsItsConcreteControllers()
        {
            var problems = SwaggerDocsInspector.FindMissingDocs(typeof(BaseController).Assembly);

            Assert.Contains($"{nameof(BaseController)}: {SwaggerDocsMessages.MissingGroupName}", problems);
        }

        [Fact]
        public void FindMissingDocs_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => SwaggerDocsInspector.FindMissingDocs((Assembly)null!));
            Assert.Throws<ArgumentNullException>(() => SwaggerDocsInspector.FindMissingDocs((IEnumerable<Type>)null!));
        }
    }
}
