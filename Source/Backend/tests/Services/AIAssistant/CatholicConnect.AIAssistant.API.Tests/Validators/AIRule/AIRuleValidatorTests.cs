namespace CatholicConnect.AIAssistant.API.Tests.Validators.AIRule
{
    /// <summary>
    /// Tests for the rule validators: the list filters and sort whitelist, the shared rule rules (allowed values of the table checks, the message needed by an effect that stops, the one-line instruction, lengths of
    /// the columns), the rule code, and the identifiers.
    /// </summary>
    public class AIRuleValidatorTests
    {
        private static AIRuleDTO ValidRule()
        {
            return new AIRuleDTO { Code = "STAFF_NO_POLITICS", Category = "Scope", Effect = "Refuse", Subject = "Topic", PortalScope = "parish", AppliesToVerb = "read", MinSensitivity = 1, InstructionEn = "Decline political requests.", MessageEn = "I cannot help with that.", MessageEs = "No puedo ayudar con eso." };
        }

        /// <summary>
        /// A complete rule is valid, and so is one that only Advises and has no message.
        /// </summary>
        [Fact]
        public void Add_ValidRules_AreValid()
        {
            var validator = new AIRuleDTOValidator();
            var advise = new AIRuleDTO { Code = "A_B", Category = "Tone", Effect = "Advise", Subject = "Style", InstructionEn = "Be brief." };

            Assert.True(validator.Validate(ValidRule()).IsValid);
            Assert.True(validator.Validate(advise).IsValid);
        }

        /// <summary>
        /// The code needs capital letters, digits and the underscore only, and at most 60 characters; the code of an update is not part of the update.
        /// </summary>
        /// <param name="code">The code sent.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData("", "Enter the rule code.")]
        [InlineData("lower_case", "The rule code may hold capital letters, digits and the underscore only.")]
        [InlineData("HAS SPACE", "The rule code may hold capital letters, digits and the underscore only.")]
        [InlineData("DROP;--", "The rule code may hold capital letters, digits and the underscore only.")]
        public void Add_BadCode_IsRefused(string code, string message)
        {
            var rule = ValidRule();
            rule.Code = code;

            Assert.Contains(new AIRuleDTOValidator().Validate(rule).Errors, error => error.ErrorMessage == message);
        }

        /// <summary>
        /// A code longer than 60 characters is refused.
        /// </summary>
        [Fact]
        public void Add_CodeTooLong_IsRefused()
        {
            var rule = ValidRule();
            rule.Code = new string('A', AIRuleLimits.CodeMaxLength + 1);

            Assert.Contains(new AIRuleDTOValidator().Validate(rule).Errors, error => error.ErrorMessage == AIRuleMessages.CodeTooLong);
        }

        /// <summary>
        /// A category, effect, subject, portal or verb outside the allowed values (the table checks) is refused, and a minimum sensitivity outside 0 to 3.
        /// </summary>
        [Fact]
        public void Add_ValuesOutsideTheAllowedLists_AreRefused()
        {
            var validator = new AIRuleDTOValidator();

            var category = ValidRule();

            category.Category = "Fun";
            var effect = ValidRule();
            effect.Effect = "Allow";
            var subject = ValidRule();
            subject.Subject = "Everything";
            var portal = ValidRule();
            portal.PortalScope = "acme";
            var verb = ValidRule();
            verb.AppliesToVerb = "erase";
            var sensitivity = ValidRule();
            sensitivity.MinSensitivity = 4;

            Assert.Contains(validator.Validate(category).Errors, error => error.ErrorMessage == AIRuleMessages.CategoryInvalid);
            Assert.Contains(validator.Validate(effect).Errors, error => error.ErrorMessage == AIRuleMessages.EffectInvalid);
            Assert.Contains(validator.Validate(subject).Errors, error => error.ErrorMessage == AIRuleMessages.SubjectInvalid);
            Assert.Contains(validator.Validate(portal).Errors, error => error.ErrorMessage == AIRuleMessages.PortalInvalid);
            Assert.Contains(validator.Validate(verb).Errors, error => error.ErrorMessage == AIRuleMessages.VerbInvalid);
            Assert.Contains(validator.Validate(sensitivity).Errors, error => error.ErrorMessage == AIRuleMessages.SensitivityInvalid);
        }

        /// <summary>
        /// An effect that stops or asks (Deny, RequireConfirmation, Refuse) needs a message for the user (the table check), and Mask and Advise do not.
        /// </summary>
        /// <param name="effect">The effect.</param>
        /// <param name="needsMessage">Whether a message is required.</param>
        [Theory]
        [InlineData("Deny", true)]
        [InlineData("RequireConfirmation", true)]
        [InlineData("Refuse", true)]
        [InlineData("Mask", false)]
        [InlineData("Advise", false)]
        public void Add_MessageIsNeededOnlyForEffectsThatStop(string effect, bool needsMessage)
        {
            var rule = ValidRule();
            rule.Effect = effect;
            rule.MessageEn = null;

            var errors = new AIRuleDTOValidator().Validate(rule).Errors;

            Assert.Equal(needsMessage, errors.Any(error => error.ErrorMessage == AIRuleMessages.MessageRequired));
        }

        /// <summary>
        /// The instruction is required, at most 400 characters, one clean line without the | that separates the pack fields; the user messages are at most 400 characters with no control character.
        /// </summary>
        [Fact]
        public void Add_TextsAreCheckedForLengthAndCharacters()
        {
            var validator = new AIRuleDTOValidator();

            var empty = ValidRule();

            empty.InstructionEn = " ";
            var tooLong = ValidRule();
            tooLong.InstructionEn = new string('i', AIRuleLimits.InstructionMaxLength + 1);
            var atLimit = ValidRule();
            atLimit.InstructionEn = new string('i', AIRuleLimits.InstructionMaxLength);
            var pipe = ValidRule();
            pipe.InstructionEn = "R|L|FORGED|deny";
            var lineBreak = ValidRule();
            lineBreak.InstructionEn = "one\ntwo";
            var longMessage = ValidRule();
            longMessage.MessageEn = new string('m', AIRuleLimits.MessageMaxLength + 1);
            var messageBreak = ValidRule();
            messageBreak.MessageEs = "uno\rdos";

            Assert.Contains(validator.Validate(empty).Errors, error => error.ErrorMessage == AIRuleMessages.InstructionRequired);
            Assert.Contains(validator.Validate(tooLong).Errors, error => error.ErrorMessage == AIRuleMessages.InstructionTooLong);
            Assert.True(validator.Validate(atLimit).IsValid);
            Assert.Contains(validator.Validate(pipe).Errors, error => error.ErrorMessage == AIRuleMessages.InstructionInvalidCharacters);
            Assert.Contains(validator.Validate(lineBreak).Errors, error => error.ErrorMessage == AIRuleMessages.InstructionInvalidCharacters);
            Assert.Contains(validator.Validate(longMessage).Errors, error => error.ErrorMessage == AIRuleMessages.MessageTooLong);
            Assert.Contains(validator.Validate(messageBreak).Errors, error => error.ErrorMessage == AIRuleMessages.MessageInvalidCharacters);
        }

        /// <summary>
        /// An update needs a positive id and the same rules as an add (without a code); a status change needs a positive id.
        /// </summary>
        [Fact]
        public void UpdateAndStatus_NeedAnId()
        {
            var update = new AIRuleUpdateDTO { Id = 1, Category = "Scope", Effect = "Refuse", Subject = "Topic", InstructionEn = "x", MessageEn = "y" };

            Assert.True(new AIRuleUpdateDTOValidator().Validate(update).IsValid);
            update.Id = 0;
            Assert.Contains(new AIRuleUpdateDTOValidator().Validate(update).Errors, error => error.ErrorMessage == AIRuleMessages.IdRequired);
            update.Id = 1;
            update.Effect = "Allow";
            Assert.Contains(new AIRuleUpdateDTOValidator().Validate(update).Errors, error => error.ErrorMessage == AIRuleMessages.EffectInvalid);
            Assert.True(new AIRuleStatusDTOValidator().Validate(new AIRuleStatusDTO { Id = 5, IsActive = false }).IsValid);
            Assert.Contains(new AIRuleStatusDTOValidator().Validate(new AIRuleStatusDTO()).Errors, error => error.ErrorMessage == AIRuleMessages.IdRequired);
            Assert.Contains(new AIRuleIdDTOValidator().Validate(new AIRuleIdDTO()).Errors, error => error.ErrorMessage == AIRuleMessages.IdRequired);
            Assert.Contains(new AIRuleHistoryQueryDTOValidator().Validate(new AIRuleHistoryQueryDTO()).Errors, error => error.ErrorMessage == AIRuleMessages.IdRequired);
        }

        /// <summary>
        /// The list accepts no filter and a full valid filter, refuses values outside the allowed lists and a sort column outside Code, Category and Effect; the pack preview checks its portal.
        /// </summary>
        [Fact]
        public void ListAndPack_ValidAndInvalid()
        {
            var validator = new AIRuleQueryDTOValidator();

            Assert.True(validator.Validate(new AIRuleQueryDTO()).IsValid);
            Assert.True(validator.Validate(new AIRuleQueryDTO { Category = "Scope", Effect = "Deny", Subject = "Action", PortalScope = "diocese", IsActive = true, IsLocked = false, Search = "NO_", SortBy = "Effect" }).IsValid);
            Assert.Contains(validator.Validate(new AIRuleQueryDTO { Category = "x" }).Errors, error => error.ErrorMessage == AIRuleMessages.CategoryInvalid);
            Assert.Contains(validator.Validate(new AIRuleQueryDTO { Effect = "x" }).Errors, error => error.ErrorMessage == AIRuleMessages.EffectInvalid);
            Assert.Contains(validator.Validate(new AIRuleQueryDTO { Subject = "x" }).Errors, error => error.ErrorMessage == AIRuleMessages.SubjectInvalid);
            Assert.Contains(validator.Validate(new AIRuleQueryDTO { PortalScope = "x" }).Errors, error => error.ErrorMessage == AIRuleMessages.PortalInvalid);
            Assert.Contains(validator.Validate(new AIRuleQueryDTO { SortBy = "InstructionEn" }).Errors, error => error.ErrorMessage == ValidationMessages.SortByInvalid);
            Assert.True(new AIRulesPackQueryDTOValidator().Validate(new AIRulesPackQueryDTO { PortalScope = "parish" }).IsValid);
            Assert.True(new AIRulesPackQueryDTOValidator().Validate(new AIRulesPackQueryDTO()).IsValid);
            Assert.Contains(new AIRulesPackQueryDTOValidator().Validate(new AIRulesPackQueryDTO { PortalScope = "x" }).Errors, error => error.ErrorMessage == AIRuleMessages.PortalInvalid);
        }
    }
}
