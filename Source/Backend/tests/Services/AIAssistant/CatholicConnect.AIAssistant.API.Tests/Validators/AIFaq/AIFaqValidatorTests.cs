namespace CatholicConnect.AIAssistant.API.Tests.Validators.AIFaq
{
    /// <summary>
    /// Tests for the FAQ validators: the list filters and sort whitelist, the shared entry rules (language en or es, a page route that is a path, the question 1 to 300 characters with at least one word and no sign of
    /// personal data, the answer 1 to 4000 characters, the estimate, at most 20 phrases within their limits), the portal of an add, the identifiers and the statuses.
    /// </summary>
    public class AIFaqValidatorTests
    {
        private static AIFaqDTO ValidAdd()
        {
            return new AIFaqDTO { PortalCode = "diocese", RoutePath = "/families", Language = "en", QuestionText = "How do I add a family?", AnswerText = "Open Families and choose Add.", EstimatedTokensSaved = 600, Phrases = ["Add family", "Register a family"] };
        }

        private static List<string> Messages(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>
        /// A complete entry is valid, and so is one for every page (no route), with no estimate, no phrases and a Spanish question with accents and the inverted marks.
        /// </summary>
        [Fact]
        public void Add_ValidEntries_AreValid()
        {
            var validator = new AIFaqDTOValidator();
            var everyPage = new AIFaqDTO { PortalCode = "parish", Language = "es", QuestionText = "¿Cómo agrego una familia?", AnswerText = "Abra Familias y elija Agregar." };

            Assert.True(validator.Validate(ValidAdd()).IsValid);
            Assert.True(validator.Validate(everyPage).IsValid);
        }

        /// <summary>
        /// The portal must be one of the portals of the knowledge catalog, and the language en or es.
        /// </summary>
        /// <param name="portal">The portal sent.</param>
        /// <param name="language">The language sent.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("", "en", "Select a valid portal.")]
        [InlineData("nowhere", "en", "Select a valid portal.")]
        [InlineData("DIOCESE", "en", "Select a valid portal.")]
        [InlineData("diocese", "", "Select a valid language.")]
        [InlineData("diocese", "fr", "Select a valid language.")]
        [InlineData("diocese", "EN", "Select a valid language.")]
        public void Add_BadPortalOrLanguage_IsRefused(string portal, string language, string message)
        {
            var input = ValidAdd();
            input.PortalCode = portal;
            input.Language = language;

            Assert.Contains(message, Messages(new AIFaqDTOValidator().Validate(input)));
        }

        /// <summary>
        /// The page route is empty or a path: it starts with a slash, has no white space or control character and is at most 200 characters.
        /// </summary>
        /// <param name="route">The route sent.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData(null, true)]
        [InlineData("", true)]
        [InlineData("/families", true)]
        [InlineData("/families/details", true)]
        [InlineData("families", false)]
        [InlineData("/fam ilies", false)]
        [InlineData("/fam\tilies", false)]
        [InlineData("http://x", false)]
        public void Add_PageRoute_MustBeAPath(string? route, bool valid)
        {
            var input = ValidAdd();
            input.RoutePath = route;

            Assert.Equal(valid, new AIFaqDTOValidator().Validate(input).IsValid);
        }

        /// <summary>
        /// A route longer than 200 characters is refused.
        /// </summary>
        [Fact]
        public void Add_RouteTooLong_IsRefused()
        {
            var input = ValidAdd();
            input.RoutePath = "/" + new string('a', 200);

            Assert.Contains(AIFaqMessages.RoutePathInvalid, Messages(new AIFaqDTOValidator().Validate(input)));
        }

        /// <summary>
        /// The question is required, at most 300 characters, free of control characters, has at least one word, and shows no sign of personal data (an e-mail address, a phone number, a long number).
        /// </summary>
        /// <param name="question">The question sent.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("", "Enter the question.")]
        [InlineData("   ", "Enter the question.")]
        [InlineData("how do I add\na family", "The question must not contain line breaks or other control characters.")]
        [InlineData("how do I add\u0007 a family", "The question must not contain line breaks or other control characters.")]
        [InlineData("¿?!", "The question must contain at least one word.")]
        [InlineData("Email john@example.com the steps", "The question must not contain an e-mail address, a phone number or other personal data.")]
        [InlineData("Call 555-123-4567", "The question must not contain an e-mail address, a phone number or other personal data.")]
        public void Add_BadQuestion_IsRefused(string question, string message)
        {
            var input = ValidAdd();
            input.QuestionText = question;

            Assert.Contains(message, Messages(new AIFaqDTOValidator().Validate(input)));
        }

        /// <summary>
        /// The question limit is 300 characters: 300 is fine, 301 is refused.
        /// </summary>
        [Fact]
        public void Add_QuestionLimit_Is300Characters()
        {
            var input = ValidAdd();
            input.QuestionText = new string('a', 300);
            Assert.True(new AIFaqDTOValidator().Validate(input).IsValid);

            input.QuestionText = new string('a', 301);
            Assert.Contains(AIFaqMessages.QuestionTooLong, Messages(new AIFaqDTOValidator().Validate(input)));
        }

        /// <summary>
        /// The answer is required and at most 4000 characters; it may hold line breaks and tabs but no other control character.
        /// </summary>
        [Fact]
        public void Add_Answer_Rules()
        {
            var validator = new AIFaqDTOValidator();
            var input = ValidAdd();

            input.AnswerText = "Step 1.\nStep 2.\r\n\tStep 3.";
            Assert.True(validator.Validate(input).IsValid);
            input.AnswerText = "";
            Assert.Contains(AIFaqMessages.AnswerRequired, Messages(validator.Validate(input)));
            input.AnswerText = "   ";
            Assert.Contains(AIFaqMessages.AnswerRequired, Messages(validator.Validate(input)));
            input.AnswerText = new string('a', 4000);
            Assert.True(validator.Validate(input).IsValid);
            input.AnswerText = new string('a', 4001);
            Assert.Contains(AIFaqMessages.AnswerTooLong, Messages(validator.Validate(input)));
            input.AnswerText = "bad \u0007 answer";
            Assert.Contains(AIFaqMessages.AnswerInvalidCharacters, Messages(validator.Validate(input)));
        }

        /// <summary>
        /// The token estimate is optional and between 0 and 100000.
        /// </summary>
        /// <param name="estimate">The estimate sent.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData(null, true)]
        [InlineData(0, true)]
        [InlineData(600, true)]
        [InlineData(100000, true)]
        [InlineData(-1, false)]
        [InlineData(100001, false)]
        public void Add_Estimate_Range(int? estimate, bool valid)
        {
            var input = ValidAdd();
            input.EstimatedTokensSaved = estimate;

            Assert.Equal(valid, new AIFaqDTOValidator().Validate(input).IsValid);
        }

        /// <summary>
        /// At most 20 other phrases: 20 are fine, 21 are refused; each phrase is held to the limit and the rules of the question (a blank phrase is ignored).
        /// </summary>
        [Fact]
        public void Add_Phrases_Rules()
        {
            var validator = new AIFaqDTOValidator();
            var input = ValidAdd();

            input.Phrases = [.. Enumerable.Range(1, 20).Select(index => "phrase " + index)];
            Assert.True(validator.Validate(input).IsValid);
            input.Phrases = [.. Enumerable.Range(1, 21).Select(index => "phrase " + index)];
            Assert.Contains(AIFaqMessages.TooManyPhrases, Messages(validator.Validate(input)));
            input.Phrases = ["", "   ", "fine phrase"];
            Assert.True(validator.Validate(input).IsValid);
            input.Phrases = [new string('b', 301)];
            Assert.Contains(AIFaqMessages.PhraseTooLong, Messages(validator.Validate(input)));
            input.Phrases = ["two\nlines"];
            Assert.Contains(AIFaqMessages.QuestionInvalidCharacters, Messages(validator.Validate(input)));
            input.Phrases = ["???"];
            Assert.Contains(AIFaqMessages.QuestionNoWords, Messages(validator.Validate(input)));
            input.Phrases = ["write to a@b.org"];
            Assert.Contains(AIFaqMessages.QuestionPersonalData, Messages(validator.Validate(input)));
        }

        /// <summary>
        /// An update has the same rules as an add and needs a positive identifier; it has no portal.
        /// </summary>
        [Fact]
        public void Update_SharedRulesAndAPositiveId()
        {
            var validator = new AIFaqUpdateDTOValidator();
            var valid = new AIFaqUpdateDTO { Id = 1, Language = "en", QuestionText = "How do I add a family?", AnswerText = "Open Families." };

            Assert.True(validator.Validate(valid).IsValid);
            valid.Id = 0;
            Assert.Contains(AIFaqMessages.IdRequired, Messages(validator.Validate(valid)));
            valid.Id = 1;
            valid.Language = "xx";
            Assert.Contains(AIFaqMessages.LanguageInvalid, Messages(validator.Validate(valid)));
        }

        /// <summary>
        /// The status action needs a positive identifier and a status of 1 to 4.
        /// </summary>
        /// <param name="id">The identifier sent.</param>
        /// <param name="status">The status sent.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData(1, 1, true)]
        [InlineData(1, 2, true)]
        [InlineData(1, 3, true)]
        [InlineData(1, 4, true)]
        [InlineData(0, 2, false)]
        [InlineData(1, 0, false)]
        [InlineData(1, 5, false)]
        [InlineData(1, -1, false)]
        public void Status_IdAndStatus(int id, int status, bool valid)
        {
            Assert.Equal(valid, new AIFaqStatusDTOValidator().Validate(new AIFaqStatusDTO { Id = id, Status = status }).IsValid);
        }

        /// <summary>
        /// The identifier of one entry must be positive.
        /// </summary>
        [Fact]
        public void Id_MustBePositive()
        {
            var validator = new AIFaqIdDTOValidator();

            Assert.True(validator.Validate(new AIFaqIdDTO { Id = 3 }).IsValid);
            Assert.Contains(AIFaqMessages.IdRequired, Messages(validator.Validate(new AIFaqIdDTO { Id = 0 })));
        }

        /// <summary>
        /// The list query accepts every filter within its allowed values and a sort column of the whitelist, and refuses anything else (a sort column is never free text).
        /// </summary>
        [Fact]
        public void Query_FiltersAndSort_AreValidated()
        {
            var validator = new AIFaqQueryDTOValidator();

            Assert.True(validator.Validate(new AIFaqQueryDTO { PortalCode = "diocese", RoutePath = "/families", Language = "es", Status = 2, SortBy = "HitCount", SortDescending = true }).IsValid);
            Assert.True(validator.Validate(new AIFaqQueryDTO()).IsValid);
            Assert.Contains(AIFaqMessages.PortalInvalid, Messages(validator.Validate(new AIFaqQueryDTO { PortalCode = "x" })));
            Assert.Contains(AIFaqMessages.LanguageInvalid, Messages(validator.Validate(new AIFaqQueryDTO { Language = "xx" })));
            Assert.Contains(AIFaqMessages.StatusInvalid, Messages(validator.Validate(new AIFaqQueryDTO { Status = 9 })));
            Assert.Contains(AIFaqMessages.RoutePathInvalid, Messages(validator.Validate(new AIFaqQueryDTO { RoutePath = "nope" })));
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(validator.Validate(new AIFaqQueryDTO { SortBy = "Id; DROP TABLE" })));
        }

        /// <summary>
        /// The list query uses the shared paging rules: page and page size within the range.
        /// </summary>
        [Fact]
        public void Query_PagingRules_Apply()
        {
            var validator = new AIFaqQueryDTOValidator();

            Assert.False(validator.Validate(new AIFaqQueryDTO { PageNumber = 0 }).IsValid);
            Assert.False(validator.Validate(new AIFaqQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
            Assert.True(validator.Validate(new AIFaqQueryDTO { PageNumber = 2, PageSize = 50, Search = "how" }).IsValid);
        }
    }
}
