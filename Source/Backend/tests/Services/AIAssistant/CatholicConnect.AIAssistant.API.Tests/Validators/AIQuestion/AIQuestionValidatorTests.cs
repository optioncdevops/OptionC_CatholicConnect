namespace CatholicConnect.AIAssistant.API.Tests.Validators.AIQuestion
{
    /// <summary>
    /// Tests for the top questions validators: the list filters and the sort whitelist, and the identifiers of a read, a promote and a dismiss.
    /// </summary>
    public class AIQuestionValidatorTests
    {
        private static List<string> Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>
        /// The list query accepts every filter within its allowed values and each sort column of the whitelist, and refuses anything else.
        /// </summary>
        /// <param name="sort">The sort column.</param>
        [Theory]
        [InlineData("AskCount")]
        [InlineData("LastAskedAt")]
        [InlineData("FaqHitCount")]
        [InlineData("ModelAnswerCount")]
        public void Query_AllowedSortColumns_AreValid(string sort)
        {
            var query = new AIQuestionQueryDTO { PortalCode = "parish", RoutePath = "/families", Language = "en", NotPromoted = true, IncludeDismissed = false, SortBy = sort };

            Assert.True(new AIQuestionQueryDTOValidator().Validate(query).IsValid);
        }

        /// <summary>
        /// A portal, a page route, a language or a sort column outside the allowed values is refused with its message.
        /// </summary>
        [Fact]
        public void Query_BadValues_AreRefused()
        {
            var validator = new AIQuestionQueryDTOValidator();

            Assert.True(validator.Validate(new AIQuestionQueryDTO()).IsValid);
            Assert.Contains(AIQuestionMessages.PortalInvalid, Messages(validator.Validate(new AIQuestionQueryDTO { PortalCode = "x" })));
            Assert.Contains(AIQuestionMessages.LanguageInvalid, Messages(validator.Validate(new AIQuestionQueryDTO { Language = "xx" })));
            Assert.Contains(AIQuestionMessages.RoutePathInvalid, Messages(validator.Validate(new AIQuestionQueryDTO { RoutePath = "nope" })));
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new AIQuestionQueryDTO { SortBy = "SampleQuestion" })));
            Assert.False(validator.Validate(new AIQuestionQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        /// <summary>
        /// The identifier of one question, in a read, a promote or a dismiss, must be positive.
        /// </summary>
        [Fact]
        public void Id_MustBePositive()
        {
            Assert.True(new AIQuestionIdDTOValidator().Validate(new AIQuestionIdDTO { Id = 5 }).IsValid);
            Assert.Contains(AIQuestionMessages.IdRequired, Messages(new AIQuestionIdDTOValidator().Validate(new AIQuestionIdDTO { Id = 0 })));
            Assert.True(new AIQuestionDismissDTOValidator().Validate(new AIQuestionDismissDTO { Id = 5, IsDismissed = false }).IsValid);
            Assert.Contains(AIQuestionMessages.IdRequired, Messages(new AIQuestionDismissDTOValidator().Validate(new AIQuestionDismissDTO { Id = -1 })));
        }

        /// <summary>
        /// A dismiss hides the question by default and can restore it.
        /// </summary>
        [Fact]
        public void Dismiss_DefaultsToHidingTheQuestion()
        {
            Assert.True(new AIQuestionDismissDTO().IsDismissed);
        }
    }
}
