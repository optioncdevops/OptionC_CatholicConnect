namespace CatholicConnect.Congregation.API.Tests.Validators.Report
{
    /// <summary>
    /// Tests for the validators of the portal report queries (ReportSummaryQueryDTOValidator, ReportAwayQueryDTOValidator, ReportAssignmentEndingQueryDTOValidator): the Diocese
    /// report rules, and no congregation type (moved from the Diocese CongregationReportValidatorTests in RC10).
    /// </summary>
    public class ReportValidatorTests
    {
        [Fact]
        public void Queries_Defaults_AreAccepted()
        {
            Assert.True(new ReportSummaryQueryDTOValidator().Validate(new ReportSummaryQueryDTO()).IsValid);
            Assert.True(new ReportAwayQueryDTOValidator().Validate(new ReportAwayQueryDTO { Status = 2, IsAbroad = true, PresenceId = 5 }).IsValid);
            Assert.True(new ReportAssignmentEndingQueryDTOValidator().Validate(new ReportAssignmentEndingQueryDTO { Days = 90 }).IsValid);
        }

        [Fact]
        public void Queries_ACongregationType_IsRefused()
        {
            Assert.Equal([CongregationMessages.ReportFilterInvalid], new ReportSummaryQueryDTOValidator().Validate(new ReportSummaryQueryDTO { CongregationType = 1 }).Errors.Select(error => error.ErrorMessage));
            Assert.False(new ReportAwayQueryDTOValidator().Validate(new ReportAwayQueryDTO { CongregationType = 2 }).IsValid);
            Assert.False(new ReportAssignmentEndingQueryDTOValidator().Validate(new ReportAssignmentEndingQueryDTO { CongregationType = 1 }).IsValid);
        }

        [Fact]
        public void Queries_KeepTheDioceseFilterRules()
        {
            Assert.False(new ReportAssignmentEndingQueryDTOValidator().Validate(new ReportAssignmentEndingQueryDTO { Days = 0 }).IsValid);
            Assert.False(new ReportAwayQueryDTOValidator().Validate(new ReportAwayQueryDTO { Status = 3 }).IsValid);
            Assert.False(new ReportSummaryQueryDTOValidator().Validate(new ReportSummaryQueryDTO { PresenceId = 0 }).IsValid);
        }

        [Fact]
        public void Queries_PagingRules_AreIncluded()
        {
            Assert.False(new ReportAwayQueryDTOValidator().Validate(new ReportAwayQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
            Assert.False(new ReportSummaryQueryDTOValidator().Validate(new ReportSummaryQueryDTO { SortBy = "name; DROP TABLE x" }).IsValid);
            Assert.Equal([CongregationMessages.ReportDaysOutOfRange], new ReportAssignmentEndingQueryDTOValidator().Validate(new ReportAssignmentEndingQueryDTO { Days = 366 }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Validators_EachReportQueryGetsItsValidator()
        {
            var services = new ServiceCollection();
            FluentValidation.ServiceCollectionExtensions.AddValidatorsFromAssembly(services, typeof(ReportController).Assembly);
            var provider = services.BuildServiceProvider();

            Assert.IsType<ReportSummaryQueryDTOValidator>(provider.GetService(typeof(FluentValidation.IValidator<ReportSummaryQueryDTO>)));
            Assert.IsType<ReportAwayQueryDTOValidator>(provider.GetService(typeof(FluentValidation.IValidator<ReportAwayQueryDTO>)));
            Assert.IsType<ReportAssignmentEndingQueryDTOValidator>(provider.GetService(typeof(FluentValidation.IValidator<ReportAssignmentEndingQueryDTO>)));
        }
    }
}
