namespace CatholicConnect.Diocese.API.Tests.Validators.Vicariate
{
    /// <summary>
    /// Tests for <see cref="VicariateDTOValidator"/>, <see cref="VicariateUpdateDTOValidator"/> and <see cref="VicariateQueryDTOValidator"/>:
    /// the rules of the legacy vicariate form, each with its catalog message.
    /// </summary>
    public class VicariateValidatorTests
    {
        private static VicariateDTO Valid()
        {
            return new VicariateDTO { Name = "North", VicarId = 2, StartedOn = new DateTime(2010, 1, 1), EstablishedOn = new DateTime(2010, 2, 1), Mobile = "(555) 555-0102", Email = "north@example.org" };
        }

        [Fact]
        public void Add_CompleteFormWithoutCode_IsValid()
        {
            Assert.True(new VicariateDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_EmptyForm_ListsEveryRequiredField()
        {
            var messages = new VicariateDTOValidator().Validate(new VicariateDTO()).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DioceseMessages.VicariateNameRequired, messages);
            Assert.Contains(DioceseMessages.VicarRequired, messages);
            Assert.Contains(DioceseMessages.StartDateRequired, messages);
            Assert.Contains(DioceseMessages.EstablishmentDateRequired, messages);
            Assert.Contains(DioceseMessages.MobileRequired, messages);
            Assert.Contains(DioceseMessages.EmailRequired, messages);
        }

        [Theory]
        [InlineData("5555550102")]
        [InlineData("555-555-0102")]
        public void Add_MobileOutsideTheLegacyMask_Fails(string mobile)
        {
            var input = Valid();
            input.Mobile = mobile;

            Assert.Contains(new VicariateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MobileInvalid);
        }

        [Fact]
        public void Add_CodeLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Code = new string('V', VicariateLimits.CodeMaxLength + 1);

            Assert.Contains(new VicariateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.VicariateCodeTooLong);
        }

        [Fact]
        public void Add_EmailLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Email = new string('a', VicariateLimits.EmailMaxLength) + "@example.org";

            Assert.Contains(new VicariateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.EmailTooLong);
        }

        [Fact]
        public void Add_EstablishmentNextWeek_Fails()
        {
            var input = Valid();
            input.EstablishedOn = DateTime.UtcNow.Date.AddDays(7);

            Assert.Contains(new VicariateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.EstablishmentDateInFuture);
        }

        [Fact]
        public void Update_WithoutId_Fails()
        {
            var valid = Valid();
            var input = new VicariateUpdateDTO { Name = valid.Name, VicarId = valid.VicarId, StartedOn = valid.StartedOn, EstablishedOn = valid.EstablishedOn, Mobile = valid.Mobile, Email = valid.Email };

            Assert.Equal(DioceseMessages.VicariateIdRequired, Assert.Single(new VicariateUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_FailsWithTheSharedMessage()
        {
            var result = new VicariateQueryDTOValidator().Validate(new VicariateQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ValidationMessages.PageSizeInvalid);
        }
    }
}
