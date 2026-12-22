namespace CatholicConnect.Diocese.API.Tests.Validators.CustomReport
{
    /// <summary>
    /// Tests for the custom report validators: the name and description limits, the 1 to 40 distinct column ids, the report type, the identifier of an update, the catalogue query and the run query
    /// (a saved report, or a type with its columns, never both).
    /// </summary>
    public class CustomReportValidatorTests
    {
        private static CustomReportDTO Valid()
        {
            return new CustomReportDTO { TypeId = 4, Name = "Pastors Contacts", Description = "Who to call.", ColumnIds = [402, 404, 417] };
        }

        private static string[] Messages(CustomReportDTO input)
        {
            return [.. new CustomReportDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] RunMessages(CustomReportRunQueryDTO input)
        {
            return [.. new CustomReportRunQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Description_MayBeNull()
        {
            var input = Valid();
            input.Description = null;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Name_Empty_FailsWithNameRequired(string name)
        {
            var input = Valid();
            input.Name = name;

            Assert.Equal([DioceseMessages.CustomReportNameRequired], Messages(input));
        }

        [Fact]
        public void Name_AtTheLimit_Passes()
        {
            var input = Valid();
            input.Name = new string('a', CustomReportLimits.NameMaxLength);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Name_OverTheLimit_FailsWithNameTooLong()
        {
            var input = Valid();
            input.Name = new string('a', CustomReportLimits.NameMaxLength + 1);

            Assert.Equal([DioceseMessages.CustomReportNameTooLong], Messages(input));
        }

        [Fact]
        public void Description_OverTheLimit_FailsWithDescriptionTooLong()
        {
            var input = Valid();
            input.Description = new string('a', CustomReportLimits.DescriptionMaxLength + 1);

            Assert.Equal([DioceseMessages.CustomReportDescriptionTooLong], Messages(input));
        }

        [Fact]
        public void ColumnIds_Empty_FailsWithColumnsRequired()
        {
            var input = Valid();
            input.ColumnIds = [];

            Assert.Equal([DioceseMessages.CustomReportColumnsRequired], Messages(input));
        }

        [Fact]
        public void ColumnIds_ExactlyTheMaximum_Passes()
        {
            var input = Valid();
            input.ColumnIds = [.. Enumerable.Range(401, CustomReportLimits.MaxColumns)];

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void ColumnIds_OverTheMaximum_FailsWithTooMany()
        {
            var input = Valid();
            input.ColumnIds = [.. Enumerable.Range(401, CustomReportLimits.MaxColumns + 1)];

            Assert.Equal([DioceseMessages.CustomReportColumnsTooMany], Messages(input));
        }

        [Fact]
        public void ColumnIds_ListedTwice_FailsWithDuplicate()
        {
            var input = Valid();
            input.ColumnIds = [402, 404, 402];

            Assert.Equal([DioceseMessages.CustomReportColumnsDuplicate], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void ColumnIds_ZeroOrNegative_FailsWithDuplicateMessage(int id)
        {
            var input = Valid();
            input.ColumnIds = [402, id];

            Assert.Equal([DioceseMessages.CustomReportColumnsDuplicate], Messages(input));
        }

        [Theory]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        public void TypeId_OneOfTheFour_Passes(int typeId)
        {
            var input = Valid();
            input.TypeId = typeId;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        [InlineData(8)]
        public void TypeId_NotOneOfTheFour_FailsWithTypeInvalid(int typeId)
        {
            var input = Valid();
            input.TypeId = typeId;

            Assert.Equal([DioceseMessages.CustomReportTypeInvalid], Messages(input));
        }

        [Fact]
        public void Update_ValidWithAnIdentifier_Passes()
        {
            var input = new CustomReportUpdateDTO { Id = 3, Name = "A", ColumnIds = [402] };

            Assert.True(new CustomReportUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_IdentifierZero_FailsWithIdRequired()
        {
            var input = new CustomReportUpdateDTO { Id = 0, Name = "A", ColumnIds = [402] };

            Assert.Equal([DioceseMessages.CustomReportIdRequired], new CustomReportUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Update_SharesTheNameAndColumnRules()
        {
            var input = new CustomReportUpdateDTO { Id = 3, Name = "", ColumnIds = [] };

            Assert.False(new CustomReportUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void ListQuery_SharesThePagingRules()
        {
            Assert.True(new CustomReportQueryDTOValidator().Validate(new CustomReportQueryDTO { PageNumber = 1, PageSize = 10 }).IsValid);
            Assert.False(new CustomReportQueryDTOValidator().Validate(new CustomReportQueryDTO { PageNumber = 0 }).IsValid);
            Assert.False(new CustomReportQueryDTOValidator().Validate(new CustomReportQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Theory]
        [InlineData(4, true)]
        [InlineData(7, true)]
        [InlineData(3, false)]
        [InlineData(0, false)]
        public void ColumnsQuery_TheTypeMustBeOneOfTheFour(int typeId, bool valid)
        {
            Assert.Equal(valid, new CustomReportColumnsQueryDTOValidator().Validate(new CustomReportColumnsQueryDTO { TypeId = typeId }).IsValid);
        }

        [Fact]
        public void Run_SavedReport_Passes()
        {
            Assert.Empty(RunMessages(new CustomReportRunQueryDTO { ReportId = 3 }));
        }

        [Fact]
        public void Run_SavedReportZero_FailsWithIdRequired()
        {
            Assert.Equal([DioceseMessages.CustomReportIdRequired], RunMessages(new CustomReportRunQueryDTO { ReportId = 0 }));
        }

        [Fact]
        public void Run_SavedReportWithAType_FailsWithRunSelection()
        {
            Assert.Equal([DioceseMessages.CustomReportRunSelection], RunMessages(new CustomReportRunQueryDTO { ReportId = 3, TypeId = 4 }));
        }

        [Fact]
        public void Run_SavedReportWithColumns_FailsWithRunSelection()
        {
            Assert.Equal([DioceseMessages.CustomReportRunSelection], RunMessages(new CustomReportRunQueryDTO { ReportId = 3, ColumnIds = [402] }));
        }

        [Fact]
        public void Run_Preview_Passes()
        {
            Assert.Empty(RunMessages(new CustomReportRunQueryDTO { TypeId = 5, ColumnIds = [501, 503] }));
        }

        [Fact]
        public void Run_NeitherAReportNorAType_FailsWithTypeInvalidAndColumnsRequired()
        {
            string[] messages = RunMessages(new CustomReportRunQueryDTO());

            Assert.Contains(DioceseMessages.CustomReportTypeInvalid, messages);
            Assert.Contains(DioceseMessages.CustomReportColumnsRequired, messages);
        }

        [Fact]
        public void Run_PreviewWithoutColumns_FailsWithColumnsRequired()
        {
            Assert.Equal([DioceseMessages.CustomReportColumnsRequired], RunMessages(new CustomReportRunQueryDTO { TypeId = 4, ColumnIds = [] }));
        }

        [Fact]
        public void Run_PreviewWithTooManyColumns_FailsWithTooMany()
        {
            Assert.Equal([DioceseMessages.CustomReportColumnsTooMany], RunMessages(new CustomReportRunQueryDTO { TypeId = 4, ColumnIds = [.. Enumerable.Range(401, CustomReportLimits.MaxColumns + 1)] }));
        }

        [Fact]
        public void Run_PreviewWithARepeatedColumn_FailsWithDuplicate()
        {
            Assert.Equal([DioceseMessages.CustomReportColumnsDuplicate], RunMessages(new CustomReportRunQueryDTO { TypeId = 4, ColumnIds = [402, 402] }));
        }

        [Fact]
        public void Run_PreviewWithAnUnknownType_FailsWithTypeInvalid()
        {
            Assert.Equal([DioceseMessages.CustomReportTypeInvalid], RunMessages(new CustomReportRunQueryDTO { TypeId = 9, ColumnIds = [402] }));
        }

        [Fact]
        public void Run_SharesThePagingRules()
        {
            Assert.False(new CustomReportRunQueryDTOValidator().Validate(new CustomReportRunQueryDTO { ReportId = 3, PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void Name_WithMarkup_FailsWithHasMarkup(string value)
        {
            var input = Valid();
            input.Name = value;

            string[] messages = [.. new CustomReportDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(DioceseMessages.CustomReportNameHasMarkup, messages);
        }
    }
}
