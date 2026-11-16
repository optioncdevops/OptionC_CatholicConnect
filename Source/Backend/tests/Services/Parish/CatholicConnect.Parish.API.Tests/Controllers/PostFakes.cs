namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IPostService: every method answers with the same configured ResultArgs and records its name, the post kind and the argument.
    /// </summary>
    public sealed class FakePostService: IPostService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the post kind of each call, in order.</summary>
        public List<PostKind> Kinds { get; } = [];

        /// <summary>Gets the last argument received, or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The post kind.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, PostKind kind, object? argument)
        {
            Calls.Add(name);
            Kinds.Add(kind);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetPostsAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPostsAsync(PostKind kind, PostQueryDTO query)
        {
            return Record(nameof(GetPostsAsync), kind, query);
        }

        /// <summary>Records GetPostAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPostAsync(PostKind kind, int id)
        {
            return Record(nameof(GetPostAsync), kind, id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(PostKind kind)
        {
            return Record(nameof(GetOptionsAsync), kind, null);
        }

        /// <summary>Records GetImageAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetImageAsync(PostKind kind, int id)
        {
            return Record(nameof(GetImageAsync), kind, id);
        }

        /// <summary>Records AddPostAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddPostAsync(PostKind kind, PostDTO input)
        {
            return Record(nameof(AddPostAsync), kind, input);
        }

        /// <summary>Records UpdatePostAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdatePostAsync(PostKind kind, PostUpdateDTO input)
        {
            return Record(nameof(UpdatePostAsync), kind, input);
        }

        /// <summary>Records DeletePostAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeletePostAsync(PostKind kind, int id)
        {
            return Record(nameof(DeletePostAsync), kind, id);
        }
    }

    /// <summary>
    /// Hand-written fake of IPostInteractionService: every method answers with the same configured ResultArgs and records its name, the post kind and the
    /// argument.
    /// </summary>
    public sealed class FakePostInteractionService: IPostInteractionService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the post kind of each call, in order.</summary>
        public List<PostKind> Kinds { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The post kind.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, PostKind kind, object? argument)
        {
            Calls.Add(name);
            Kinds.Add(kind);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records AddCommentAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddCommentAsync(PostKind kind, PostCommentDTO input)
        {
            return Record(nameof(AddCommentAsync), kind, input);
        }

        /// <summary>Records SaveReactionAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveReactionAsync(PostKind kind, PostReactionDTO input)
        {
            return Record(nameof(SaveReactionAsync), kind, input);
        }

        /// <summary>Records UpdateCommentAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateCommentAsync(PostKind kind, PostCommentUpdateDTO input)
        {
            return Record(nameof(UpdateCommentAsync), kind, input);
        }

        /// <summary>Records DeleteCommentAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteCommentAsync(PostKind kind, int id)
        {
            return Record(nameof(DeleteCommentAsync), kind, id);
        }

        /// <summary>Records DeleteReactionAsync.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="postId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteReactionAsync(PostKind kind, int postId)
        {
            return Record(nameof(DeleteReactionAsync), kind, postId);
        }
    }
}
