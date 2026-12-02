namespace CatholicConnect.Event.API.Tests.Validators.SupportData
{
    /// <summary>
    /// Tests for the support data validators: a valid request passes and each failing rule gives its catalog message.
    /// </summary>
    public class SupportDataValidatorTests
    {
        private static string[] Messages(SupportDataDTO input)
        {
            return [.. new SupportDataDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4)]
        [InlineData(8)]
        public void Dto_ValidNameOfANode_IsValid(int node)
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { NodeId = node, Name = "St. Mary's Hall" }).IsValid);
        }

        [Theory]
        [InlineData("Mary-Anne & Co.")]
        [InlineData("Café Hall")]
        [InlineData("Hall 2")]
        [InlineData("Room 12 (Annex)")]
        public void Dto_AllowedPunctuationAndLetters_IsValid(string name)
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { NodeId = 1, Name = name }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(12)]
        [InlineData(-1)]
        public void Dto_NodeOutOfRange_FailsWithNodeInvalid(int node)
        {
            Assert.Equal([EventMessages.SupportDataNodeInvalid], Messages(new SupportDataDTO { NodeId = node, Name = "x" }));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Dto_NameMissing_FailsWithNameRequired(string name)
        {
            Assert.Equal(["Location is required."], Messages(new SupportDataDTO { NodeId = 1, Name = name }));
        }

        [Theory]
        [InlineData(1, "Location")]
        [InlineData(2, "Category")]
        [InlineData(3, "Event Type")]
        [InlineData(4, "Status")]
        [InlineData(5, "Gift Type")]
        [InlineData(6, "Payment Type")]
        [InlineData(7, "Task Category")]
        [InlineData(8, "Ticket Type")]
        [InlineData(11, "Contact Category")]
        public void Dto_NameMessages_NameTheNodeOfTheList(int node, string label)
        {
            Assert.Equal([$"{label} is required."], Messages(new SupportDataDTO { NodeId = node, Name = "" }));
            Assert.Equal([$"{label} must be at most 50 characters."], Messages(new SupportDataDTO { NodeId = node, Name = new string('a', 51) }));
            Assert.Equal([$"{label} can only contain letters, digits, spaces, apostrophes, hyphens, ampersands, periods, commas, slashes and parentheses."], Messages(new SupportDataDTO { NodeId = node, Name = "Hall <2>" }));
        }

        [Fact]
        public void Dto_NameAtTheColumnSize_IsValid()
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { NodeId = 1, Name = new string('a', 50) }).IsValid);
        }

        [Fact]
        public void Dto_NameLongerThanTheColumn_FailsWithNameTooLong()
        {
            Assert.Equal(["Location must be at most 50 characters."], Messages(new SupportDataDTO { NodeId = 1, Name = new string('a', 51) }));
        }

        [Theory]
        [InlineData("'; DROP TABLE Event.SupportData; --")]
        [InlineData("<b>x</b>")]
        public void Dto_CharacterNotAllowed_FailsWithNameInvalid(string name)
        {
            Assert.Equal(["Location can only contain letters, digits, spaces, apostrophes, hyphens, ampersands, periods, commas, slashes and parentheses."], Messages(new SupportDataDTO { NodeId = 1, Name = name }));
        }

        [Theory]
        [InlineData("Hall (Main)")]
        [InlineData("A/V Room")]
        [InlineData("Music, Dance & Song")]
        [InlineData("St. Mary's Hall - North")]
        public void Dto_LegacyPunctuation_IsValid(string name)
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { NodeId = 1, Name = name }).IsValid);
        }

        [Fact]
        public void Key_ValidKey_IsValid()
        {
            Assert.True(new SupportDataKeyDTOValidator().Validate(new SupportDataKeyDTO { NodeId = 2, Id = 9 }).IsValid);
        }

        [Fact]
        public void Key_NodeOutOfRange_FailsWithNodeInvalid()
        {
            var errors = new SupportDataKeyDTOValidator().Validate(new SupportDataKeyDTO { NodeId = 12, Id = 9 }).Errors;

            Assert.Equal([EventMessages.SupportDataNodeInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Key_IdMissing_FailsWithIdRequired()
        {
            var errors = new SupportDataKeyDTOValidator().Validate(new SupportDataKeyDTO { NodeId = 2, Id = 0 }).Errors;

            Assert.Equal([EventMessages.SupportDataIdRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Query_DefaultsWithANode_AreValid()
        {
            Assert.True(new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { NodeId = 1 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(12)]
        public void Query_NodeOutOfRange_FailsWithNodeInvalid(int node)
        {
            var errors = new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { NodeId = node }).Errors;

            Assert.Equal([EventMessages.SupportDataNodeInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(1, 0)]
        [InlineData(1, 100000)]
        public void Query_PageOutOfRange_IsInvalid(int pageNumber, int pageSize)
        {
            Assert.False(new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { NodeId = 1, PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Fact]
        public void Query_SortByWithSqlCharacters_IsInvalid()
        {
            Assert.False(new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { NodeId = 1, SortBy = "name; DROP TABLE" }).IsValid);
        }

        [Fact]
        public void CountryQuery_DefaultsAreValidAndPagingIsChecked()
        {
            Assert.True(new CountryQueryDTOValidator().Validate(new CountryQueryDTO()).IsValid);
            Assert.False(new CountryQueryDTOValidator().Validate(new CountryQueryDTO { PageSize = 0 }).IsValid);
        }

        [Fact]
        public void StateQuery_NoCountryOrAPositiveCountry_IsValid()
        {
            Assert.True(new StateQueryDTOValidator().Validate(new StateQueryDTO()).IsValid);
            Assert.True(new StateQueryDTOValidator().Validate(new StateQueryDTO { CountryId = 1 }).IsValid);
        }

        [Fact]
        public void StateQuery_CountryNotPositive_FailsWithCountryInvalid()
        {
            var errors = new StateQueryDTOValidator().Validate(new StateQueryDTO { CountryId = 0 }).Errors;

            Assert.Equal([EventMessages.CountryIdInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void StateQuery_PagingIsChecked()
        {
            Assert.False(new StateQueryDTOValidator().Validate(new StateQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
