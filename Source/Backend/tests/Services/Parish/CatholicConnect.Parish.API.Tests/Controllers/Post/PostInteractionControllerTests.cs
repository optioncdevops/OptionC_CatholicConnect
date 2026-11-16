namespace CatholicConnect.Parish.API.Tests.Controllers.Post
{
    /// <summary>
    /// Tests for <see cref="BlogInteractionController"/> and <see cref="ForumInteractionController"/> over <see cref="PostInteractionControllerBase"/>: each class
    /// is protected by the token and the menu feature of its page with ReadIsEnough (Blogs 109, Forums 110), the base is abstract without a feature, no action
    /// overrides it or is anonymous, the verbs, action names and bindings are those of the base (the adds and the update read a JSON body, the deletes the query
    /// string), no request carries a parish, a user, a role, a kind or an audit value, each action passes the controller's kind and the request value to its
    /// service method once and maps the status of the ResultArgs to the HTTP answer with the envelope unchanged.
    /// </summary>
    public class PostInteractionControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(PostInteractionControllerBase.SavePostComment), nameof(PostInteractionControllerBase.SavePostReaction), nameof(PostInteractionControllerBase.UpdatePostComment),
            nameof(PostInteractionControllerBase.DeletePostComment), nameof(PostInteractionControllerBase.DeletePostReaction)
        ];

        private static readonly Dictionary<string, (Type Type, ParishFeature Feature, PostKind Kind, Func<IPostInteractionService, PostInteractionControllerBase> Create)> _controllers = new()
        {
            [nameof(BlogInteractionController)] = (typeof(BlogInteractionController), ParishFeature.Blogs, PostKind.Blog, service => new BlogInteractionController(service)),
            [nameof(ForumInteractionController)] = (typeof(ForumInteractionController), ParishFeature.Forums, PostKind.Forum, service => new ForumInteractionController(service))
        };

        private readonly FakePostInteractionService _service = new();

        /// <summary>Gets every action of the base.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Gets each controller name with its menu feature.</summary>
        public static TheoryData<string, ParishFeature> Controllers { get; } = new()
        {
            { nameof(BlogInteractionController), ParishFeature.Blogs },
            { nameof(ForumInteractionController), ParishFeature.Forums }
        };

        /// <summary>Gets each controller name with its post kind.</summary>
        public static TheoryData<string, PostKind> Kinds { get; } = new()
        {
            { nameof(BlogInteractionController), PostKind.Blog },
            { nameof(ForumInteractionController), PostKind.Forum }
        };

        /// <summary>Gets each controller name.</summary>
        public static TheoryData<string> Names { get; } = [nameof(BlogInteractionController), nameof(ForumInteractionController)];

        /// <summary>Creates a controller by name over the fake service with an HTTP context.</summary>
        /// <param name="name">The controller name.</param>
        /// <returns>The controller.</returns>
        private PostInteractionControllerBase Create(string name)
        {
            var controller = _controllers[name].Create(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        /// <summary>Calls every action once, in order.</summary>
        /// <param name="controller">The controller.</param>
        /// <returns>The results, in order.</returns>
        private static async Task<IActionResult[]> CallEveryAction(PostInteractionControllerBase controller)
        {
            return
            [
                await controller.SavePostComment(new PostCommentDTO { PostId = 7, Comment = "Amen." }), await controller.SavePostReaction(new PostReactionDTO { PostId = 7, IsLike = true }),
                await controller.UpdatePostComment(new PostCommentUpdateDTO { Id = 3, Comment = "Amen!" }), await controller.DeletePostComment(3), await controller.DeletePostReaction(7)
            ];
        }

        /// <summary>Each controller requires a token and the feature of its page with ReadIsEnough, and derives from the base.</summary>
        /// <param name="name">The controller name.</param>
        /// <param name="feature">The expected feature.</param>
        [Theory]
        [MemberData(nameof(Controllers))]
        public void Class_RequiresATokenAndItsOwnFeatureWithReadIsEnough(string name, ParishFeature feature)
        {
            var controller = _controllers[name].Type;
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(feature, access.Feature);
            Assert.True(access.ReadIsEnough);
            Assert.True(typeof(PostInteractionControllerBase).IsAssignableFrom(controller));
        }

        /// <summary>The base is abstract and carries no feature: each derived controller decides the right checked.</summary>
        [Fact]
        public void Base_IsAbstractWithoutAFeature()
        {
            Assert.True(typeof(PostInteractionControllerBase).IsAbstract);
            Assert.Null(typeof(PostInteractionControllerBase).GetCustomAttribute<FeatureAccessAttribute>(false));
            Assert.Null(typeof(PostInteractionControllerBase).GetCustomAttribute<AllowAnonymousAttribute>(false));
        }

        /// <summary>A derived controller adds no public action of its own, and the base declares exactly the five actions.</summary>
        /// <param name="name">The controller name.</param>
        [Theory]
        [MemberData(nameof(Names))]
        public void Derived_AddsNoAction(string name)
        {
            Assert.Empty(_controllers[name].Type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
            Assert.Equal(_actions.Order(), typeof(PostInteractionControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name).Order());
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(PostInteractionControllerBase), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(PostInteractionControllerBase), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(PostInteractionControllerBase), action)).Name);
        }

        /// <summary>Each action carries its verb: none is a GET, so only ReadIsEnough lets a Read Only user in.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PostInteractionControllerBase), nameof(PostInteractionControllerBase.SavePostComment)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PostInteractionControllerBase), nameof(PostInteractionControllerBase.SavePostReaction)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(PostInteractionControllerBase), nameof(PostInteractionControllerBase.UpdatePostComment)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(PostInteractionControllerBase), nameof(PostInteractionControllerBase.DeletePostComment)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(PostInteractionControllerBase), nameof(PostInteractionControllerBase.DeletePostReaction)));
            Assert.All(_actions, action => Assert.Empty(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PostInteractionControllerBase), action)));
        }

        /// <summary>The adds and the update read their body as JSON.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(PostInteractionControllerBase.SavePostComment))]
        [InlineData(nameof(PostInteractionControllerBase.SavePostReaction))]
        [InlineData(nameof(PostInteractionControllerBase.UpdatePostComment))]
        public void Writes_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(PostInteractionControllerBase).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The deletes read their value from the query string: the comment, and the post of the reaction.</summary>
        [Fact]
        public void Deletes_ReadTheQueryString()
        {
            var comment = typeof(PostInteractionControllerBase).GetMethod(nameof(PostInteractionControllerBase.DeletePostComment))!.GetParameters().Single();
            var reaction = typeof(PostInteractionControllerBase).GetMethod(nameof(PostInteractionControllerBase.DeletePostReaction))!.GetParameters().Single();

            Assert.NotNull(comment.GetCustomAttribute<FromQueryAttribute>());
            Assert.Equal("id", comment.Name);
            Assert.NotNull(reaction.GetCustomAttribute<FromQueryAttribute>());
            Assert.Equal("postId", reaction.Name);
        }

        /// <summary>No request carries a parish, a user, a role, a kind, an author or an audit value, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAKindOrAnAuditValue()
        {
            Type[] requests = [typeof(PostCommentBaseDTO), typeof(PostCommentDTO), typeof(PostCommentUpdateDTO), typeof(PostReactionDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("RoleId", names);
            Assert.DoesNotContain("Kind", names);
            Assert.DoesNotContain("AuthorId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.All(
                typeof(PostInteractionControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId" or "kind"));
        }

        /// <summary>The forms carry the comment with the post or the comment identifier, and the reaction carries the post and the like.</summary>
        [Fact]
        public void Forms_CarryTheirColumns()
        {
            Assert.Equal([nameof(PostCommentDTO.Comment), nameof(PostCommentDTO.PostId)], typeof(PostCommentDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal([nameof(PostCommentUpdateDTO.Comment), nameof(PostCommentUpdateDTO.Id)], typeof(PostCommentUpdateDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal([nameof(PostReactionDTO.IsLike), nameof(PostReactionDTO.PostId)], typeof(PostReactionDTO).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>Every action passes the controller's kind and the request value to its service method, once and in order.</summary>
        /// <param name="name">The controller name.</param>
        /// <param name="kind">The expected post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task EveryAction_PassesTheControllerKindAndTheValues(string name, PostKind kind)
        {
            var controller = Create(name);
            var comment = new PostCommentDTO { PostId = 7, Comment = "Amen." };
            var reaction = new PostReactionDTO { PostId = 7, IsLike = false };
            var update = new PostCommentUpdateDTO { Id = 3, Comment = "Amen!" };

            await controller.SavePostComment(comment);
            Assert.Same(comment, _service.LastArgument);
            await controller.SavePostReaction(reaction);
            Assert.Same(reaction, _service.LastArgument);
            await controller.UpdatePostComment(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeletePostComment(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.DeletePostReaction(7);
            Assert.Equal(7, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IPostInteractionService.AddCommentAsync), nameof(IPostInteractionService.SaveReactionAsync), nameof(IPostInteractionService.UpdateCommentAsync),
                    nameof(IPostInteractionService.DeleteCommentAsync), nameof(IPostInteractionService.DeleteReactionAsync)
                ],
                _service.Calls);
            Assert.Equal(5, _service.Kinds.Count);
            Assert.All(_service.Kinds, received => Assert.Equal(kind, received));
        }

        /// <summary>The comment add answers 201 with the envelope holding the new identifier.</summary>
        /// <param name="name">The controller name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Names))]
        public async Task SavePostComment_Created_Returns201WithTheEnvelope(string name)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };

            var result = await Create(name).SavePostComment(new PostCommentDTO { PostId = 7, Comment = "Amen." });

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            var envelope = Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(result).Value);
            Assert.Same(_service.Answer, envelope);
            Assert.Equal(12, envelope.ResultData);
        }

        /// <summary>Every action maps the service status to the HTTP answer and returns the envelope unchanged, on both controllers.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            IActionResult[] results = [.. await CallEveryAction(Create(nameof(BlogInteractionController))), .. await CallEveryAction(Create(nameof(ForumInteractionController)))];

            Assert.Equal(10, results.Length);
            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal([.. Enumerable.Repeat(PostKind.Blog, 5), .. Enumerable.Repeat(PostKind.Forum, 5)], _service.Kinds);
        }
    }
}
