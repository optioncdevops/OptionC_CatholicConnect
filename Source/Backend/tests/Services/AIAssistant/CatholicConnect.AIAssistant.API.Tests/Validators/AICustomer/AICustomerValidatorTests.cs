namespace CatholicConnect.AIAssistant.API.Tests.Validators.AICustomer
{
    /// <summary>
    /// Tests for the AI Customer validators: the add and edit forms, the key, the list query and the users inputs. Each refusal checks the exact catalog text.
    /// </summary>
    public class AICustomerValidatorTests
    {
        private static AICustomerDTO ValidDioceseInput()
        {
            return new AICustomerDTO { TenantType = AIAssistantTenantType.Diocese, DioceseId = 1 };
        }

        /// <summary>
        /// A diocese account with its diocese is valid.
        /// </summary>
        [Fact]
        public void Add_DioceseWithDiocese_IsValid()
        {
            Assert.True(new AICustomerDTOValidator().Validate(ValidDioceseInput()).IsValid);
        }

        /// <summary>
        /// A parish account with its parish is valid; the diocese is taken from the parish by the procedure.
        /// </summary>
        [Fact]
        public void Add_ParishWithParish_IsValid()
        {
            Assert.True(new AICustomerDTOValidator().Validate(new AICustomerDTO { TenantType = AIAssistantTenantType.Parish, ParishId = 11 }).IsValid);
        }

        /// <summary>
        /// An unknown kind of customer is refused.
        /// </summary>
        [Fact]
        public void Add_UnknownTenantType_IsRefused()
        {
            var result = new AICustomerDTOValidator().Validate(new AICustomerDTO { TenantType = 3, DioceseId = 1 });

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerMessages.TenantTypeInvalid);
        }

        /// <summary>
        /// A diocese account without a diocese is refused.
        /// </summary>
        [Fact]
        public void Add_DioceseWithoutDiocese_IsRefused()
        {
            var result = new AICustomerDTOValidator().Validate(new AICustomerDTO { TenantType = AIAssistantTenantType.Diocese });

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerMessages.DioceseRequired);
        }

        /// <summary>
        /// A parish account without a parish is refused.
        /// </summary>
        [Fact]
        public void Add_ParishWithoutParish_IsRefused()
        {
            var result = new AICustomerDTOValidator().Validate(new AICustomerDTO { TenantType = AIAssistantTenantType.Parish, DioceseId = 1 });

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerMessages.ParishRequired);
        }

        /// <summary>
        /// A language other than en, es or auto is refused.
        /// </summary>
        [Fact]
        public void Add_UnknownLanguage_IsRefused()
        {
            var input = ValidDioceseInput();
            input.DefaultLanguage = "fr";

            var result = new AICustomerDTOValidator().Validate(input);

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerMessages.LanguageInvalid);
        }

        /// <summary>
        /// A key mode other than the platform key or the client key is refused.
        /// </summary>
        [Fact]
        public void Add_UnknownKeyMode_IsRefused()
        {
            var input = ValidDioceseInput();
            input.KeyMode = 3;

            var result = new AICustomerDTOValidator().Validate(input);

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerMessages.KeyModeInvalid);
        }

        /// <summary>
        /// A text longer than its column is refused (the assistant name, the greeting, the tone and the support text).
        /// </summary>
        [Fact]
        public void Add_TooLongTexts_AreRefused()
        {
            var input = ValidDioceseInput();
            input.AssistantName = new string('a', AICustomerLimits.AssistantNameMaxLength + 1);
            input.Greeting = new string('g', AICustomerLimits.GreetingMaxLength + 1);
            input.Tone = new string('t', AICustomerLimits.ToneMaxLength + 1);
            input.SupportContactTextEs = new string('s', AICustomerLimits.SupportTextMaxLength + 1);

            var result = new AICustomerBaseDTOValidator().Validate(input);

            Assert.Equal(4, result.Errors.Count);
        }

        /// <summary>
        /// The consent record is saved whole or not at all: a version without the person and the date is refused, all three together are valid.
        /// </summary>
        [Fact]
        public void Add_ConsentInPart_IsRefusedAndWhole_IsValid()
        {
            var part = ValidDioceseInput();
            part.DataPolicyVersion = "v1";
            var whole = ValidDioceseInput();
            whole.DataPolicyVersion = "v1";
            whole.AcceptedByName = "Fr Test";
            whole.AcceptedOn = new DateTime(2026, 12, 1);

            Assert.Contains(new AICustomerDTOValidator().Validate(part).Errors, error => error.ErrorMessage == AICustomerMessages.ConsentIncomplete);
            Assert.True(new AICustomerDTOValidator().Validate(whole).IsValid);
        }

        /// <summary>
        /// The edit form needs a positive identifier.
        /// </summary>
        [Fact]
        public void Update_WithoutId_IsRefused()
        {
            var result = new AICustomerUpdateDTOValidator().Validate(new AICustomerUpdateDTO());

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerMessages.IdRequired);
            Assert.True(new AICustomerUpdateDTOValidator().Validate(new AICustomerUpdateDTO { Id = 3 }).IsValid);
        }

        /// <summary>
        /// The key needs a positive identifier.
        /// </summary>
        [Fact]
        public void Key_WithoutId_IsRefused()
        {
            Assert.Contains(new AICustomerKeyDTOValidator().Validate(new AICustomerKeyDTO()).Errors, error => error.ErrorMessage == AICustomerMessages.IdRequired);
            Assert.True(new AICustomerKeyDTOValidator().Validate(new AICustomerKeyDTO { Id = 1 }).IsValid);
        }

        /// <summary>
        /// The list query takes the shared paging rules and refuses a status outside 1 to 4 and an unknown kind.
        /// </summary>
        [Fact]
        public void Query_FiltersAreChecked()
        {
            var validator = new AICustomerQueryDTOValidator();

            Assert.True(validator.Validate(new AICustomerQueryDTO { TenantType = AIAssistantTenantType.Parish, Status = 2, DioceseId = 1 }).IsValid);
            Assert.Contains(validator.Validate(new AICustomerQueryDTO { Status = 5 }).Errors, error => error.ErrorMessage == AICustomerMessages.StatusInvalid);
            Assert.Contains(validator.Validate(new AICustomerQueryDTO { TenantType = 9 }).Errors, error => error.ErrorMessage == AICustomerMessages.TenantTypeInvalid);
            Assert.False(validator.Validate(new AICustomerQueryDTO { PageSize = 0 }).IsValid);
        }

        /// <summary>
        /// The user input needs an account, a user and a known language.
        /// </summary>
        [Fact]
        public void User_InputIsChecked()
        {
            var validator = new AICustomerUserDTOValidator();

            Assert.True(validator.Validate(new AICustomerUserDTO { AccountId = 1, UserId = 2, IsAllowed = true, Language = AIAssistantLanguage.Spanish }).IsValid);
            Assert.Contains(validator.Validate(new AICustomerUserDTO { UserId = 2 }).Errors, error => error.ErrorMessage == AICustomerMessages.IdRequired);
            Assert.Contains(validator.Validate(new AICustomerUserDTO { AccountId = 1 }).Errors, error => error.ErrorMessage == AICustomerMessages.UserRequired);
            Assert.Contains(validator.Validate(new AICustomerUserDTO { AccountId = 1, UserId = 2, Language = "auto" }).Errors, error => error.ErrorMessage == AICustomerMessages.LanguageInvalid);
        }

        /// <summary>
        /// The set of users needs an account, a bounded list and positive identifiers.
        /// </summary>
        [Fact]
        public void UserSet_InputIsChecked()
        {
            var validator = new AICustomerUserSetDTOValidator();

            Assert.True(validator.Validate(new AICustomerUserSetDTO { AccountId = 1, UserIds = [2, 3] }).IsValid);
            Assert.True(validator.Validate(new AICustomerUserSetDTO { AccountId = 1, UserIds = [] }).IsValid);
            Assert.Contains(validator.Validate(new AICustomerUserSetDTO { AccountId = 1, UserIds = [2, 0] }).Errors, error => error.ErrorMessage == AICustomerMessages.UserIdInvalid);
            Assert.Contains(validator.Validate(new AICustomerUserSetDTO { AccountId = 1, UserIds = [.. Enumerable.Range(1, AICustomerLimits.MaxUsersPerRequest + 1)] }).Errors, error => error.ErrorMessage == AICustomerMessages.TooManyUsers);
            Assert.Contains(validator.Validate(new AICustomerUserSetDTO { UserIds = [2] }).Errors, error => error.ErrorMessage == AICustomerMessages.IdRequired);
        }

        /// <summary>
        /// The user list query needs an account and a positive parish filter when one is sent.
        /// </summary>
        [Fact]
        public void UserQuery_InputIsChecked()
        {
            var validator = new AICustomerUserQueryDTOValidator();

            Assert.True(validator.Validate(new AICustomerUserQueryDTO { AccountId = 1, ParishId = 11, OnlyAllowed = true }).IsValid);
            Assert.Contains(validator.Validate(new AICustomerUserQueryDTO()).Errors, error => error.ErrorMessage == AICustomerMessages.IdRequired);
            Assert.Contains(validator.Validate(new AICustomerUserQueryDTO { AccountId = 1, ParishId = 0 }).Errors, error => error.ErrorMessage == AICustomerMessages.ParishRequired);
        }
    }
}
