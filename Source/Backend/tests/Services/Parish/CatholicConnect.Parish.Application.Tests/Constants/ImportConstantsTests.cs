namespace CatholicConnect.Parish.Application.Tests.Constants
{
    /// <summary>
    /// Tests for <see cref="ImportErrorMessages"/>, <see cref="StaffImportTemplate"/> and <see cref="FamilyImportTemplate"/>: every rule bit has one message, the
    /// outcome maps, unique headers and the mapping of every column of a read row.
    /// </summary>
    public class ImportConstantsTests
    {
        [Fact]
        public void Staff_EveryRuleBit_HasOneMessage()
        {
            AssertEveryBitHasOneMessage(ImportErrorMessages.Staff);
        }

        [Fact]
        public void Family_EveryRuleBit_HasOneMessage()
        {
            AssertEveryBitHasOneMessage(ImportErrorMessages.Family);
        }

        [Fact]
        public void Member_EveryRuleBit_HasOneMessage()
        {
            AssertEveryBitHasOneMessage(ImportErrorMessages.Member);
        }

        [Fact]
        public void Describe_NoError_IsEmpty()
        {
            Assert.Empty(ImportErrorMessages.Describe(0, ImportErrorMessages.Staff));
        }

        [Fact]
        public void Describe_HighestStaffBit_IsDescribed()
        {
            Assert.Equal([ParishMessages.PasswordInvalid], ImportErrorMessages.Describe((long)StaffImportErrors.PasswordInvalid, ImportErrorMessages.Staff));
        }

        /// <summary>The flag script 937 sets for a young member with sign-in access has its message.</summary>
        [Fact]
        public void Describe_SignInUnderAge_IsDescribed()
        {
            Assert.Equal([ParishMessages.SignInUnderAge], ImportErrorMessages.Describe(536870912, ImportErrorMessages.Member));
        }

        [Fact]
        public void Describe_NullMap_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ImportErrorMessages.Describe<StaffImportErrors>(1, null!));
        }

        [Theory]
        [InlineData(ExcelReadStatus.NotAWorkbook, null, ErrorCodes.UnprocessableEntity, ParishMessages.ImportFileUnreadable)]
        [InlineData(ExcelReadStatus.SheetMissing, "Staff", ErrorCodes.UnprocessableEntity, ParishMessages.ImportTemplateMismatch)]
        [InlineData(ExcelReadStatus.HeaderMismatch, "Members", ErrorCodes.UnprocessableEntity, ParishMessages.ImportTemplateMismatch)]
        [InlineData(ExcelReadStatus.TooManyRows, StaffImportTemplate.SheetName, ErrorCodes.UnprocessableEntity, ParishMessages.ImportTooManyStaffRows)]
        [InlineData(ExcelReadStatus.TooManyRows, FamilyImportTemplate.FamilySheetName, ErrorCodes.UnprocessableEntity, ParishMessages.ImportTooManyFamilyRows)]
        [InlineData(ExcelReadStatus.TooManyRows, FamilyImportTemplate.MemberSheetName, ErrorCodes.UnprocessableEntity, ParishMessages.ImportTooManyMemberRows)]
        [InlineData(ExcelReadStatus.Read, null, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public void MapReadFailure_Status_MapsToStatusAndMessage(ExcelReadStatus status, string? sheetName, int statusCode, string message)
        {
            Assert.Equal((statusCode, message), ImportErrorMessages.MapReadFailure(new ExcelReadResult { Status = status, SheetName = sheetName }));
        }

        [Fact]
        public void MapReadFailure_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ImportErrorMessages.MapReadFailure(null!));
        }

        [Fact]
        public void MapCommit_UnknownOutcome_IsInternalServerError()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), ImportErrorMessages.MapCommit((ImportCommitStatus)5));
        }

        [Fact]
        public void Templates_Headers_AreUniquePerSheet()
        {
            foreach (var sheet in StaffImportTemplate.Sheets().Concat(FamilyImportTemplate.Sheets()))
            {
                var headers = sheet.Columns.Select(column => column.Header).ToList();
                Assert.Equal(headers.Count, headers.Distinct(StringComparer.Ordinal).Count());
            }
        }

        [Fact]
        public void StaffTemplate_Options_BecomeTheDropDowns()
        {
            var sheet = StaffImportTemplate.Sheets(new ImportOptionsResult { Countries = [new LookupResult { Id = 1, Name = "United States" }] })[0];

            Assert.Equal(["United States"], sheet.Columns.Single(column => column.Header == StaffImportTemplate.Country).Choices);
            Assert.Equal(ImportChoices.Genders, sheet.Columns.Single(column => column.Header == StaffImportTemplate.Gender).Choices);
            Assert.True(sheet.Columns.Single(column => column.Header == StaffImportTemplate.Password).KeepSpaces);
            Assert.Equal(ImportLimits.StaffMaxRows, sheet.DataRows);
        }

        [Fact]
        public void StaffTemplate_ToRows_MapsEveryColumn()
        {
            var sheet = StaffImportTemplate.Sheets()[0];
            var row = new ExcelSheetRow { RowNumber = 5, Values = sheet.Columns.ToDictionary(column => column.Header, column => (string?)column.Header) };

            var staged = Assert.Single(StaffImportTemplate.ToRows([row]));

            Assert.Equal(5, staged.RowNo);
            Assert.All(typeof(StaffImportRowDTO).GetProperties().Where(property => property.PropertyType == typeof(string)), property => Assert.NotNull(property.GetValue(staged)));
            Assert.Equal(StaffImportTemplate.LoginEmail, staged.LoginEmail);
        }

        [Fact]
        public void FamilyTemplate_ToFamiliesAndToMembers_MapEveryColumn()
        {
            var sheets = FamilyImportTemplate.Sheets();
            var familyRow = new ExcelSheetRow { RowNumber = 2, Values = sheets[0].Columns.ToDictionary(column => column.Header, column => (string?)column.Header) };
            var memberRow = new ExcelSheetRow { RowNumber = 3, Values = sheets[1].Columns.ToDictionary(column => column.Header, column => (string?)column.Header) };

            var family = Assert.Single(FamilyImportTemplate.ToFamilies([familyRow]));
            var member = Assert.Single(FamilyImportTemplate.ToMembers([memberRow]));

            Assert.All(typeof(FamilyImportFamilyDTO).GetProperties().Where(property => property.PropertyType == typeof(string)), property => Assert.NotNull(property.GetValue(family)));
            Assert.All(typeof(FamilyImportMemberDTO).GetProperties().Where(property => property.PropertyType == typeof(string)), property => Assert.NotNull(property.GetValue(member)));
            Assert.Equal(FamilyImportTemplate.MemberCode, member.Code);
            Assert.Equal(FamilyImportTemplate.FamilyCode, family.Code);
        }

        [Fact]
        public void Templates_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => StaffImportTemplate.Sheets(null!));
            Assert.Throws<ArgumentNullException>(() => StaffImportTemplate.ToRows(null!));
            Assert.Throws<ArgumentNullException>(() => FamilyImportTemplate.Sheets(null!));
            Assert.Throws<ArgumentNullException>(() => FamilyImportTemplate.ToFamilies(null!));
            Assert.Throws<ArgumentNullException>(() => FamilyImportTemplate.ToMembers(null!));
        }

        /// <summary>
        /// Asserts that every flag of the enum except None has exactly one message in the map, in the order of the bits.
        /// </summary>
        /// <typeparam name="TFlags">The flags enum.</typeparam>
        /// <param name="map">The map.</param>
        private static void AssertEveryBitHasOneMessage<TFlags>(IReadOnlyList<KeyValuePair<TFlags, string>> map)
            where TFlags : struct, Enum
        {
            var flags = Enum.GetValues<TFlags>().Where(flag => Convert.ToInt64(flag, CultureInfo.InvariantCulture) != 0).ToList();
            Assert.Equal(flags, map.Select(pair => pair.Key));
            Assert.All(map, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value)));
        }
    }
}
