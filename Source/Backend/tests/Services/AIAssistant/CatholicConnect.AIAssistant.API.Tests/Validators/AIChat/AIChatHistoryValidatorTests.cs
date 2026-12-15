namespace CatholicConnect.AIAssistant.API.Tests.Validators.AIChat
{
    /// <summary>
    /// Tests for the validators of the history and feedback actions: the rename (positive id, a title that is not blank, at most 200 characters, no control character) and the rating (positive answer id, rating
    /// 0, 1 or 2, a reason of at most 300 characters with no control character).
    /// </summary>
    public class AIChatHistoryValidatorTests
    {
        /// <summary>
        /// A normal title is valid; a blank title, one over 200 characters, one with a control character and a bad id are refused.
        /// </summary>
        [Fact]
        public void Rename_ChecksTheIdAndTheTitle()
        {
            var validator = new AIChatRenameDTOValidator();

            Assert.True(validator.Validate(new AIChatRenameDTO { Id = 3, Title = "Parish picnic" }).IsValid);
            Assert.True(validator.Validate(new AIChatRenameDTO { Id = 3, Title = new string('a', AIChatLimits.TitleMaxLength) }).IsValid);
            Assert.Contains(validator.Validate(new AIChatRenameDTO { Id = 0, Title = "x" }).Errors, error => error.ErrorMessage == AIChatMessages.ConversationIdInvalid);
            Assert.Contains(validator.Validate(new AIChatRenameDTO { Id = 3, Title = "   " }).Errors, error => error.ErrorMessage == AIChatMessages.ConversationTitleInvalid);
            Assert.Contains(validator.Validate(new AIChatRenameDTO { Id = 3, Title = new string('a', AIChatLimits.TitleMaxLength + 1) }).Errors, error => error.ErrorMessage == AIChatMessages.ConversationTitleInvalid);
            Assert.Contains(validator.Validate(new AIChatRenameDTO { Id = 3, Title = "bad\0title" }).Errors, error => error.ErrorMessage == AIChatMessages.ConversationTitleInvalid);
        }

        /// <summary>
        /// A favorite request needs a positive conversation id.
        /// </summary>
        [Fact]
        public void Favorite_ChecksTheConversationId()
        {
            var validator = new AIChatFavoriteDTOValidator();

            Assert.True(validator.Validate(new AIChatFavoriteDTO { Id = 3, IsFavorite = true }).IsValid);
            Assert.Contains(validator.Validate(new AIChatFavoriteDTO { Id = 0, IsFavorite = true }).Errors, error => error.ErrorMessage == AIChatMessages.ConversationIdInvalid);
        }

        /// <summary>
        /// A rating of 0, 1 or 2 with an optional short reason is valid; a bad answer id, a rating outside 0 to 2 and a long or control-character reason are refused.
        /// </summary>
        [Fact]
        public void Feedback_ChecksTheAnswerTheRatingAndTheReason()
        {
            var validator = new AIChatFeedbackDTOValidator();

            Assert.True(validator.Validate(new AIChatFeedbackDTO { MessageId = 5, Rating = 0 }).IsValid);
            Assert.True(validator.Validate(new AIChatFeedbackDTO { MessageId = 5, Rating = 2, Comment = new string('a', AIChatLimits.FeedbackCommentMaxLength) }).IsValid);
            Assert.Contains(validator.Validate(new AIChatFeedbackDTO { MessageId = 0, Rating = 1 }).Errors, error => error.ErrorMessage == AIChatMessages.AnswerIdInvalid);
            Assert.Contains(validator.Validate(new AIChatFeedbackDTO { MessageId = 5, Rating = 3 }).Errors, error => error.ErrorMessage == AIChatMessages.FeedbackRatingInvalid);
            Assert.Contains(validator.Validate(new AIChatFeedbackDTO { MessageId = 5, Rating = 2, Comment = new string('a', AIChatLimits.FeedbackCommentMaxLength + 1) }).Errors, error => error.ErrorMessage == AIChatMessages.FeedbackCommentInvalid);
            Assert.Contains(validator.Validate(new AIChatFeedbackDTO { MessageId = 5, Rating = 2, Comment = "bad\0reason" }).Errors, error => error.ErrorMessage == AIChatMessages.FeedbackCommentInvalid);
        }
    }
}
