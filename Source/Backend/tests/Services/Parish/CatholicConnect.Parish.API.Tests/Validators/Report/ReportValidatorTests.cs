namespace CatholicConnect.Parish.API.Tests.Validators.Report
{
    /// <summary>
    /// Tests for ReportRangeQueryDTOValidator, ParishMemberReportQueryDTOValidator, DirectoryQueryDTOValidator, FamilyStatisticsQueryDTOValidator,
    /// MinistryMemberReportQueryDTOValidator and MinistryReportQueryDTOValidator: the required range, the order of the days, the optional ranges and codes of the
    /// parish member report, the directory type, the year and church of the family statistics, the ministry kind and ministry, and the shared paging rules.
    /// </summary>
    public class ReportValidatorTests
    {
        /// <summary>The messages of a range query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(ReportRangeQueryDTO input)
        {
            return [.. new ReportRangeQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a parish member query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(ParishMemberReportQueryDTO input)
        {
            return [.. new ParishMemberReportQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a mailing label query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(MailingLabelQueryDTO input)
        {
            return [.. new MailingLabelQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a directory query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(DirectoryQueryDTO input)
        {
            return [.. new DirectoryQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a family statistics query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(FamilyStatisticsQueryDTO input)
        {
            return [.. new FamilyStatisticsQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a ministry members query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(MinistryMemberReportQueryDTO input)
        {
            return [.. new MinistryMemberReportQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a parish ministries query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(MinistryReportQueryDTO input)
        {
            return [.. new MinistryReportQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A range query needs both days, the last not before the first; one day is allowed.</summary>
        [Fact]
        public void Range_Rules_GiveTheirMessages()
        {
            var day = new DateTime(2026, 11, 15);

            Assert.Empty(Messages(new ReportRangeQueryDTO { FromDate = day, ToDate = day }));
            Assert.Empty(Messages(new ReportRangeQueryDTO { FromDate = day, ToDate = day.AddYears(2) }));
            Assert.Equal([ParishMessages.ReportFromDateRequired, ParishMessages.ReportToDateRequired], Messages(new ReportRangeQueryDTO()));
            Assert.Equal([ParishMessages.DateToBeforeDateFrom], Messages(new ReportRangeQueryDTO { FromDate = day, ToDate = day.AddDays(-1) }));
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new ReportRangeQueryDTO { FromDate = day, ToDate = day, PageSize = 101 }));
            Assert.Equal("Date From Is Required.", ParishMessages.ReportFromDateRequired);
        }

        /// <summary>The days are compared, not the times: the same day with an earlier time of day is a valid range.</summary>
        [Fact]
        public void Range_SameDayEarlierTime_IsValid()
        {
            var day = new DateTime(2026, 11, 15);

            Assert.Empty(Messages(new ReportRangeQueryDTO { FromDate = day.AddHours(18), ToDate = day.AddHours(2) }));
            Assert.Empty(Messages(new ParishMemberReportQueryDTO { FromDate = day.AddHours(18), ToDate = day.AddHours(2), BirthFromDate = day.AddHours(9), BirthToDate = day }));
            Assert.Equal([ParishMessages.DateToBeforeDateFrom], Messages(new ReportRangeQueryDTO { FromDate = day.AddHours(18), ToDate = day.AddDays(-1).AddHours(23) }));
        }

        /// <summary>The parish member query: every filter optional; the order of each range, the gender 0 or 1 and the marital status 1 or 2.</summary>
        [Fact]
        public void ParishMember_Rules_GiveTheirMessages()
        {
            var day = new DateTime(2026, 11, 15);

            Assert.Empty(Messages(new ParishMemberReportQueryDTO()));
            Assert.Empty(Messages(new ParishMemberReportQueryDTO { FromDate = day, BirthToDate = day, Gender = 0, MaritalStatus = 2 }));
            Assert.Equal([ParishMessages.DateToBeforeDateFrom], Messages(new ParishMemberReportQueryDTO { FromDate = day, ToDate = day.AddDays(-1) }));
            Assert.Equal([ParishMessages.ReportBirthToBeforeBirthFrom], Messages(new ParishMemberReportQueryDTO { BirthFromDate = day, BirthToDate = day.AddDays(-1) }));
            Assert.Equal([ParishMessages.ReportGenderInvalid], Messages(new ParishMemberReportQueryDTO { Gender = 2 }));
            Assert.Equal([ParishMessages.ReportMaritalStatusInvalid], Messages(new ParishMemberReportQueryDTO { MaritalStatus = 0 }));
            Assert.Equal([ParishMessages.ReportMaritalStatusInvalid], Messages(new ParishMemberReportQueryDTO { MaritalStatus = 3 }));
        }

        /// <summary>The directory query needs a known type.</summary>
        [Fact]
        public void Directory_Rules_GiveTheirMessages()
        {
            Assert.Empty(Messages(new DirectoryQueryDTO()));
            Assert.Empty(Messages(new DirectoryQueryDTO { Type = DirectoryType.Families }));
            Assert.Equal([ParishMessages.DirectoryTypeInvalid], Messages(new DirectoryQueryDTO { Type = (DirectoryType)7 }));
            Assert.Equal([ParishMessages.DirectoryTypeInvalid], Messages(new DirectoryQueryDTO { Type = 0 }));
        }

        /// <summary>The family statistics query: the year 1800 to 2200, the church an identifier when given.</summary>
        [Fact]
        public void FamilyStatistics_Rules_GiveTheirMessages()
        {
            Assert.Empty(Messages(new FamilyStatisticsQueryDTO { Year = 2025 }));
            Assert.Empty(Messages(new FamilyStatisticsQueryDTO { Year = 1800, ChurchId = 4 }));
            Assert.Empty(Messages(new FamilyStatisticsQueryDTO { Year = 2200 }));
            Assert.Equal([ParishMessages.ReportYearInvalid], Messages(new FamilyStatisticsQueryDTO()));
            Assert.Equal([ParishMessages.ReportYearInvalid], Messages(new FamilyStatisticsQueryDTO { Year = 1799 }));
            Assert.Equal([ParishMessages.ReportYearInvalid], Messages(new FamilyStatisticsQueryDTO { Year = 2201 }));
            Assert.Equal([ParishMessages.ReportChurchInvalid], Messages(new FamilyStatisticsQueryDTO { Year = 2025, ChurchId = 0 }));
            Assert.Equal("Year Must Be Between 1800 And 2200.", ParishMessages.ReportYearInvalid);
        }

        /// <summary>The ministry members query: a known kind, the ministry an identifier when given, the paging rules.</summary>
        [Fact]
        public void MinistryMembers_Rules_GiveTheirMessages()
        {
            Assert.Empty(Messages(new MinistryMemberReportQueryDTO()));
            Assert.Empty(Messages(new MinistryMemberReportQueryDTO { Kind = MinistryKind.Community, MinistryId = 5 }));
            Assert.Equal([ParishMessages.ReportMinistryKindInvalid], Messages(new MinistryMemberReportQueryDTO { Kind = (MinistryKind)3 }));
            Assert.Equal([ParishMessages.ReportMinistryInvalid], Messages(new MinistryMemberReportQueryDTO { MinistryId = 0 }));
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new MinistryMemberReportQueryDTO { PageSize = 101 }));
        }

        /// <summary>The parish ministries query: any kind or none, the paging rules.</summary>
        [Fact]
        public void Ministries_Rules_GiveTheirMessages()
        {
            Assert.Empty(Messages(new MinistryReportQueryDTO()));
            Assert.Empty(Messages(new MinistryReportQueryDTO { Kind = MinistryKind.Council }));
            Assert.Equal([ParishMessages.ReportMinistryKindInvalid], Messages(new MinistryReportQueryDTO { Kind = (MinistryKind)5 }));
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new MinistryReportQueryDTO { PageSize = 0 }));
        }

        /// <summary>The mailing labels: every target takes the person formats, the families and the members also the family formats; an unknown target or format
        /// is refused.</summary>
        /// <param name="target">The target.</param>
        /// <param name="format">The format.</param>
        /// <param name="valid">Whether the pair is accepted.</param>
        [Theory]
        [InlineData(MailingLabelTarget.Families, MailingLabelFormat.FamilyWithAddress, true)]
        [InlineData(MailingLabelTarget.Families, MailingLabelFormat.NameOnly, true)]
        [InlineData(MailingLabelTarget.Members, MailingLabelFormat.FamilyName, true)]
        [InlineData(MailingLabelTarget.Members, MailingLabelFormat.NameWithAddress, true)]
        [InlineData(MailingLabelTarget.Staff, MailingLabelFormat.NameWithAddress, true)]
        [InlineData(MailingLabelTarget.Clergy, MailingLabelFormat.NameOnly, true)]
        [InlineData(MailingLabelTarget.ReligiousWomen, MailingLabelFormat.NameWithAddress, true)]
        [InlineData(MailingLabelTarget.Staff, MailingLabelFormat.FamilyWithAddress, false)]
        [InlineData(MailingLabelTarget.Clergy, MailingLabelFormat.FamilyOnly, false)]
        [InlineData(MailingLabelTarget.ReligiousMen, MailingLabelFormat.FamilyName, false)]
        public void MailingLabel_FormatsByTarget(MailingLabelTarget target, MailingLabelFormat format, bool valid)
        {
            string[] expected = valid ? [] : [ParishMessages.MailingLabelFormatNotForTarget];

            string[] messages = Messages(new MailingLabelQueryDTO { Target = target, Format = format });

            Assert.Equal(expected, messages);
        }

        /// <summary>The custom report forms: the type, the name, the description, the columns (one to 60, each once) and the identifier.</summary>
        [Fact]
        public void CustomReport_FormRules()
        {
            var add = new CustomReportDTOValidator();
            Assert.True(add.Validate(new CustomReportDTO { Name = "Members", ColumnIds = [12, 10] }).IsValid);
            Assert.Equal([ParishMessages.CustomReportTypeInvalid], add.Validate(new CustomReportDTO { ReportType = (CustomReportType)4, Name = "X", ColumnIds = [1] }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CustomReportNameRequired], add.Validate(new CustomReportDTO { Name = " ", ColumnIds = [1] }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CustomReportNameTooLong], add.Validate(new CustomReportDTO { Name = new string('a', 51), ColumnIds = [1] }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CustomReportNameSpaces], add.Validate(new CustomReportDTO { Name = " Members", ColumnIds = [1] }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CustomReportNameSpaces], add.Validate(new CustomReportDTO { Name = "Members ", ColumnIds = [1] }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CustomReportDescriptionTooLong], add.Validate(new CustomReportDTO { Name = "X", Description = new string('a', 501), ColumnIds = [1] }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CustomReportColumnsRequired], add.Validate(new CustomReportDTO { Name = "X" }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CustomReportColumnsTooMany], add.Validate(new CustomReportDTO { Name = "X", ColumnIds = [.. Enumerable.Range(1, 61)] }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CustomReportColumnRepeated], add.Validate(new CustomReportDTO { Name = "X", ColumnIds = [3, 3] }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CustomReportColumnRepeated], add.Validate(new CustomReportDTO { Name = "X", ColumnIds = [0] }).Errors.Select(error => error.ErrorMessage));

            var update = new CustomReportUpdateDTOValidator();
            Assert.True(update.Validate(new CustomReportUpdateDTO { Id = 5, Name = "X", ColumnIds = [1] }).IsValid);
            Assert.Equal([ParishMessages.CustomReportInvalid], update.Validate(new CustomReportUpdateDTO { Name = "X", ColumnIds = [1] }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CustomReportNameSpaces], update.Validate(new CustomReportUpdateDTO { Id = 5, Name = "X ", ColumnIds = [1] }).Errors.Select(error => error.ErrorMessage));

            var preview = new CustomReportPreviewQueryDTOValidator();
            Assert.True(preview.Validate(new CustomReportPreviewQueryDTO { ColumnIds = [1] }).IsValid);
            Assert.Equal([ParishMessages.CustomReportColumnsRequired], preview.Validate(new CustomReportPreviewQueryDTO()).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ValidationMessages.PageSizeInvalid], preview.Validate(new CustomReportPreviewQueryDTO { ColumnIds = [1], PageSize = 0 }).Errors.Select(error => error.ErrorMessage));

            Assert.Equal([ParishMessages.CustomReportInvalid], new CustomReportRunQueryDTOValidator().Validate(new CustomReportRunQueryDTO()).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ValidationMessages.PageSizeInvalid], new CustomReportListQueryDTOValidator().Validate(new CustomReportListQueryDTO { PageSize = 0 }).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>An unknown target or format is refused with its message.</summary>
        [Fact]
        public void MailingLabel_UnknownValues_AreRefused()
        {
            Assert.Equal([ParishMessages.MailingLabelTargetInvalid], Messages(new MailingLabelQueryDTO { Target = (MailingLabelTarget)7, Format = MailingLabelFormat.NameOnly }));
            Assert.Contains(ParishMessages.MailingLabelFormatInvalid, Messages(new MailingLabelQueryDTO { Format = (MailingLabelFormat)9 }));
            Assert.Equal("The Selected Label Format Is Only Available For Families And Members.", ParishMessages.MailingLabelFormatNotForTarget);
        }
    }
}
