namespace CatholicConnect.Parish.API.Tests.Controllers.Post
{
    /// <summary>
    /// Tests for <see cref="BlogController"/> and <see cref="ForumController"/> over <see cref="PostControllerBase"/>: each class is protected by the token and
    /// the menu feature of its page (Blogs 109, Forums 110, without ReadIsEnough), the base is abstract without a feature, no action overrides it or is anonymous,
    /// the verbs, action names and bindings are those of the base (the saves read a multipart form, the other actions the query string, the options read takes
    /// nothing), no request carries a parish, a user, a role, a kind, an audit value or a stored file name, each action passes the controller's kind and the
    /// request value to its service method once and maps the status of the ResultArgs to the HTTP answer with the envelope unchanged, and the image read answers
    /// the image itself with nosniff.
    /// </summary>
    public class PostControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(PostControllerBase.GetPosts), nameof(PostControllerBase.GetPost), nameof(PostControllerBase.GetPostOptions), nameof(PostControllerBase.GetPostImage),
            nameof(PostControllerBase.SavePost), nameof(PostControllerBase.UpdatePost), nameof(PostControllerBase.DeletePost)
        ];

        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static readonly Dictionary<string, (Type Type, ParishFeature Feature, PostKind Kind, Func<IPostService, PostControllerBase> Create)> _controllers = new()
        {
            [nameof(BlogController)] = (typeof(BlogController), ParishFeature.Blogs, PostKind.Blog, service => new BlogController(service)),
            [nameof(ForumController)] = (typeof(ForumController), ParishFeature.Forums, PostKind.Forum, service => new ForumController(service))
        };

        private readonly FakePostService _service = new();

        /// <summary>Gets every action of the base.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Gets each controller name with its menu feature.</summary>
        public static TheoryData<string, ParishFeature> Controllers { get; } = new()
        {
            { nameof(BlogController), ParishFeature.Blogs },
            { nameof(ForumController), ParishFeature.Forums }
        };

        /// <summary>Gets each controller name with its post kind.</summary>
        public static TheoryData<string, PostKind> Kinds { get; } = new()
        {
            { nameof(BlogController), PostKind.Blog },
            { nameof(ForumController), PostKind.Forum }
        };

        /// <summary>Gets each controller name.</summary>
        public static TheoryData<string> Names { get; } = [nameof(BlogController), nameof(ForumController)];

        /// <summary>Creates a controller by name over the fake service with an HTTP context.</summary>
        /// <param name="name">The controller name.</param>
        /// <returns>The controller.</returns>
        private PostControllerBase Create(string name)
        {
            var controller = _controllers[name].Create(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static PostDTO Form()
        {
            return new PostDTO { Title = "Advent Thoughts", PostDate = new DateTime(2026, 11, 29), Content = "Prepare the way.", CategoryId = 3, IsActive = true, TagIds = [1, 2] };
        }

        /// <summary>Calls every action once, in order.</summary>
        /// <param name="controller">The controller.</param>
        /// <returns>The results, in order.</returns>
        private static async Task<IActionResult[]> CallEveryAction(PostControllerBase controller)
        {
            return
            [
                await controller.GetPosts(new PostQueryDTO()), await controller.GetPost(7), await controller.GetPostOptions(), await controller.GetPostImage(7),
                await controller.SavePost(Form()), await controller.UpdatePost(new PostUpdateDTO { Id = 7 }), await controller.DeletePost(7)
            ];
        }

        /// <summary>Each controller requires a token and the feature of its page without ReadIsEnough, and derives from the base.</summary>
        /// <param name="name">The controller name.</param>
        /// <param name="feature">The expected feature.</param>
        [Theory]
        [MemberData(nameof(Controllers))]
        public void Class_RequiresATokenAndItsOwnFeature(string name, ParishFeature feature)
        {
            var controller = _controllers[name].Type;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(feature, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.False(controller.GetCustomAttribute<FeatureAccessAttribute>()!.ReadIsEnough);
            Assert.True(typeof(PostControllerBase).IsAssignableFrom(controller));
        }

        /// <summary>The features are those of the Blogs and the Forums pages, and the kinds are the column values.</summary>
        [Fact]
        public void FeaturesAndKinds_AreThePagesAndTheColumnValues()
        {
            Assert.Equal(109, (int)ParishFeature.Blogs);
            Assert.Equal(110, (int)ParishFeature.Forums);
            Assert.Equal(1, (byte)PostKind.Blog);
            Assert.Equal(2, (byte)PostKind.Forum);
            Assert.Equal([PostKind.Blog, PostKind.Forum], Enum.GetValues<PostKind>());
        }

        /// <summary>The base is abstract and carries no feature: each derived controller decides the right checked.</summary>
        [Fact]
        public void Base_IsAbstractWithoutAFeature()
        {
            Assert.True(typeof(PostControllerBase).IsAbstract);
            Assert.Null(typeof(PostControllerBase).GetCustomAttribute<FeatureAccessAttribute>(false));
            Assert.Null(typeof(PostControllerBase).GetCustomAttribute<AllowAnonymousAttribute>(false));
        }

        /// <summary>A derived controller adds no public action of its own, and the base declares exactly the seven actions.</summary>
        /// <param name="name">The controller name.</param>
        [Theory]
        [MemberData(nameof(Names))]
        public void Derived_AddsNoAction(string name)
        {
            Assert.Empty(_controllers[name].Type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
            Assert.Equal(_actions.Order(), typeof(PostControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name).Order());
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(PostControllerBase), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(PostControllerBase), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(PostControllerBase), action)).Name);
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _actions.Where(name => name.StartsWith("Get", StringComparison.Ordinal)))
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PostControllerBase), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PostControllerBase), nameof(PostControllerBase.SavePost)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(PostControllerBase), nameof(PostControllerBase.UpdatePost)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(PostControllerBase), nameof(PostControllerBase.DeletePost)));
        }

        /// <summary>The saves read their form, with the image, from a multipart form.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(PostControllerBase.SavePost))]
        [InlineData(nameof(PostControllerBase.UpdatePost))]
        public void Saves_ReadTheirBodiesAsAForm(string action)
        {
            var parameter = typeof(PostControllerBase).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
            Assert.Null(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The list, the reads and the delete read their value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(PostControllerBase.GetPosts))]
        [InlineData(nameof(PostControllerBase.GetPost))]
        [InlineData(nameof(PostControllerBase.GetPostImage))]
        [InlineData(nameof(PostControllerBase.DeletePost))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(PostControllerBase).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>The options read takes no value: the categories and tags are the token's parish, the kind the controller's.</summary>
        [Fact]
        public void GetPostOptions_TakesNoValue()
        {
            Assert.Empty(typeof(PostControllerBase).GetMethod(nameof(PostControllerBase.GetPostOptions))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user, a role, a kind, an author, an audit value or a server file value, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAKindOrAnAuditValue()
        {
            Type[] requests = [typeof(PostDTO), typeof(PostUpdateDTO), typeof(PostQueryDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("RoleId", names);
            Assert.DoesNotContain("Kind", names);
            Assert.DoesNotContain("AuthorId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("StoredFileName", names);
            Assert.DoesNotContain("ImageStoredName", names);
            Assert.All(
                typeof(PostControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId" or "kind"));
        }

        /// <summary>The edit form adds the identifier and the image removal to the add form.</summary>
        [Fact]
        public void Forms_CarryTheAddColumnsAndTheUpdateValues()
        {
            string[] add =
            [
                nameof(PostDTO.Title), nameof(PostDTO.PostDate), nameof(PostDTO.Content), nameof(PostDTO.MediaLink), nameof(PostDTO.CategoryId),
                nameof(PostDTO.IsActive), nameof(PostDTO.TagIds), nameof(PostDTO.Image)
            ];
            string[] update = [.. add, nameof(PostUpdateDTO.Id), nameof(PostUpdateDTO.RemoveImage)];

            Assert.Equal(add.Order(), typeof(PostDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(update.Order(), typeof(PostUpdateDTO).GetProperties().Select(property => property.Name).Order());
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
            var query = new PostQueryDTO { Search = "Ad", CategoryId = 3, TagId = 2, SortBy = "title" };
            var form = Form();
            var update = new PostUpdateDTO { Id = 7, Title = "Advent", RemoveImage = true };

            await controller.GetPosts(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetPost(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.GetPostOptions();
            Assert.Null(_service.LastArgument);
            await controller.GetPostImage(8);
            Assert.Equal(8, _service.LastArgument);
            await controller.SavePost(form);
            Assert.Same(form, _service.LastArgument);
            await controller.UpdatePost(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeletePost(9);
            Assert.Equal(9, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IPostService.GetPostsAsync), nameof(IPostService.GetPostAsync), nameof(IPostService.GetOptionsAsync), nameof(IPostService.GetImageAsync),
                    nameof(IPostService.AddPostAsync), nameof(IPostService.UpdatePostAsync), nameof(IPostService.DeletePostAsync)
                ],
                _service.Calls);
            Assert.All(_service.Kinds, received => Assert.Equal(kind, received));
            Assert.Equal(7, _service.Kinds.Count);
        }

        /// <summary>The add answers 201 with the envelope holding the new identifier, on both controllers.</summary>
        /// <param name="name">The controller name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Names))]
        public async Task SavePost_Created_Returns201WithTheEnvelope(string name)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };

            var result = await Create(name).SavePost(Form());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            var envelope = Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(result).Value);
            Assert.Same(_service.Answer, envelope);
            Assert.Equal(4, envelope.ResultData);
            Assert.Equal("Saved successfully.", envelope.StatusMessage);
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

            IActionResult[] results = [.. await CallEveryAction(Create(nameof(BlogController))), .. await CallEveryAction(Create(nameof(ForumController)))];

            Assert.Equal(14, results.Length);
            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>The image read answers the image itself with its content type and nosniff, with the controller's kind.</summary>
        /// <param name="name">The controller name.</param>
        /// <param name="kind">The expected post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task GetPostImage_ServiceReturnsAFile_ReturnsTheImage(string name, PostKind kind)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = _jpeg, ContentType = ParishFilePaths.JpegContentType } };
            var controller = Create(name);

            var result = await controller.GetPostImage(8);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal(_jpeg, file.FileContents);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
            Assert.Equal(kind, Assert.Single(_service.Kinds));
            Assert.Equal(8, _service.LastArgument);
        }

        /// <summary>The image read answers the envelope with the mapped status when the service refuses, fails or finds nothing.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetPostImage_ServiceRefuses_ReturnsTheEnvelope(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create(nameof(ForumController)).GetPostImage(8);

            Assert.IsNotType<FileContentResult>(result);
            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
