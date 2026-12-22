namespace CatholicConnect.Diocese.API.Tests.Validators.SupportData
{
    /// <summary>
    /// Tests for <see cref="SupportDataDTOValidator"/>, <see cref="SupportDataUpdateDTOValidator"/>, <see cref="SupportDataKeyDTOValidator"/> and
    /// <see cref="SupportDataQueryDTOValidator"/>: a valid request passes and each failing rule gives its catalog message.
    /// </summary>
    public class SupportDataValidatorTests
    {
        private static string[] Messages(SupportDataDTO input)
        {
            return [.. new SupportDataDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        [InlineData(8)]
        [InlineData(9)]
        [InlineData(10)]
        public void Add_ValidNameOfEachNode_IsValid(int node)
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = node, Name = "St. Mary's" }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(11)]
        [InlineData(-1)]
        public void Add_NodeOutOfRange_FailsWithNodeInvalid(int node)
        {
            Assert.Equal([DioceseMessages.SupportDataNodeInvalid], Messages(new SupportDataDTO { SupportDataId = node, Name = "x" }));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Add_NameMissing_FailsWithNameRequired(string name)
        {
            Assert.Equal([DioceseMessages.SupportDataNameRequired], Messages(new SupportDataDTO { SupportDataId = 1, Name = name }));
        }

        [Fact]
        public void Add_NameAtTheColumnSize_IsValidAndOneMoreFails()
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = 1, Name = new string('a', SupportDataLimits.RoleNameMaxLength) }).IsValid);

            Assert.Equal([DioceseMessages.SupportDataNameTooLong], Messages(new SupportDataDTO { SupportDataId = 1, Name = new string('a', SupportDataLimits.RoleNameMaxLength + 1) }));
        }

        [Fact]
        public void Add_NewsCategoryNameUpToItsColumn_IsValidAndOneMoreFails()
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = (int)SupportDataNode.NewsCategory, Name = new string('a', SupportDataLimits.GeneralListNameMaxLength) }).IsValid);

            Assert.Equal([ReportSettingMessages.SupportDataListNameTooLong], Messages(new SupportDataDTO { SupportDataId = (int)SupportDataNode.NewsCategory, Name = new string('a', SupportDataLimits.GeneralListNameMaxLength + 1) }));
            Assert.Equal([DioceseMessages.SupportDataNameTooLong], Messages(new SupportDataDTO { SupportDataId = (int)SupportDataNode.UserRole, Name = new string('a', SupportDataLimits.GeneralListNameMaxLength) }));
        }

        [Fact]
        public void Add_EventCategoryNameUpToItsColumn_IsValidAndOneMoreFails()
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = (int)SupportDataNode.EventCategory, Name = new string('a', SupportDataLimits.GeneralListNameMaxLength) }).IsValid);

            Assert.Equal([ReportSettingMessages.SupportDataListNameTooLong], Messages(new SupportDataDTO { SupportDataId = (int)SupportDataNode.EventCategory, Name = new string('a', SupportDataLimits.GeneralListNameMaxLength + 1) }));
            Assert.Equal(7, (int)SupportDataNode.EventCategory);
        }

        [Fact]
        public void Add_NewsletterPublicationNameUpToItsColumn_IsValidAndOneMoreFails()
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = (int)SupportDataNode.NewsletterPublication, Name = new string('a', SupportDataLimits.GeneralListNameMaxLength) }).IsValid);

            Assert.Equal([ReportSettingMessages.SupportDataListNameTooLong], Messages(new SupportDataDTO { SupportDataId = (int)SupportDataNode.NewsletterPublication, Name = new string('a', SupportDataLimits.GeneralListNameMaxLength + 1) }));
            Assert.Equal(8, (int)SupportDataNode.NewsletterPublication);
        }

        [Theory]
        [InlineData((int)SupportDataNode.CircularIssuer)]
        [InlineData((int)SupportDataNode.CircularCategory)]
        public void Add_CircularIssuerOrCategoryNameUpToItsColumn_IsValidAndOneMoreFails(int node)
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = node, Name = new string('a', SupportDataLimits.GeneralListNameMaxLength) }).IsValid);

            Assert.Equal([ReportSettingMessages.SupportDataListNameTooLong], Messages(new SupportDataDTO { SupportDataId = node, Name = new string('a', SupportDataLimits.GeneralListNameMaxLength + 1) }));
            Assert.Equal((9, 10), ((int)SupportDataNode.CircularIssuer, (int)SupportDataNode.CircularCategory));
        }

        [Theory]
        [InlineData((int)SupportDataNode.UserRole, SupportDataLimits.RoleNameMaxLength)]
        [InlineData((int)SupportDataNode.NewsCategory, SupportDataLimits.GeneralListNameMaxLength)]
        public void Add_NameAtTheLimitWithSurroundingSpaces_IsValidBecauseTheTrimmedNameIsMeasured(int node, int limit)
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = node, Name = $"  {new string('a', limit)}  " }).IsValid);
        }

        [Fact]
        public void TooLongMessages_StateTheirLimits()
        {
            Assert.Equal(DioceseMessages.SupportDataNameTooLong, $"Name Must Be At Most {SupportDataLimits.RoleNameMaxLength} Characters.");
            Assert.Equal(ReportSettingMessages.SupportDataListNameTooLong, $"Name Must Be At Most {SupportDataLimits.GeneralListNameMaxLength} Characters.");
        }

        [Fact]
        public void Add_InjectionTextIsJustAName_IsValid()
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = 1, Name = "'; DROP TABLE dbo.Role; --" }).IsValid);
        }

        [Fact]
        public void Update_ValidRequest_IsValid()
        {
            Assert.True(new SupportDataUpdateDTOValidator().Validate(new SupportDataUpdateDTO { SupportDataId = 1, Id = 5, Name = "Chancellor" }).IsValid);
        }

        [Fact]
        public void Update_IdMissing_FailsWithIdRequired()
        {
            var errors = new SupportDataUpdateDTOValidator().Validate(new SupportDataUpdateDTO { SupportDataId = 1, Id = 0, Name = "Chancellor" }).Errors;

            Assert.Equal([DioceseMessages.SupportDataIdRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Update_SharedRulesApply_FailsWithNameRequired()
        {
            var errors = new SupportDataUpdateDTOValidator().Validate(new SupportDataUpdateDTO { SupportDataId = 1, Id = 5, Name = string.Empty }).Errors;

            Assert.Equal([DioceseMessages.SupportDataNameRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Key_ValidKey_IsValid()
        {
            Assert.True(new SupportDataKeyDTOValidator().Validate(new SupportDataKeyDTO { SupportDataId = 2, Id = 9 }).IsValid);
        }

        [Fact]
        public void Key_NodeOutOfRange_FailsWithNodeInvalid()
        {
            var errors = new SupportDataKeyDTOValidator().Validate(new SupportDataKeyDTO { SupportDataId = 11, Id = 9 }).Errors;

            Assert.Equal([DioceseMessages.SupportDataNodeInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Key_IdMissing_FailsWithIdRequired()
        {
            var errors = new SupportDataKeyDTOValidator().Validate(new SupportDataKeyDTO { SupportDataId = 2, Id = 0 }).Errors;

            Assert.Equal([DioceseMessages.SupportDataIdRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Query_DefaultsWithANode_AreValid()
        {
            Assert.True(new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { SupportDataId = 1 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(11)]
        public void Query_NodeOutOfRange_FailsWithNodeInvalid(int node)
        {
            var errors = new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { SupportDataId = node }).Errors;

            Assert.Equal([DioceseMessages.SupportDataNodeInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(1, 0)]
        [InlineData(1, 100000)]
        public void Query_PageOutOfRange_IsInvalid(int pageNumber, int pageSize)
        {
            Assert.False(new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { SupportDataId = 1, PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Fact]
        public void Query_SortByWithSqlCharacters_IsInvalid()
        {
            Assert.False(new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { SupportDataId = 1, SortBy = "name; DROP TABLE" }).IsValid);
        }

        [Fact]
        public void Query_SortByEducationLevelOfTheProgramList_IsValid()
        {
            Assert.True(new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { SupportDataId = 4, SortBy = "educationLevel", Search = "Bach" }).IsValid);
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void Name_WithMarkup_FailsWithHasMarkup(string value)
        {
            var input = new SupportDataDTO { SupportDataId = (int)SupportDataNode.NewsCategory, Name = "St. Mary's" };
            input.Name = value;

            string[] messages = [.. new SupportDataDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(DioceseMessages.NameHasMarkup, messages);
        }
    }
}
