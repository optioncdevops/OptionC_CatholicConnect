namespace CatholicConnect.Diocese.API.Tests.Validators.LegacyDiocese
{
    /// <summary>
    /// Tests for <see cref="LegacyCertificationPeriodSaveDTOValidator"/>: a user id above zero, a period id of zero or more, valid years and the
    /// start year not after the end year.
    /// </summary>
    public class LegacyCertificationPeriodSaveDTOValidatorTests
    {
        private static string[] Messages(int periodId, int userId, string? startYear, string? endYear)
        {
            return [.. new LegacyCertificationPeriodSaveDTOValidator().Validate(new LegacyCertificationPeriodSaveDTO { CertificationPageID = periodId, CertificationPageUserID = userId, StartYear = startYear, EndYear = endYear }).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData(0)]
        [InlineData(55)]
        public void Valid_PassesWithoutErrors(int periodId)
        {
            Assert.Empty(Messages(periodId, 900, "2025", "2030"));
            Assert.Empty(Messages(periodId, 900, "2025", "2025"));
        }

        [Fact]
        public void IdRules_Apply()
        {
            Assert.Equal([LegacyDioceseMessages.CertificationUserRequired, LegacyDioceseMessages.CertificationPeriodInvalid], Messages(-1, 0, "2025", "2030"));
        }

        [Theory]
        [InlineData("abc", "2030", LegacyDioceseMessages.CertificationStartYearInvalid)]
        [InlineData("1899", "2030", LegacyDioceseMessages.CertificationStartYearInvalid)]
        [InlineData("2025", "", LegacyDioceseMessages.CertificationEndYearInvalid)]
        [InlineData("2031", "2030", LegacyDioceseMessages.CertificationRangeInvalid)]
        public void YearRules_Apply(string startYear, string endYear, string message)
        {
            Assert.Equal([message], Messages(55, 900, startYear, endYear));
        }
    }
}
