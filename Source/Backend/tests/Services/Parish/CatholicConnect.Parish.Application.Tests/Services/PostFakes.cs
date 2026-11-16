namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IPostRepository: configured answers, a throw switch and a record of the calls, the post kind, the arguments and the stored image sent.
    /// </summary>
    public sealed class FakePostRepository: IPostRepository
    {
        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<PostListResult> Page { get; set; } = new() { Items = [new PostListResult { Id = 7, Title = "Advent Thoughts", PostDate = new DateTime(2026, 11, 29), CommentCount = 2 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the post answered by GetByIdAsync.</summary>
        public PostResult? Post { get; set; } = new() { Id = 7, Title = "Advent Thoughts", Content = "Prepare the way.", Tags = [new LookupResult { Id = 1, Name = "Advent" }], Comments = [new PostCommentResult { Id = 3, Comment = "Amen.", CanEdit = true }] };

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public PostOptionsResult Options { get; set; } = new() { Categories = [new PostLookupResult { Id = 3, Name = "Liturgy", PostCount = 4 }], Tags = [new PostLookupResult { Id = 1, Name = "Advent", PostCount = 2 }] };

        /// <summary>Gets or sets the file answered by GetImageFileAsync.</summary>
        public PostFileResult? ImageFile { get; set; }

        /// <summary>Gets or sets the outcome answered by AddAsync and UpdateAsync.</summary>
        public PostSaveResult Outcome { get; set; } = new() { Result = (int)PostSaveStatus.Done };

        /// <summary>Gets or sets the outcome answered by DeleteAsync.</summary>
        public PostOutcomeResult DeleteOutcome { get; set; } = new() { Result = (int)PostSaveStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the post kind of each call, in order.</summary>
        public List<PostKind> Kinds { get; } = [];

        /// <summary>Gets the last argument received (the query, the identifier or the form), or null for the read that takes none.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the stored image received by the last add or update, or null.</summary>
        public PostFileDTO? ReceivedImage { get; private set; }

        /// <summary>Records a call and answers the value, or throws when the switch is on.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The post kind.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="answer">The configured answer.</param>
        /// <param name="image">The stored image received, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<T> Answer<T>(string name, PostKind kind, object? argument, T answer, PostFileDTO? image = null)
        {
            Calls.Add(name);
            Kinds.Add(kind);
            ReceivedArgument = argument;
            ReceivedImage = image;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(answer);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<PostListResult>> GetListAsync(PostKind kind, PostQueryDTO query)
        {
            return Answer(nameof(GetListAsync), kind, query, Page);
        }

        /// <summary>Records the identifier and returns the configured post.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured post.</returns>
        public Task<PostResult?> GetByIdAsync(PostKind kind, int id)
        {
            return Answer(nameof(GetByIdAsync), kind, id, Post);
        }

        /// <summary>Records the call and returns the configured lists.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>The configured lists.</returns>
        public Task<PostOptionsResult> GetOptionsAsync(PostKind kind)
        {
            return Answer(nameof(GetOptionsAsync), kind, null, Options);
        }

        /// <summary>Records the identifier and returns the configured file.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured file.</returns>
        public Task<PostFileResult?> GetImageFileAsync(PostKind kind, int id)
        {
            return Answer(nameof(GetImageFileAsync), kind, id, ImageFile);
        }

        /// <summary>Records the form and the stored image and returns the configured outcome.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The form.</param>
        /// <param name="image">The stored image, or null.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PostSaveResult> AddAsync(PostKind kind, PostDTO input, PostFileDTO? image)
        {
            return Answer(nameof(AddAsync), kind, input, Outcome, image);
        }

        /// <summary>Records the form and the stored image and returns the configured outcome.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The form.</param>
        /// <param name="image">The new stored image, or null.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PostSaveResult> UpdateAsync(PostKind kind, PostUpdateDTO input, PostFileDTO? image)
        {
            return Answer(nameof(UpdateAsync), kind, input, Outcome, image);
        }

        /// <summary>Records the identifier and returns the configured delete outcome.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PostOutcomeResult> DeleteAsync(PostKind kind, int id)
        {
            return Answer(nameof(DeleteAsync), kind, id, DeleteOutcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IPostInteractionRepository: one configured outcome, a throw switch and a record of the calls, the post kind and the arguments.
    /// </summary>
    public sealed class FakePostInteractionRepository: IPostInteractionRepository
    {
        /// <summary>Gets or sets the outcome answered by every method.</summary>
        public PostOutcomeResult Outcome { get; set; } = new() { Result = (int)PostSaveStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the post kind of each call, in order.</summary>
        public List<PostKind> Kinds { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records a call and answers the configured outcome, or throws when the switch is on.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="kind">The post kind.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PostOutcomeResult> Answer(string name, PostKind kind, object? argument)
        {
            Calls.Add(name);
            Kinds.Add(kind);
            ReceivedArgument = argument;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the comment and returns the configured outcome.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The post and the comment.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PostOutcomeResult> AddCommentAsync(PostKind kind, PostCommentDTO input)
        {
            return Answer(nameof(AddCommentAsync), kind, input);
        }

        /// <summary>Records the reaction and returns the configured outcome.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The post and the reaction.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PostOutcomeResult> SetReactionAsync(PostKind kind, PostReactionDTO input)
        {
            return Answer(nameof(SetReactionAsync), kind, input);
        }

        /// <summary>Records the comment edit and returns the configured outcome.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The comment identifier and text.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PostOutcomeResult> UpdateCommentAsync(PostKind kind, PostCommentUpdateDTO input)
        {
            return Answer(nameof(UpdateCommentAsync), kind, input);
        }

        /// <summary>Records the comment and returns the configured outcome.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The comment identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PostOutcomeResult> DeleteCommentAsync(PostKind kind, int id)
        {
            return Answer(nameof(DeleteCommentAsync), kind, id);
        }

        /// <summary>Records the post and returns the configured outcome.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="postId">The post.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PostOutcomeResult> ClearReactionAsync(PostKind kind, int postId)
        {
            return Answer(nameof(ClearReactionAsync), kind, postId);
        }
    }
}
