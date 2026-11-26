namespace CatholicConnect.Parish.API.Tests.Validators.AuditReport
{
    /// <summary>
    /// Tests for AuditReportQueryDTOValidator: the years from 1800 to 2200, the last not before the first, at most 50 years, a known category.
    /// </summary>
    public class AuditReportValidatorTests
    {
        /// <summary>The messages of a query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(AuditReportQueryDTO input)
        {
            return [.. new AuditReportQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The year rules and the category give their catalog messages; 50 years pass, 51 do not.</summary>
        [Fact]
        public void Query_Rules_GiveTheirMessages()
        {
            Assert.Empty(Messages(new AuditReportQueryDTO { FromYear = 2020, ToYear = 2024 }));
            Assert.Empty(Messages(new AuditReportQueryDTO { FromYear = 1975, ToYear = 2024, Category = AuditReportCategory.Matrimonies }));
            Assert.Equal([ParishMessages.AuditReportTooManyYears], Messages(new AuditReportQueryDTO { FromYear = 1974, ToYear = 2024 }));
            Assert.Equal([ParishMessages.AuditReportFromYearInvalid], Messages(new AuditReportQueryDTO { FromYear = 1799, ToYear = 1800 }));
            Assert.Equal([ParishMessages.AuditReportToYearInvalid], Messages(new AuditReportQueryDTO { FromYear = 2200, ToYear = 2201 }));
            Assert.Equal([ParishMessages.AuditReportToYearBeforeFromYear], Messages(new AuditReportQueryDTO { FromYear = 2024, ToYear = 2023 }));
            Assert.Equal([ParishMessages.AuditReportCategoryInvalid], Messages(new AuditReportQueryDTO { FromYear = 2020, ToYear = 2024, Category = (AuditReportCategory)5 }));
            Assert.Equal("To Year Cannot Be Before From Year.", ParishMessages.AuditReportToYearBeforeFromYear);
        }

        /// <summary>The first and the last allowed year pass, one outside each end fails, and a span of 49 years passes while 50 fails.</summary>
        [Fact]
        public void Query_YearBoundsAndSpanEdge_AreExact()
        {
            Assert.Empty(Messages(new AuditReportQueryDTO { FromYear = AuditReportLimits.MinYear, ToYear = AuditReportLimits.MinYear }));
            Assert.Empty(Messages(new AuditReportQueryDTO { FromYear = AuditReportLimits.MaxYear, ToYear = AuditReportLimits.MaxYear }));
            Assert.Equal([ParishMessages.AuditReportFromYearInvalid], Messages(new AuditReportQueryDTO { FromYear = AuditReportLimits.MinYear - 1, ToYear = AuditReportLimits.MinYear }));
            Assert.Equal([ParishMessages.AuditReportToYearInvalid], Messages(new AuditReportQueryDTO { FromYear = 2100, ToYear = AuditReportLimits.MaxYear + 1 }));
            Assert.Empty(Messages(new AuditReportQueryDTO { FromYear = 2000, ToYear = 2000 + AuditReportLimits.MaxYears - 1 }));
            Assert.Equal([ParishMessages.AuditReportTooManyYears], Messages(new AuditReportQueryDTO { FromYear = 2000, ToYear = 2000 + AuditReportLimits.MaxYears }));
        }

        /// <summary>Every defined category passes and a value outside the enumeration is refused.</summary>
        [Fact]
        public void Query_Category_OnlyDefinedValuesPass()
        {
            foreach (var category in Enum.GetValues<AuditReportCategory>())
            {
                Assert.Empty(Messages(new AuditReportQueryDTO { FromYear = 2020, ToYear = 2024, Category = category }));
            }

            Assert.Equal([ParishMessages.AuditReportCategoryInvalid], Messages(new AuditReportQueryDTO { FromYear = 2020, ToYear = 2024, Category = (AuditReportCategory)(-1) }));
        }
    }
}
