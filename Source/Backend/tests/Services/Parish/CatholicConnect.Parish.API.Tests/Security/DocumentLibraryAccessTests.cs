namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// Access tests of <see cref="DocumentLibraryController"/> through the real FeatureAccessFilter: a read needs Read Only on the Document Library feature
    /// (320), a change needs Read/Write; Deny, a right on another feature only (Documents Center 321 included) and no user are refused. The role check of
    /// decision D1 (Parish Admin or Pastor only) is in the service and tested there.
    /// </summary>
    public class DocumentLibraryAccessTests
    {
        /// <summary>The reads.</summary>
        private static readonly string[] _reads =
        [
            nameof(DocumentLibraryController.GetDocumentCategories), nameof(DocumentLibraryController.GetDocumentCategory),
            nameof(DocumentLibraryController.GetDocumentCategoryOptions), nameof(DocumentLibraryController.GetLibraryDocuments),
            nameof(DocumentLibraryController.GetLibraryDocument), nameof(DocumentLibraryController.GetLibraryDocumentFile),
            nameof(DocumentLibraryController.GetDocumentActivity), nameof(DocumentLibraryController.GetDocumentPortalPages),
            nameof(DocumentLibraryController.GetDocumentActivityReport), nameof(DocumentLibraryController.GetExpiringDocuments),
            nameof(DocumentLibraryController.GetDocumentFamilies), nameof(DocumentLibraryController.GetDocumentFormFields),
            nameof(DocumentLibraryController.GetPersonalisationKeys)
        ];

        /// <summary>The changes.</summary>
        private static readonly string[] _writes =
        [
            nameof(DocumentLibraryController.SaveDocumentCategory), nameof(DocumentLibraryController.SaveDocument),
            nameof(DocumentLibraryController.UpdateDocumentCategory), nameof(DocumentLibraryController.UpdateDocument),
            nameof(DocumentLibraryController.SetDocumentStatus), nameof(DocumentLibraryController.DeleteDocumentCategory),
            nameof(DocumentLibraryController.DeleteDocument), nameof(DocumentLibraryController.RemoveDocumentFile),
            nameof(DocumentLibraryController.SaveDocumentFieldMap)
        ];

        /// <summary>Gets the reads.</summary>
        public static TheoryData<string> Reads { get; } = [.. _reads];

        /// <summary>Gets the changes.</summary>
        public static TheoryData<string> Writes { get; } = [.. _writes];

        /// <summary>Gets every action.</summary>
        public static TheoryData<string> All { get; } = [.. _reads, .. _writes];

        /// <summary>Gets features whose right must not open the library.</summary>
        public static TheoryData<ParishFeature> OtherFeatures { get; } = [ParishFeature.DocumentsCenter, ParishFeature.ConnectCards, ParishFeature.Announcements];

        /// <summary>Runs the filter for one action with the given right.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user holds the right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The signed-in user (0 for none).</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = typeof(DocumentLibraryController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get
                : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put
                : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)feature, accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 1 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.CheckedFeatureId);
        }

        /// <summary>A read with Read Only runs and checks the Document Library feature.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reads))]
        public async Task Read_ReadOnly_RunsAndChecksDocumentLibrary(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.DocumentLibrary, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.DocumentLibrary, checkedFeature);
        }

        /// <summary>A change with Read Only is refused with 403.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadOnly_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.DocumentLibrary, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        /// <summary>Any action with Read/Write runs.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_ReadWrite_Runs(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.DocumentLibrary, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.DocumentLibrary, checkedFeature);
        }

        /// <summary>A right on another feature only is refused with 403.</summary>
        /// <param name="other">The other feature.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(OtherFeatures))]
        public async Task Any_RightOnAnotherFeatureOnly_Gets403(ParishFeature other)
        {
            foreach (string action in _reads.Concat(_writes))
            {
                var (ran, refusal, checkedFeature) = await Run(action, other, (int)AccessRight.ReadWrite);

                Assert.False(ran);
                Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
                Assert.Equal((int)ParishFeature.DocumentLibrary, checkedFeature);
            }
        }

        /// <summary>Deny is refused with 403.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_Deny_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.DocumentLibrary, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>No signed-in user is refused with 401.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_NoUser_Gets401(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.DocumentLibrary, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        /// <summary>Every public action is covered by the lists above.</summary>
        [Fact]
        public void Controller_EveryPublicActionIsCovered()
        {
            string[] actions = [.. typeof(DocumentLibraryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_reads.Concat(_writes).Order(), actions.Order());
            Assert.All(_writes, action => Assert.Null(typeof(DocumentLibraryController).GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>()));
        }
    }
}
