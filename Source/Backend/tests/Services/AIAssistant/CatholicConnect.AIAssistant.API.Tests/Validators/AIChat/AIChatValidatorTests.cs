namespace CatholicConnect.AIAssistant.API.Tests.Validators.AIChat
{
    /// <summary>
    /// Tests for the validators of the portal chat and of the two staff calls to the provider: the message, route and conversation id rules, the conversation list query, the key test and the staff
    /// test message.
    /// </summary>
    public class AIChatValidatorTests
    {
        /// <summary>
        /// A normal message with a route and no conversation, and a message that continues a conversation, are valid; a line break and a tab are allowed.
        /// </summary>
        [Fact]
        public void Message_NormalInput_IsValid()
        {
            Assert.True(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = "How do I add a family?", RoutePath = "/families" }).IsValid);
            Assert.True(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { ConversationId = 12, Message = "Line one\nline\ttwo" }).IsValid);
        }

        /// <summary>
        /// An empty or blank message, one over 4000 characters and one with a control character are refused with their messages.
        /// </summary>
        [Fact]
        public void Message_BadText_IsRefused()
        {
            Assert.Contains(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = "" }).Errors, error => error.ErrorMessage == AIChatMessages.MessageRequired);
            Assert.Contains(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = "   " }).Errors, error => error.ErrorMessage == AIChatMessages.MessageRequired);
            Assert.Contains(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = new string('a', AIChatLimits.MessageMaxLength + 1) }).Errors, error => error.ErrorMessage == AIChatMessages.MessageTooLong);
            Assert.Contains(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = "hello\0world" }).Errors, error => error.ErrorMessage == AIChatMessages.MessageInvalidCharacters);
            Assert.True(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = new string('a', AIChatLimits.MessageMaxLength) }).IsValid);
        }

        /// <summary>
        /// The page route must be empty or a slash path with no white space, control character or more than 200 characters.
        /// </summary>
        /// <param name="route">The route.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("", true)]
        [InlineData("/families", true)]
        [InlineData("/families/new", true)]
        [InlineData("families", false)]
        [InlineData("/fam ilies", false)]
        [InlineData("https://evil.example/x", false)]
        [InlineData("/a\tb", false)]
        public void Message_RoutePath_FollowsTheRule(string route, bool valid)
        {
            var result = new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = "hi", RoutePath = route });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Contains(result.Errors, error => error.ErrorMessage == AIChatMessages.RoutePathInvalid);
            }
        }

        /// <summary>
        /// A route of more than 200 characters and a negative conversation id are refused.
        /// </summary>
        [Fact]
        public void Message_LongRouteAndNegativeConversation_AreRefused()
        {
            Assert.False(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = "hi", RoutePath = "/" + new string('a', AIChatLimits.RoutePathMaxLength) }).IsValid);
            Assert.Contains(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = "hi", ConversationId = -1 }).Errors, error => error.ErrorMessage == AIChatMessages.ConversationIdInvalid);
        }

        /// <summary>
        /// The message DTO has no field for the diocese, parish or user: the tenant comes from the token, never from the request.
        /// </summary>
        [Fact]
        public void MessageInput_HasNoTenantOrUserField()
        {
            string[] names = [.. typeof(AIChatMessageDTO).GetProperties().Select(property => property.Name)];

            Assert.Equal(["ConversationId", "Message", "ModelId", "RoutePath"], names.Order());
        }

        /// <summary>
        /// The conversation key must be positive.
        /// </summary>
        [Fact]
        public void ConversationKey_MustBePositive()
        {
            Assert.True(new AIChatConversationKeyDTOValidator().Validate(new AIChatConversationKeyDTO { Id = 3 }).IsValid);
            Assert.Contains(new AIChatConversationKeyDTOValidator().Validate(new AIChatConversationKeyDTO { Id = 0 }).Errors, error => error.ErrorMessage == AIChatMessages.ConversationIdInvalid);
        }

        /// <summary>
        /// The list accepts the default paging and LastMessageAt as the sort column, and refuses any other column and a page size out of range.
        /// </summary>
        [Fact]
        public void ConversationQuery_PagingAndSort_FollowTheRules()
        {
            Assert.True(new AIChatConversationQueryDTOValidator().Validate(new AIChatConversationQueryDTO()).IsValid);
            Assert.True(new AIChatConversationQueryDTOValidator().Validate(new AIChatConversationQueryDTO { SortBy = "lastmessageat" }).IsValid);
            Assert.Contains(new AIChatConversationQueryDTOValidator().Validate(new AIChatConversationQueryDTO { SortBy = "Title" }).Errors, error => error.ErrorMessage == ValidationMessages.SortByInvalid);
            Assert.False(new AIChatConversationQueryDTOValidator().Validate(new AIChatConversationQueryDTO { PageSize = 0 }).IsValid);
        }

        /// <summary>
        /// The key test needs a positive key id.
        /// </summary>
        [Fact]
        public void KeyTest_MustNameAKey()
        {
            Assert.True(new AIKeyTestDTOValidator().Validate(new AIKeyTestDTO { Id = 4 }).IsValid);
            Assert.Contains(new AIKeyTestDTOValidator().Validate(new AIKeyTestDTO { Id = 0 }).Errors, error => error.ErrorMessage == AICustomerKeyMessages.KeyIdRequired);
        }

        /// <summary>
        /// The staff test message needs a positive customer; the message is optional, at most 500 characters and free of control characters.
        /// </summary>
        [Fact]
        public void TestMessage_CustomerAndText_FollowTheRules()
        {
            Assert.True(new AICustomerTestMessageDTOValidator().Validate(new AICustomerTestMessageDTO { AccountId = 2 }).IsValid);
            Assert.True(new AICustomerTestMessageDTOValidator().Validate(new AICustomerTestMessageDTO { AccountId = 2, Message = "hello" }).IsValid);
            Assert.Contains(new AICustomerTestMessageDTOValidator().Validate(new AICustomerTestMessageDTO { AccountId = 0 }).Errors, error => error.ErrorMessage == AICustomerMessages.IdRequired);
            Assert.Contains(new AICustomerTestMessageDTOValidator().Validate(new AICustomerTestMessageDTO { AccountId = 2, Message = new string('a', AIChatLimits.TestMessageMaxLength + 1) }).Errors, error => error.ErrorMessage == AIKeyTestMessages.TestMessageTooLong);
            Assert.Contains(new AICustomerTestMessageDTOValidator().Validate(new AICustomerTestMessageDTO { AccountId = 2, Message = "a\0b" }).Errors, error => error.ErrorMessage == AIChatMessages.MessageInvalidCharacters);
        }
        /// <summary>
        /// The optional model id of a message and of a conversation start is positive when present: none, and a positive id, are valid; zero and a negative id are refused with the catalog text.
        /// </summary>
        [Fact]
        public void ModelId_OptionalAndPositive_ForMessageAndStart()
        {
            Assert.True(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = "Hi", ModelId = null }).IsValid);
            Assert.True(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = "Hi", ModelId = 4 }).IsValid);
            Assert.Contains(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = "Hi", ModelId = 0 }).Errors, error => error.ErrorMessage == AIChatMessages.ModelIdInvalid);
            Assert.Contains(new AIChatMessageDTOValidator().Validate(new AIChatMessageDTO { Message = "Hi", ModelId = -3 }).Errors, error => error.ErrorMessage == AIChatMessages.ModelIdInvalid);
            Assert.True(new AIChatStartConversationDTOValidator().Validate(new AIChatStartConversationDTO()).IsValid);
            Assert.True(new AIChatStartConversationDTOValidator().Validate(new AIChatStartConversationDTO { ModelId = 2 }).IsValid);
            Assert.Contains(new AIChatStartConversationDTOValidator().Validate(new AIChatStartConversationDTO { ModelId = 0 }).Errors, error => error.ErrorMessage == AIChatMessages.ModelIdInvalid);
        }

        /// <summary>
        /// The id of the card to approve or reject must be positive; zero and negative numbers are refused with the message.
        /// </summary>
        /// <param name="id">The card id.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData(1, true)]
        [InlineData(900000000000, true)]
        [InlineData(0, false)]
        [InlineData(-5, false)]
        public void ActionKey_IdMustBePositive(long id, bool valid)
        {
            var result = new AIChatActionKeyDTOValidator().Validate(new AIChatActionKeyDTO { Id = id });

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Contains(result.Errors, error => error.ErrorMessage == AIActionMessages.ActionIdRequired);
            }
        }

        /// <summary>
        /// A form needs an action code of at most 60 characters, a conversation id that is not negative and values that are few, short and free of control characters; the action then checks each value itself.
        /// </summary>
        [Fact]
        public void Prepare_ChecksTheShapeOfTheForm()
        {
            var validator = new AIChatActionPrepareDTOValidator();
            var good = new AIChatActionPrepareDTO { ActionCode = "CreateAnnouncement", ConversationId = 4, Values = new Dictionary<string, string?> { ["title"] = "Line one\nline two", ["content"] = null } };

            Assert.True(validator.Validate(good).IsValid);
            Assert.True(validator.Validate(new AIChatActionPrepareDTO { ActionCode = "CreateAnnouncement" }).IsValid);
            Assert.Contains(validator.Validate(new AIChatActionPrepareDTO { ActionCode = string.Empty }).Errors, error => error.ErrorMessage == AIActionMessages.FormActionRequired);
            Assert.Contains(validator.Validate(new AIChatActionPrepareDTO { ActionCode = new string('A', AIActionLimits.ActionCodeMaxLength + 1) }).Errors, error => error.ErrorMessage == AIActionMessages.FormActionRequired);
            Assert.Contains(validator.Validate(new AIChatActionPrepareDTO { ActionCode = "CreateAnnouncement", ConversationId = -1 }).Errors, error => error.ErrorMessage == AIChatMessages.ConversationIdInvalid);
        }

        /// <summary>
        /// Too many values, a value that is too long, a control character and a missing value list are each refused with the message.
        /// </summary>
        [Fact]
        public void Prepare_RefusesBadValues()
        {
            var validator = new AIChatActionPrepareDTOValidator();
            var tooMany = Enumerable.Range(0, AIActionLimits.FormValuesMaxCount + 1).ToDictionary(index => $"f{index}", _ => (string?)"x");
            var tooLong = new Dictionary<string, string?> { ["content"] = new string('x', AIActionLimits.FormValueMaxLength + 1) };
            var control = new Dictionary<string, string?> { ["title"] = "bad\u0007text" };

            Assert.Contains(validator.Validate(new AIChatActionPrepareDTO { ActionCode = "A", Values = tooMany }).Errors, error => error.ErrorMessage == AIActionMessages.FormValuesInvalid);
            Assert.Contains(validator.Validate(new AIChatActionPrepareDTO { ActionCode = "A", Values = tooLong }).Errors, error => error.ErrorMessage == AIActionMessages.FormValuesInvalid);
            Assert.Contains(validator.Validate(new AIChatActionPrepareDTO { ActionCode = "A", Values = control }).Errors, error => error.ErrorMessage == AIActionMessages.FormValuesInvalid);
            Assert.Contains(validator.Validate(new AIChatActionPrepareDTO { ActionCode = "A", Values = null! }).Errors, error => error.ErrorMessage == AIActionMessages.FormValuesInvalid);
        }
    }
}
