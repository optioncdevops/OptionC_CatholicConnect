namespace CatholicConnect.Parish.API.Tests.Validators.SupportData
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
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        public void Add_ValidNameOfEachNodeWithoutAStudyLevel_IsValid(int node)
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = node, Name = "St. Mary's" }).IsValid);
        }

        [Fact]
        public void Add_ValidProgram_IsValid()
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = 4, Name = "Grade 1", StudyLevelId = 2 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(9)]
        [InlineData(-1)]
        public void Add_NodeOutOfRange_FailsWithNodeInvalid(int node)
        {
            Assert.Equal([ParishMessages.SupportDataNodeInvalid], Messages(new SupportDataDTO { SupportDataId = node, Name = "x" }));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Add_NameMissing_FailsWithNameRequired(string name)
        {
            Assert.Equal([ParishMessages.SupportDataNameRequired], Messages(new SupportDataDTO { SupportDataId = 1, Name = name }));
        }

        [Theory]
        [InlineData(1, 100)]
        [InlineData(2, 50)]
        [InlineData(4, 100)]
        [InlineData(7, 100)]
        public void Add_NameAtTheColumnSize_IsValid(int node, int length)
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = node, Name = new string('a', length), StudyLevelId = 1 }).IsValid);
        }

        [Theory]
        [InlineData(1, 101)]
        [InlineData(2, 51)]
        [InlineData(4, 101)]
        [InlineData(7, 101)]
        public void Add_NameLongerThanTheColumn_FailsWithNameTooLong(int node, int length)
        {
            Assert.Equal([ParishMessages.SupportDataNameTooLong], Messages(new SupportDataDTO { SupportDataId = node, Name = new string('a', length), StudyLevelId = 1 }));
        }

        [Fact]
        public void Add_InjectionTextIsJustAName_IsValid()
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = 1, Name = "'; DROP TABLE dbo.Role; --" }).IsValid);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(-3)]
        public void Add_ProgramWithoutAStudyLevel_FailsWithStudyLevelRequired(int? studyLevelId)
        {
            Assert.Equal([ParishMessages.ProgramStudyLevelRequired], Messages(new SupportDataDTO { SupportDataId = 4, Name = "Grade 1", StudyLevelId = studyLevelId }));
        }

        [Fact]
        public void Add_StudyLevelIsNotNeededForARole_IsValid()
        {
            Assert.True(new SupportDataDTOValidator().Validate(new SupportDataDTO { SupportDataId = 2, Name = "Catechist", StudyLevelId = null }).IsValid);
        }

        [Fact]
        public void Update_ValidRequest_IsValid()
        {
            Assert.True(new SupportDataUpdateDTOValidator().Validate(new SupportDataUpdateDTO { SupportDataId = 3, Id = 5, Name = "Primary" }).IsValid);
        }

        [Fact]
        public void Update_IdMissing_FailsWithIdRequired()
        {
            var errors = new SupportDataUpdateDTOValidator().Validate(new SupportDataUpdateDTO { SupportDataId = 3, Id = 0, Name = "Primary" }).Errors;

            Assert.Equal([ParishMessages.SupportDataIdRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Update_SharedRulesApply_FailsWithNameRequired()
        {
            var errors = new SupportDataUpdateDTOValidator().Validate(new SupportDataUpdateDTO { SupportDataId = 3, Id = 5, Name = string.Empty }).Errors;

            Assert.Equal([ParishMessages.SupportDataNameRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Key_ValidKey_IsValid()
        {
            Assert.True(new SupportDataKeyDTOValidator().Validate(new SupportDataKeyDTO { SupportDataId = 2, Id = 9 }).IsValid);
        }

        [Fact]
        public void Key_NodeOutOfRange_FailsWithNodeInvalid()
        {
            var errors = new SupportDataKeyDTOValidator().Validate(new SupportDataKeyDTO { SupportDataId = 9, Id = 9 }).Errors;

            Assert.Equal([ParishMessages.SupportDataNodeInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Key_IdMissing_FailsWithIdRequired()
        {
            var errors = new SupportDataKeyDTOValidator().Validate(new SupportDataKeyDTO { SupportDataId = 2, Id = 0 }).Errors;

            Assert.Equal([ParishMessages.SupportDataIdRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Query_DefaultsWithANode_AreValid()
        {
            Assert.True(new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { SupportDataId = 1 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(9)]
        public void Query_NodeOutOfRange_FailsWithNodeInvalid(int node)
        {
            var errors = new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { SupportDataId = node }).Errors;

            Assert.Equal([ParishMessages.SupportDataNodeInvalid], errors.Select(error => error.ErrorMessage));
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
        public void Query_StudyLevelFilterNotPositive_IsInvalid()
        {
            Assert.False(new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { SupportDataId = 4, StudyLevelId = 0 }).IsValid);
        }

        [Fact]
        public void Query_StudyLevelFilterGiven_IsValid()
        {
            Assert.True(new SupportDataQueryDTOValidator().Validate(new SupportDataQueryDTO { SupportDataId = 4, StudyLevelId = 1 }).IsValid);
        }
    }
}
