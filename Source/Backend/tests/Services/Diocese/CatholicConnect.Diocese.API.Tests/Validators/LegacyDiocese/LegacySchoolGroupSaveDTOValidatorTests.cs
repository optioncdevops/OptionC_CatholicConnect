namespace CatholicConnect.Diocese.API.Tests.Validators.LegacyDiocese
{
    /// <summary>
    /// Tests for <see cref="LegacySchoolGroupSaveDTOValidator"/>: name required and at most 50 characters, at least one school, at most
    /// LegacyDioceseWriteLimits.SchoolGroupIdsMaxCount schools and members, every id a positive whole number, no id twice.
    /// </summary>
    public class LegacySchoolGroupSaveDTOValidatorTests
    {
        private static LegacySchoolGroupSaveDTO Valid()
        {
            return new LegacySchoolGroupSaveDTO { Name = "North Deanery", Schools = ["11", "12"], Members = ["900"] };
        }

        private static string[] Messages(LegacySchoolGroupSaveDTO input)
        {
            return [.. new LegacySchoolGroupSaveDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void NoMembers_IsAllowed()
        {
            var input = Valid();
            input.Members = null;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void EmptyName_IsRequired(string? name)
        {
            var input = Valid();
            input.Name = name;

            Assert.Equal([LegacyDioceseMessages.SchoolGroupNameRequired], Messages(input));
        }

        [Fact]
        public void NameTooLong_IsRefused()
        {
            var input = Valid();
            input.Name = new string('A', LegacyDioceseWriteLimits.SchoolGroupNameMaxLength + 1);
            Assert.Equal([LegacyDioceseMessages.SchoolGroupNameTooLong], Messages(input));

            input.Name = "  " + new string('A', LegacyDioceseWriteLimits.SchoolGroupNameMaxLength) + "  ";
            Assert.Empty(Messages(input));
        }

        [Fact]
        public void NoSchool_IsRequired()
        {
            var input = Valid();
            input.Schools = [];

            Assert.Equal([LegacyDioceseMessages.SchoolGroupSchoolsRequired], Messages(input));
        }

        [Fact]
        public void TooManySchoolsAndMembers_AreRefused()
        {
            var input = Valid();
            input.Schools = [.. Enumerable.Range(1, LegacyDioceseWriteLimits.SchoolGroupIdsMaxCount + 1).Select(id => id.ToString(System.Globalization.CultureInfo.InvariantCulture))];
            input.Members = [.. Enumerable.Range(1, LegacyDioceseWriteLimits.SchoolGroupIdsMaxCount + 1).Select(id => id.ToString(System.Globalization.CultureInfo.InvariantCulture))];

            Assert.Equal([LegacyDioceseMessages.SchoolGroupSchoolsTooMany, LegacyDioceseMessages.SchoolGroupMembersTooMany], Messages(input));
        }

        [Fact]
        public void MaxCountOfTheLongestIds_FitsTheLegacyIdList()
        {
            Assert.True((LegacyDioceseWriteLimits.SchoolGroupIdsMaxCount * (LegacyDioceseWriteLimits.IdMaxDigits + 1)) - 1 <= LegacyDioceseWriteLimits.IdListMaxLength);
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("1e5")]
        [InlineData("1.5")]
        [InlineData("0")]
        [InlineData("-3")]
        [InlineData("99999999999")]
        public void InvalidIds_AreRefused(string id)
        {
            var input = Valid();
            input.Schools = ["11", id];
            input.Members = [id];

            Assert.Equal([LegacyDioceseMessages.SchoolGroupSchoolInvalid, LegacyDioceseMessages.SchoolGroupMemberInvalid], Messages(input));
        }

        [Fact]
        public void RepeatedIds_AreRefused()
        {
            var input = Valid();
            input.Schools = ["11", "11"];
            input.Members = ["900", " 900"];

            Assert.Equal([LegacyDioceseMessages.SchoolGroupSchoolDuplicate, LegacyDioceseMessages.SchoolGroupMemberDuplicate], Messages(input));
        }
    }
}
