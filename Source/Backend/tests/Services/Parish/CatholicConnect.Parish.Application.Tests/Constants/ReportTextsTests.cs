namespace CatholicConnect.Parish.Application.Tests.Constants
{
    /// <summary>
    /// Tests for <see cref="ReportTexts"/>: the range, search, choice and footer lines, the words of the coded values, the title lines of an export and the
    /// directory titles.
    /// </summary>
    public class ReportTextsTests
    {
        /// <summary>The five sacramental report titles and their range labels.</summary>
        [Fact]
        public void SacramentReportTexts_NameTheReportsAndTheirDates()
        {
            string[] titles = [ReportTexts.BaptismReportTitle, ReportTexts.EucharistReportTitle, ReportTexts.ConfirmationReportTitle, ReportTexts.MatrimonyReportTitle, ReportTexts.FuneralReportTitle];

            Assert.Equal(["Baptism Report", "Holy Eucharist Report", "Confirmation Report", "Matrimony Report", "Bereavement And Funeral Report"], titles);
            Assert.Equal("Marriage Date From 01/11/2026 To 30/11/2026", ReportTexts.RangeLine(ReportTexts.MarriageDateHeader, new DateTime(2026, 11, 1), new DateTime(2026, 11, 30)));
            Assert.Equal("Date Of Death To 30/11/2026", ReportTexts.RangeLine(ReportTexts.DateOfDeathHeader, null, new DateTime(2026, 11, 30)));
        }

        /// <summary>The custom report types have their words, the lines name the type and the description, the value kinds map to the Excel kinds.</summary>
        [Fact]
        public void CustomReportTexts_NameTheTypeAndKinds()
        {
            string[] words = [.. new[] { CustomReportType.Member, CustomReportType.Staff, CustomReportType.Family, CustomReportType.ReligiousMen, CustomReportType.ReligiousWomen }.Select(ReportTexts.CustomReportTypeText)];

            Assert.Equal(["Member", "Staff", "Family", "Religious Orders Men", "Religious Orders Women"], words);
            Assert.Throws<ArgumentOutOfRangeException>(() => ReportTexts.CustomReportTypeText((CustomReportType)4));
            Assert.Equal(["Report Type: Family", "The families"], ReportTexts.CustomReportLines(CustomReportType.Family, " The families "));
            Assert.Equal(["Report Type: Staff"], ReportTexts.CustomReportLines(CustomReportType.Staff, null));
            Assert.Equal(ExcelListValueKind.Date, ReportTexts.CustomReportValueKind(1));
            Assert.Equal(ExcelListValueKind.Number, ReportTexts.CustomReportValueKind(2));
            Assert.Equal(ExcelListValueKind.Text, ReportTexts.CustomReportValueKind(0));
        }

        /// <summary>A range line names the days given; none gives no line.</summary>
        [Fact]
        public void RangeLine_NamesTheDaysGiven()
        {
            Assert.Equal("Date From 01/11/2026 To 30/11/2026", ReportTexts.RangeLine("Date", new DateTime(2026, 11, 1), new DateTime(2026, 11, 30)));
            Assert.Equal("Date From 01/11/2026", ReportTexts.RangeLine("Date", new DateTime(2026, 11, 1), null));
            Assert.Equal("Date To 30/11/2026", ReportTexts.RangeLine("Date", null, new DateTime(2026, 11, 30)));
            Assert.Null(ReportTexts.RangeLine("Date", null, null));
        }

        /// <summary>The search line trims the text; a blank search gives no line.</summary>
        [Fact]
        public void SearchLine_TrimsOrSkips()
        {
            Assert.Equal("Search: Doe", ReportTexts.SearchLine("  Doe "));
            Assert.Null(ReportTexts.SearchLine(" "));
            Assert.Null(ReportTexts.SearchLine(null));
        }

        /// <summary>The footer names the time in UTC and the caller when known.</summary>
        [Fact]
        public void FooterLine_NamesTheTimeAndTheCaller()
        {
            var time = new DateTime(2026, 11, 15, 10, 30, 0, DateTimeKind.Utc);

            Assert.Equal("Printed On 15/11/2026 10:30 AM (UTC) By Jane Doe", ReportTexts.FooterLine(time, "Jane Doe"));
            Assert.Equal("Printed On 15/11/2026 10:30 AM (UTC)", ReportTexts.FooterLine(time, null));
        }

        /// <summary>The coded values have their words; an unknown or missing value has none.</summary>
        [Fact]
        public void CodedValues_HaveTheirWords()
        {
            Assert.Equal("Male", ReportTexts.GenderText(0));
            Assert.Equal("Female", ReportTexts.GenderText(1));
            Assert.Null(ReportTexts.GenderText(2));
            Assert.Null(ReportTexts.GenderText(null));
            Assert.Equal("Single", ReportTexts.MaritalStatusText(1));
            Assert.Equal("Married", ReportTexts.MaritalStatusText(2));
            Assert.Null(ReportTexts.MaritalStatusText(0));
            Assert.Equal("Gender: All", ReportTexts.ChoiceLine("Gender", null));
            Assert.Equal("Gender: Male", ReportTexts.ChoiceLine("Gender", ReportTexts.GenderText(0)));
        }

        /// <summary>The title lines hold the parish, its address without the empty parts, the diocese, the title and the filters.</summary>
        [Fact]
        public void TitleLines_HoldTheLetterheadTitleAndFilters()
        {
            var header = new ReportHeaderResult { ParishName = "Saint Mary", AddressLine1 = "1 Main Street", City = "Springfield", StateName = "Illinois", ZipCode = "12345", CountryName = "United States", DioceseName = "Diocese Of Springfield" };

            var lines = ReportTexts.TitleLines(header, "Birthday Report", ["Search: Doe", null]);

            Assert.Equal(["Saint Mary", "1 Main Street, Springfield, Illinois, 12345, United States", "Diocese Of Springfield", "Birthday Report", "Search: Doe", null], lines);
        }

        /// <summary>Every directory type has its title; an unknown type throws.</summary>
        [Fact]
        public void DirectoryTitle_NamesEveryType()
        {
            Assert.Equal("Active Members", ReportTexts.DirectoryTitle(DirectoryType.ActiveMembers));
            Assert.Equal("Families", ReportTexts.DirectoryTitle(DirectoryType.Families));
            Assert.Throws<ArgumentOutOfRangeException>(() => ReportTexts.DirectoryTitle((DirectoryType)9));
        }

        /// <summary>The year line names the year.</summary>
        [Fact]
        public void YearLine_NamesTheYear()
        {
            Assert.Equal("Year: 2025", ReportTexts.YearLine(2025));
        }

        /// <summary>Every ministry kind has its word; an unknown kind throws.</summary>
        [Fact]
        public void MinistryKindText_NamesEveryKind()
        {
            Assert.Equal("Association", ReportTexts.MinistryKindText(MinistryKind.Association));
            Assert.Equal("Council", ReportTexts.MinistryKindText(MinistryKind.Council));
            Assert.Equal("Community", ReportTexts.MinistryKindText(MinistryKind.Community));
            Assert.Throws<ArgumentOutOfRangeException>(() => ReportTexts.MinistryKindText((MinistryKind)3));
        }

        /// <summary>The three ministry member statuses have their words; another value has none.</summary>
        [Fact]
        public void MinistryMemberStatusText_NamesTheThreeStatuses()
        {
            Assert.Equal("Active", ReportTexts.MinistryMemberStatusText(MinistryMemberStatus.Active));
            Assert.Equal("Inactive", ReportTexts.MinistryMemberStatusText(MinistryMemberStatus.Inactive));
            Assert.Equal("Exit", ReportTexts.MinistryMemberStatusText(MinistryMemberStatus.Exit));
            Assert.Null(ReportTexts.MinistryMemberStatusText(0));
        }
    }
}
