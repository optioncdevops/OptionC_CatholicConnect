namespace CatholicConnect.Parish.Application.Tests.Services.Post
{
    /// <summary>
    /// Tests for <see cref="PostInteractionService"/>: the comment add with the new id, the reaction, the comment edit, the comment delete and the reaction removal
    /// with their standard messages and the kind passed on; the author refusals (the edit text, and the delete text that names the Admin and the Pastor); every
    /// outcome of MapRefusal over every member of PostSaveStatus with and without the delete flag; a non-positive id without a database call; the
    /// unauthenticated refusal without a database call; the logged exception paths with the kind and the context's values; the null inputs; and the repository
    /// that sends the parish, the user, the kind and, for the comments, the role of the context.
    /// </summary>
    public class PostInteractionServiceTests
    {
        private readonly FakePostInteractionRepository _repository = new();
        private readonly MessageLogger<PostInteractionService> _logger = new();

        /// <summary>Gets both post kinds.</summary>
        public static TheoryData<PostKind> Kinds { get; } = [PostKind.Blog, PostKind.Forum];

        /// <summary>Gets every member of PostSaveStatus with the delete flag, the status code and the message MapRefusal gives it.</summary>
        public static TheoryData<PostSaveStatus, bool, int, string> Mappings { get; } = new()
        {
            { PostSaveStatus.NotFound, false, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { PostSaveStatus.NotFound, true, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { PostSaveStatus.NotAuthor, false, ErrorCodes.Forbidden, ParishMessages.PostCommentNotAuthor },
            { PostSaveStatus.NotAuthor, true, ErrorCodes.Forbidden, ParishMessages.PostCommentCannotDelete },
            { PostSaveStatus.Exists, false, ErrorCodes.Conflict, ErrorMessages.Exist },
            { PostSaveStatus.Exists, true, ErrorCodes.Conflict, ErrorMessages.Exist },
            { PostSaveStatus.CategoryInvalid, false, ErrorCodes.UnprocessableEntity, ParishMessages.PostCategoryInvalid },
            { PostSaveStatus.CategoryInvalid, true, ErrorCodes.UnprocessableEntity, ParishMessages.PostCategoryInvalid },
            { PostSaveStatus.TagInvalid, false, ErrorCodes.UnprocessableEntity, ParishMessages.PostTagInvalid },
            { PostSaveStatus.TagInvalid, true, ErrorCodes.UnprocessableEntity, ParishMessages.PostTagInvalid },
            { PostSaveStatus.ImageNotAllowed, false, ErrorCodes.UnprocessableEntity, ParishMessages.PostImageNotAllowed },
            { PostSaveStatus.ImageNotAllowed, true, ErrorCodes.UnprocessableEntity, ParishMessages.PostImageNotAllowed },
            { PostSaveStatus.Done, false, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { PostSaveStatus.Done, true, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed }
        };

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private PostInteractionService Service(UserContextData? user = null)
        {
            return new PostInteractionService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A new comment on post 7.</summary>
        /// <returns>The comment.</returns>
        private static PostCommentDTO Comment()
        {
            return new PostCommentDTO { PostId = 7, Comment = "Amen." };
        }

        /// <summary>A comment edit of comment 3.</summary>
        /// <returns>The edit.</returns>
        private static PostCommentUpdateDTO CommentUpdate()
        {
            return new PostCommentUpdateDTO { Id = 3, Comment = "Amen!" };
        }

        /// <summary>A like of post 7.</summary>
        /// <returns>The reaction.</returns>
        private static PostReactionDTO Like()
        {
            return new PostReactionDTO { PostId = 7, IsLike = true };
        }

        /// <summary>A user of another parish and role, to show the repository sends the context's values and not fixed ones.</summary>
        /// <returns>The user context.</returns>
        private static UserContextData OtherUser()
        {
            return new UserContextData { UserId = 31, DioceseId = 2, ParishId = 44, RoleId = 5 };
        }

        /// <summary>Asserts the procedure, the action, the kind and the parish and user of <see cref="OtherUser"/> of one recorded call.</summary>
        /// <param name="call">The recorded call.</param>
        /// <param name="procedure">The expected procedure.</param>
        /// <param name="action">The expected ActionId.</param>
        /// <param name="kind">The expected kind.</param>
        private static void AssertScope((string Method, string Sql, DynamicParameters Parameters, CommandType CommandType) call, string procedure, DefaultNumber action, PostKind kind)
        {
            Assert.Equal(procedure, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)action, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(44, call.Parameters.Get<int>(Params.Common.ParishId));
            Assert.Equal((byte)kind, call.Parameters.Get<byte>(Params.Post.Kind));
            Assert.Equal(31, call.Parameters.Get<int>(Params.Authentication.UserId));
        }

        #region Comments

        /// <summary>A saved comment answers Created with "Saved successfully." and the new identifier, and passes the kind and the comment.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task AddCommentAsync_Saved_ReturnsCreatedWithTheId(PostKind kind)
        {
            _repository.Outcome = new PostOutcomeResult { Result = 12 };
            var input = Comment();

            var result = await Service().AddCommentAsync(kind, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal("Saved successfully.", result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([kind], _repository.Kinds);
            Assert.Equal([nameof(IPostInteractionRepository.AddCommentAsync)], _repository.Calls);
        }

        /// <summary>A comment on a post that is not a live one of the parish and kind answers NotFound without an identifier; an unknown outcome is a failed save.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddCommentAsync_Refused_ReturnsTheMappedStatusWithoutData()
        {
            _repository.Outcome = new PostOutcomeResult { Result = (int)PostSaveStatus.NotFound };
            var missing = await Service().AddCommentAsync(PostKind.Forum, Comment());
            _repository.Outcome = new PostOutcomeResult { Result = -50 };
            var unknown = await Service().AddCommentAsync(PostKind.Forum, Comment());

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(ErrorCodes.InternalServerError, unknown.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, unknown.StatusMessage);
            Assert.Null(unknown.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A done comment edit answers Success with "Updated successfully." and passes the kind and the edit.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task UpdateCommentAsync_Done_ReturnsUpdated(PostKind kind)
        {
            var input = CommentUpdate();

            var result = await Service().UpdateCommentAsync(kind, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([kind], _repository.Kinds);
        }

        /// <summary>A comment edit by someone other than the author answers 403 with the edit text; one not found answers 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateCommentAsync_Refused_ReturnsTheEditText()
        {
            _repository.Outcome = new PostOutcomeResult { Result = (int)PostSaveStatus.NotAuthor };
            var notAuthor = await Service().UpdateCommentAsync(PostKind.Blog, CommentUpdate());
            _repository.Outcome = new PostOutcomeResult { Result = (int)PostSaveStatus.NotFound };
            var missing = await Service().UpdateCommentAsync(PostKind.Blog, CommentUpdate());

            Assert.Equal(ErrorCodes.Forbidden, notAuthor.StatusCode);
            Assert.Equal(ParishMessages.PostCommentNotAuthor, notAuthor.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        /// <summary>A done comment delete answers Success with "Deleted successfully." and passes the kind and the identifier.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task DeleteCommentAsync_Done_ReturnsDeleted(PostKind kind)
        {
            var result = await Service().DeleteCommentAsync(kind, 3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted successfully.", result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([kind], _repository.Kinds);
        }

        /// <summary>A comment delete by someone other than the author, the Admin or the Pastor answers 403 with the delete text; one not found answers 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteCommentAsync_Refused_ReturnsTheDeleteText()
        {
            _repository.Outcome = new PostOutcomeResult { Result = (int)PostSaveStatus.NotAuthor };
            var notAllowed = await Service().DeleteCommentAsync(PostKind.Forum, 3);
            _repository.Outcome = new PostOutcomeResult { Result = (int)PostSaveStatus.NotFound };
            var missing = await Service().DeleteCommentAsync(PostKind.Forum, 3);

            Assert.Equal(ErrorCodes.Forbidden, notAllowed.StatusCode);
            Assert.Equal(ParishMessages.PostCommentCannotDelete, notAllowed.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        #endregion Comments

        #region Reactions

        /// <summary>A like or a dislike answers Success with "Saved successfully." and passes the kind and the reaction.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task SaveReactionAsync_Done_ReturnsSaved(PostKind kind)
        {
            var like = Like();
            var dislike = new PostReactionDTO { PostId = 7, IsLike = false };

            var liked = await Service().SaveReactionAsync(kind, like);
            Assert.Same(like, _repository.ReceivedArgument);
            var disliked = await Service().SaveReactionAsync(kind, dislike);

            Assert.Equal(ErrorCodes.Success, liked.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, liked.StatusMessage);
            Assert.Null(liked.ResultData);
            Assert.Equal(ErrorCodes.Success, disliked.StatusCode);
            Assert.Same(dislike, _repository.ReceivedArgument);
            Assert.Equal([kind, kind], _repository.Kinds);
            Assert.Equal([nameof(IPostInteractionRepository.SetReactionAsync), nameof(IPostInteractionRepository.SetReactionAsync)], _repository.Calls);
        }

        /// <summary>A reaction to a post that is not a live one of the parish and kind answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveReactionAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = new PostOutcomeResult { Result = (int)PostSaveStatus.NotFound };

            var result = await Service().SaveReactionAsync(PostKind.Blog, Like());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>A removed reaction answers Success with "Deleted successfully." and passes the kind and the post.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task DeleteReactionAsync_Done_ReturnsDeleted(PostKind kind)
        {
            var result = await Service().DeleteReactionAsync(kind, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(7, _repository.ReceivedArgument);
            Assert.Equal([kind], _repository.Kinds);
            Assert.Equal([nameof(IPostInteractionRepository.ClearReactionAsync)], _repository.Calls);
        }

        /// <summary>A reaction removal for a post that is not a live one answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteReactionAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = new PostOutcomeResult { Result = (int)PostSaveStatus.NotFound };

            var result = await Service().DeleteReactionAsync(PostKind.Forum, 7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        #endregion Reactions

        #region Guards and failures

        /// <summary>A non-positive id answers NotFound without a database call in the comment delete and the reaction removal.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public async Task Deletes_NonPositiveId_ReturnNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results = [await service.DeleteCommentAsync(PostKind.Blog, id), await service.DeleteReactionAsync(PostKind.Forum, id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <param name="userId">The user of the context.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading(int userId)
        {
            var service = Service(new UserContextData { UserId = userId, ParishId = 12, RoleId = 1 });

            ResultArgs[] results =
            [
                await service.AddCommentAsync(PostKind.Blog, Comment()), await service.SaveReactionAsync(PostKind.Blog, Like()),
                await service.UpdateCommentAsync(PostKind.Forum, CommentUpdate()), await service.DeleteCommentAsync(PostKind.Forum, 3),
                await service.DeleteReactionAsync(PostKind.Blog, 7), await service.DeleteCommentAsync(PostKind.Blog, 0)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template, the kind and the context's values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.AddCommentAsync(PostKind.Blog, Comment()), await service.SaveReactionAsync(PostKind.Forum, Like()),
                await service.UpdateCommentAsync(PostKind.Blog, CommentUpdate()), await service.DeleteCommentAsync(PostKind.Forum, 3),
                await service.DeleteReactionAsync(PostKind.Blog, 7)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.SavePostCommentFailed, ParishLogMessages.SavePostReactionFailed, ParishLogMessages.UpdatePostCommentFailed,
                    ParishLogMessages.DeletePostCommentFailed, ParishLogMessages.DeletePostReactionFailed
                ],
                _logger.Entries.Select(entry => entry.Template));
            Assert.Equal(
                [
                    "Error while adding a comment to Blog post 7 by user 7", "Error while saving the reaction of user 7 to Forum post 7",
                    "Error while changing comment 3 of a Blog post by user 7", "Error while deleting comment 3 of a Forum post by user 7",
                    "Error while removing the reaction of user 7 to Blog post 7"
                ],
                _logger.Entries.Select(entry => entry.Message));
            Assert.All(_logger.Entries, entry => Assert.Equal(LogLevel.Error, entry.Level));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a body refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddCommentAsync(PostKind.Blog, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveReactionAsync(PostKind.Blog, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateCommentAsync(PostKind.Forum, null!));
            Assert.Empty(_repository.Calls);
        }

        #endregion Guards and failures

        #region MapRefusal

        /// <summary>MapRefusal maps every member of PostSaveStatus, with and without the delete flag, to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="deleting">Whether the outcome is that of a delete.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Mappings))]
        public void MapRefusal_EveryOutcome_MapsToItsStatusAndMessage(PostSaveStatus status, bool deleting, int code, string message)
        {
            var (statusCode, statusMessage) = PostInteractionService.MapRefusal(status, deleting);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for an unknown outcome, deleting or not.</summary>
        /// <param name="deleting">Whether the outcome is that of a delete.</param>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void MapRefusal_Unknown_IsAFailedSave(bool deleting)
        {
            var (statusCode, statusMessage) = PostInteractionService.MapRefusal((PostSaveStatus)(-50), deleting);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>The mapping rows cover every member of PostSaveStatus twice, once per value of the delete flag.</summary>
        [Fact]
        public void Mappings_CoverEveryOutcome()
        {
            PostSaveStatus[] covered = [.. Mappings.Select(row => (PostSaveStatus)row[0])];

            Assert.Equal(Enum.GetValues<PostSaveStatus>().SelectMany(status => Enumerable.Repeat(status, 2)).Order(), covered.Order());
        }

        /// <summary>The author messages are the catalog texts.</summary>
        [Fact]
        public void AuthorMessages_AreTheCatalogTexts()
        {
            Assert.Equal("Only The Author Can Change This Comment.", ParishMessages.PostCommentNotAuthor);
            Assert.Equal("Only The Author, The Admin Or The Pastor Can Delete This Comment.", ParishMessages.PostCommentCannotDelete);
        }

        #endregion MapRefusal

        #region Repository

        /// <summary>The repository takes the user, the parish and the role from the context: no method of its interface takes one or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheUserParishAndRoleFromTheContext()
        {
            Assert.Contains(typeof(PostInteractionRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IPostInteractionRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId" or "authorId" or "createdBy" or "updatedBy"));
        }

        /// <summary>The comment calls send the context's parish, user and role and the kind with ActionIds 1, 2 and 3 to the comment procedure.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Comments_SendTheContextTheRoleAndTheKind()
        {
            var handler = new RecordingDapperHandler();
            var repository = new PostInteractionRepository(handler, OtherUser());

            await repository.AddCommentAsync(PostKind.Blog, Comment());
            await repository.UpdateCommentAsync(PostKind.Forum, CommentUpdate());
            await repository.DeleteCommentAsync(PostKind.Blog, 3);

            Assert.Equal(3, handler.Calls.Count);
            AssertScope(handler.Calls[0], StoredProcedure.PostCommentManage, DefaultNumber.One, PostKind.Blog);
            Assert.Equal(7, handler.Calls[0].Parameters.Get<int>(Params.Post.PostId));
            Assert.Equal("Amen.", handler.Calls[0].Parameters.Get<string>(Params.Post.Comment));
            AssertScope(handler.Calls[1], StoredProcedure.PostCommentManage, DefaultNumber.Two, PostKind.Forum);
            Assert.Equal(3, handler.Calls[1].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal("Amen!", handler.Calls[1].Parameters.Get<string>(Params.Post.Comment));
            AssertScope(handler.Calls[2], StoredProcedure.PostCommentManage, DefaultNumber.Three, PostKind.Blog);
            Assert.Equal(3, handler.Calls[2].Parameters.Get<int>(Params.Common.Id));
            Assert.All(handler.Calls, call => Assert.Equal(5, call.Parameters.Get<int>(Params.Common.RoleId)));
        }

        /// <summary>The reaction calls send the context's parish and user and the kind with ActionIds 1 and 2 to the reaction procedure, without a role.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Reactions_SendTheContextAndTheKind()
        {
            var handler = new RecordingDapperHandler();
            var repository = new PostInteractionRepository(handler, OtherUser());

            await repository.SetReactionAsync(PostKind.Forum, new PostReactionDTO { PostId = 7, IsLike = false });
            await repository.ClearReactionAsync(PostKind.Blog, 8);

            Assert.Equal(2, handler.Calls.Count);
            AssertScope(handler.Calls[0], StoredProcedure.PostReactionManage, DefaultNumber.One, PostKind.Forum);
            Assert.Equal(7, handler.Calls[0].Parameters.Get<int>(Params.Post.PostId));
            Assert.False(handler.Calls[0].Parameters.Get<bool>(Params.Post.IsLike));
            AssertScope(handler.Calls[1], StoredProcedure.PostReactionManage, DefaultNumber.Two, PostKind.Blog);
            Assert.Equal(8, handler.Calls[1].Parameters.Get<int>(Params.Post.PostId));
            Assert.All(handler.Calls, call => Assert.DoesNotContain(Params.Common.RoleId.TrimStart('@'), call.Parameters.ParameterNames));
        }

        #endregion Repository
    }
}
