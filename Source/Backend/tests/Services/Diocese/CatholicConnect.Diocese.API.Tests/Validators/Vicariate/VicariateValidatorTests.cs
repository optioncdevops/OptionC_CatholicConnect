namespace CatholicConnect.Diocese.API.Tests.Validators.Vicariate
{
    /// <summary>
    /// Tests for <see cref="VicariateDTOValidator"/>, <see cref="VicariateUpdateDTOValidator"/>, <see cref="VicariateParishDTOValidator"/> and <see cref="VicariateQueryDTOValidator"/>:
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

        /// <summary>A mobile that fits the mask but cannot exist, and a landline that cannot exist, are refused; real numbers pass.</summary>
        /// <param name="number">The typed number.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("(000) 000-0000", false)]
        [InlineData("(123) 456-7890", false)]
        [InlineData("(415) 555-2671", true)]
        public void Add_MobileAndLandline_FollowTheUsNumberRule(string number, bool valid)
        {
            var input = Valid();
            input.Mobile = number;
            input.Landline = number;

            var messages = new VicariateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Equal(valid, !messages.Contains(DioceseMessages.PhoneNumberImpossible.Replace("{PropertyName}", "Mobile")));
            Assert.Equal(valid, !messages.Contains(DioceseMessages.PhoneNumberImpossible.Replace("{PropertyName}", "Landline")));
        }

        /// <summary>The name refuses an HTML tag.</summary>
        [Fact]
        public void Add_NameWithHtml_Fails()
        {
            var input = Valid();
            input.Name = "<b>North</b>";

            Assert.Contains(new VicariateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Name"));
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

        [Fact]
        public void Add_WithoutVicarGeneral_FailsWithTheRequiredMessage()
        {
            var input = Valid();
            input.VicarId = null;

            Assert.Contains(new VicariateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.VicarRequired);
        }

        [Fact]
        public void Add_VicarGeneralNotPositive_FailsWithTheVicarMessage()
        {
            var input = Valid();
            input.VicarId = 0;

            Assert.Contains(new VicariateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.VicarInvalid);
        }

        [Fact]
        public void AddParishes_CompleteBody_IsValid()
        {
            Assert.True(new VicariateParishDTOValidator().Validate(new VicariateParishDTO { VicariateId = 5, ParishIds = [11, 12] }).IsValid);
        }

        [Fact]
        public void AddParishes_WithoutVicariate_Fails()
        {
            var result = new VicariateParishDTOValidator().Validate(new VicariateParishDTO { ParishIds = [11] });

            Assert.Equal(DioceseMessages.VicariateIdRequired, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void AddParishes_WithoutParish_Fails()
        {
            var result = new VicariateParishDTOValidator().Validate(new VicariateParishDTO { VicariateId = 5 });

            Assert.Equal(DioceseMessages.VicariateParishesRequired, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void AddParishes_ParishIdNotPositive_Fails()
        {
            var result = new VicariateParishDTOValidator().Validate(new VicariateParishDTO { VicariateId = 5, ParishIds = [11, 0] });

            Assert.Equal(DioceseMessages.VicariateParishIdInvalid, Assert.Single(result.Errors).ErrorMessage);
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

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void Name_WithMarkup_FailsWithTheHtmlMessage(string value)
        {
            var input = Valid();
            input.Name = value;

            string[] messages = [.. new VicariateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(messages, message => message.EndsWith(" Must Not Contain HTML Tags.", StringComparison.Ordinal));
        }
    }
}
