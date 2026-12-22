namespace CatholicConnect.Diocese.API.Tests.Validators.Institute
{
    /// <summary>
    /// Tests for <see cref="InstituteDTOValidator"/>, <see cref="InstituteUpdateDTOValidator"/> and <see cref="InstituteQueryDTOValidator"/>:
    /// the rules of the legacy institute form, each with its catalog message.
    /// </summary>
    public class InstituteValidatorTests
    {
        private static InstituteDTO Valid()
        {
            return new InstituteDTO { Code = "SJ", Name = "Society Of Jesus", ManageBy = InstituteLimits.ManageByMen, IsActive = true };
        }

        [Fact]
        public void Add_CompleteForm_IsValid()
        {
            Assert.True(new InstituteDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_EmptyForm_ListsTheRequiredFields()
        {
            var errors = new InstituteDTOValidator().Validate(new InstituteDTO()).Errors;

            Assert.Contains(errors, error => error.PropertyName == nameof(InstituteDTO.Code) && error.ErrorMessage == DioceseMessages.InstituteCodeRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(InstituteDTO.Name) && error.ErrorMessage == DioceseMessages.InstituteNameRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(InstituteDTO.ManageBy) && error.ErrorMessage == DioceseMessages.InstituteManageByInvalid);
        }

        [Fact]
        public void Add_CodeLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Code = new string('C', InstituteLimits.CodeMaxLength + 1);

            Assert.Contains(new InstituteDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.InstituteCodeTooLong);
        }

        [Fact]
        public void Add_CodeOfExactlyTheColumnLength_IsValid()
        {
            var input = Valid();
            input.Code = new string('C', InstituteLimits.CodeMaxLength);

            Assert.True(new InstituteDTOValidator().Validate(input).IsValid);
        }

        /// <summary>The name refuses an HTML tag and accepts plain text.</summary>
        [Fact]
        public void Add_NameWithHtml_Fails()
        {
            var input = Valid();
            Assert.DoesNotContain(new InstituteDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Name"));

            input.Name = "<b>Jesuits</b>";
            Assert.Contains(new InstituteDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Name"));
        }

        [Fact]
        public void Add_NameLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Name = new string('N', InstituteLimits.NameMaxLength + 1);

            Assert.Contains(new InstituteDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.InstituteNameTooLong);
        }

        [Theory]
        [InlineData("Society 2")]
        [InlineData("1st Order")]
        public void Add_NameWithADigit_Fails(string name)
        {
            var input = Valid();
            input.Name = name;

            Assert.Contains(new InstituteDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.InstituteNameInvalid);
        }

        [Theory]
        [InlineData("Sisters Of Charity, St. Mary's")]
        [InlineData("Order - Of The Cross")]
        public void Add_NameWithPunctuation_IsValid(string name)
        {
            var input = Valid();
            input.Name = name;

            Assert.True(new InstituteDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(-1)]
        public void Add_ManageByOutsideMenOrWomen_Fails(int manageBy)
        {
            var input = Valid();
            input.ManageBy = manageBy;

            Assert.Contains(new InstituteDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.InstituteManageByInvalid);
        }

        [Fact]
        public void Add_ManageByWomen_IsValid()
        {
            var input = Valid();
            input.ManageBy = InstituteLimits.ManageByWomen;

            Assert.True(new InstituteDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_CompleteFormWithAnId_IsValid()
        {
            var input = new InstituteUpdateDTO { Id = 3, Code = "SJ", Name = "Society Of Jesus", ManageBy = InstituteLimits.ManageByMen };

            Assert.True(new InstituteUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_WithoutAnId_Fails()
        {
            var input = new InstituteUpdateDTO { Code = "SJ", Name = "Society Of Jesus", ManageBy = InstituteLimits.ManageByMen };

            Assert.Contains(new InstituteUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.InstituteIdRequired);
        }

        [Fact]
        public void Update_InvalidSharedRule_IsReportedToo()
        {
            var input = new InstituteUpdateDTO { Id = 3, Code = string.Empty, Name = "Society Of Jesus", ManageBy = InstituteLimits.ManageByMen };

            Assert.Contains(new InstituteUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.InstituteCodeRequired);
        }

        [Fact]
        public void Query_DefaultPaging_IsValid()
        {
            Assert.True(new InstituteQueryDTOValidator().Validate(new InstituteQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_PageNumberZero_Fails()
        {
            Assert.False(new InstituteQueryDTOValidator().Validate(new InstituteQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
