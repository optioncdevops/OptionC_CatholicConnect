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
        public void Dto_AllowedPunctuationAndLetters_IsValid(string name)
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { NodeId = 1, Name = name }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(9)]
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
            Assert.Equal([EventMessages.SupportDataNameRequired], Messages(new SupportDataDTO { NodeId = 1, Name = name }));
        }

        [Fact]
        public void Dto_NameAtTheColumnSize_IsValid()
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { NodeId = 1, Name = new string('a', 50) }).IsValid);
        }

        [Fact]
        public void Dto_NameLongerThanTheColumn_FailsWithNameTooLong()
        {
            Assert.Equal([EventMessages.SupportDataNameTooLong], Messages(new SupportDataDTO { NodeId = 1, Name = new string('a', 51) }));
        }

        [Theory]
        [InlineData("Hall 2")]
        [InlineData("'; DROP TABLE Event.SupportData; --")]
        [InlineData("<b>x</b>")]
        public void Dto_CharacterNotAllowed_FailsWithNameInvalid(string name)
        {
            Assert.Equal([EventMessages.SupportDataNameInvalid], Messages(new SupportDataDTO { NodeId = 1, Name = name }));
        }

        [Fact]
        public void Key_ValidKey_IsValid()
        {
            Assert.True(new SupportDataKeyDTOValidator().Validate(new SupportDataKeyDTO { NodeId = 2, Id = 9 }).IsValid);
        }

        [Fact]
        public void Key_NodeOutOfRange_FailsWithNodeInvalid()
        {
            var errors = new SupportDataKeyDTOValidator().Validate(new SupportDataKeyDTO { NodeId = 9, Id = 9 }).Errors;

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
        [InlineData(9)]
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
