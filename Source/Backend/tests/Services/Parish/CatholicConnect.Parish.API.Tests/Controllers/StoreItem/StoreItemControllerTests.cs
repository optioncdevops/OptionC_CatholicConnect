namespace CatholicConnect.Parish.API.Tests.Controllers.StoreItem
{
    /// <summary>
    /// Tests for <see cref="StoreItemController"/>: the class is protected by the token and the Virtual Store feature (117) with Read/Write required for every action (the notes
    /// for the office are the staff's), no action overrides it or is anonymous, each action carries its verb and action name, the photo upload reads a multipart form, the other
    /// writes a JSON body and the reads the query string, no request carries a parish, a user, an audit value, a stored file name or a status the client may not set, each action
    /// calls its service method once with the request values and maps the status of the ResultArgs to the HTTP answer with the envelope unchanged (the adds answer 201), and
    /// the photo read and the export answer the file itself.
    /// </summary>
    public class StoreItemControllerTests
    {
        private static readonly string[] _gets =
        [
            nameof(StoreItemController.GetStoreItems), nameof(StoreItemController.GetStoreItem), nameof(StoreItemController.GetStoreItemOptions), nameof(StoreItemController.GetStoreItemOverview), nameof(StoreItemController.GetStoreItemImage),
            nameof(StoreItemController.GetStoreItemHistory), nameof(StoreItemController.GetStoreItemAnnouncement), nameof(StoreItemController.PrintStoreItems), nameof(StoreItemController.ExportStoreItems)
        ];

        private static readonly string[] _writes =
        [
            nameof(StoreItemController.SaveStoreItem), nameof(StoreItemController.SaveStoreItemImage), nameof(StoreItemController.UpdateStoreItem), nameof(StoreItemController.UpdateStoreItemStatus),
            nameof(StoreItemController.UpdateStoreItemQuantity), nameof(StoreItemController.UpdateStoreItemQuantities), nameof(StoreItemController.UpdateStoreItemMainImage),
            nameof(StoreItemController.DeleteStoreItem), nameof(StoreItemController.DeleteStoreItemImage)
        ];

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2];

        private readonly FakeStoreItemService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _gets, .. _writes];

        /// <summary>Gets the content types an image is served with.</summary>
        public static TheoryData<string> ContentTypes { get; } = [ParishFilePaths.JpegContentType, ParishFilePaths.PngContentType];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreItemController Create()
        {
            return new StoreItemController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>An uploaded PNG image.</summary>
        /// <returns>The image.</returns>
        private static FormFile Png()
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "file", "cover.png");
        }

        /// <summary>The controller requires a token and Read/Write on the Virtual Store feature for every action.</summary>
        [Fact]
        public void Class_RequiresATokenAndWriteOnTheVirtualStoreFeature()
        {
            var controller = typeof(StoreItemController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.VirtualStore, access.Feature);
            Assert.True(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAreNotAnonymousAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreItemController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreItemController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreItemController), action)).Name);
        }

        /// <summary>The controller declares exactly the eighteen actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheEighteenActions()
        {
            string[] actions = [.. typeof(StoreItemController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_gets.Concat(_writes).Order(), actions.Order());
            Assert.Equal(18, actions.Length);
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _gets)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreItemController), action));
            }

            foreach (string action in new[] { nameof(StoreItemController.SaveStoreItem), nameof(StoreItemController.SaveStoreItemImage) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StoreItemController), action));
            }

            foreach (string action in new[]
            {
                nameof(StoreItemController.UpdateStoreItem), nameof(StoreItemController.UpdateStoreItemStatus), nameof(StoreItemController.UpdateStoreItemQuantity),
                nameof(StoreItemController.UpdateStoreItemQuantities), nameof(StoreItemController.UpdateStoreItemMainImage)
            })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(StoreItemController), action));
            }

            foreach (string action in new[] { nameof(StoreItemController.DeleteStoreItem), nameof(StoreItemController.DeleteStoreItemImage) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(StoreItemController), action));
            }
        }

        /// <summary>The photo upload reads a multipart form, the other bodies a JSON body, and the reads and deletes the query string.</summary>
        [Fact]
        public void Parameters_AreBoundFromTheFormTheBodyOrTheQuery()
        {
            var controller = typeof(StoreItemController);

            Assert.NotNull(controller.GetMethod(nameof(StoreItemController.SaveStoreItemImage))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            foreach (string action in new[]
            {
                nameof(StoreItemController.SaveStoreItem), nameof(StoreItemController.UpdateStoreItem), nameof(StoreItemController.UpdateStoreItemStatus), nameof(StoreItemController.UpdateStoreItemQuantity),
                nameof(StoreItemController.UpdateStoreItemQuantities), nameof(StoreItemController.UpdateStoreItemMainImage)
            })
            {
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }

            foreach (string action in _gets.Append(nameof(StoreItemController.DeleteStoreItem)).Append(nameof(StoreItemController.DeleteStoreItemImage)))
            {
                Assert.All(controller.GetMethod(action)!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
            }

            Assert.Equal(["itemId", "id"], controller.GetMethod(nameof(StoreItemController.GetStoreItemImage))!.GetParameters().Select(parameter => parameter.Name!));
            Assert.Equal(["itemId", "id"], controller.GetMethod(nameof(StoreItemController.DeleteStoreItemImage))!.GetParameters().Select(parameter => parameter.Name!));
            Assert.Empty(controller.GetMethod(nameof(StoreItemController.GetStoreItemOptions))!.GetParameters());
            Assert.Empty(controller.GetMethod(nameof(StoreItemController.GetStoreItemOverview))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user, an audit value, a stored file name or a status the client may not set, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAnAuditValueOrAServerValue()
        {
            Type[] requests =
            [
                typeof(StoreItemBaseDTO), typeof(StoreItemDTO), typeof(StoreItemUpdateDTO), typeof(StoreItemQueryDTO), typeof(StoreItemQuantityDTO), typeof(StoreItemQuantitiesDTO),
                typeof(StoreItemStatusDTO), typeof(StoreItemImageDTO), typeof(StoreItemMainImageDTO)
            ];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("StoredFileName", names);
            Assert.DoesNotContain("SizeBytes", names);
            Assert.DoesNotContain("QuantityUpdatedAt", names);
            Assert.DoesNotContain("PublishStatus", typeof(StoreItemBaseDTO).GetProperties().Select(property => property.Name));
            Assert.All(
                typeof(StoreItemController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>The add form carries the shared columns and the publish switch, the edit form the identifier and the row version.</summary>
        [Fact]
        public void Forms_CarryTheSharedColumns()
        {
            string[] shared =
            [
                nameof(StoreItemBaseDTO.CategoryId), nameof(StoreItemBaseDTO.Name), nameof(StoreItemBaseDTO.Code), nameof(StoreItemBaseDTO.ShortDescription), nameof(StoreItemBaseDTO.FullDescription),
                nameof(StoreItemBaseDTO.Quantity), nameof(StoreItemBaseDTO.UnitId), nameof(StoreItemBaseDTO.LowStockLevel), nameof(StoreItemBaseDTO.Price), nameof(StoreItemBaseDTO.PriceNote),
                nameof(StoreItemBaseDTO.IsFeatured), nameof(StoreItemBaseDTO.NewUntil), nameof(StoreItemBaseDTO.NotesForOffice)
            ];

            string[] add = [.. shared, nameof(StoreItemDTO.PublishAfterSave)];
            string[] update = [.. shared, nameof(StoreItemUpdateDTO.Id), nameof(StoreItemUpdateDTO.RowVersion)];

            Assert.Equal(add.Order(), typeof(StoreItemDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(update.Order(), typeof(StoreItemUpdateDTO).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>Every action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new StoreItemQueryDTO { Search = "ro", StaleOnly = true };
            var form = new StoreItemDTO { CategoryId = 5, Name = "Wooden Rosary" };
            var image = new StoreItemImageDTO { ItemId = 5, File = Png() };
            var update = new StoreItemUpdateDTO { Id = 5, RowVersion = 3, CategoryId = 5, Name = "Wooden Rosary" };
            var status = new StoreItemStatusDTO { Ids = [5, 6], Operation = StoreLimits.OperationArchive };
            var quantity = new StoreItemQuantityDTO { Id = 5, Quantity = 2 };
            var grid = new StoreItemQuantitiesDTO { Rows = [new StoreItemQuantityRowDTO { ItemId = 5, Quantity = 2 }] };
            var main = new StoreItemMainImageDTO { ItemId = 5, ImageId = 9 };

            await controller.GetStoreItems(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetStoreItem(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.GetStoreItemOptions();
            Assert.Null(_service.LastArgument);
            await controller.GetStoreItemOverview();
            Assert.Null(_service.LastArgument);
            await controller.GetStoreItemImage(5, 9);
            Assert.Equal(9, _service.LastArgument);
            Assert.Equal(5, _service.LastItemId);
            await controller.GetStoreItemHistory(5);
            await controller.GetStoreItemAnnouncement(5);
            await controller.PrintStoreItems(query);
            await controller.ExportStoreItems(query);
            Assert.Same(query, _service.LastArgument);
            await controller.SaveStoreItem(form);
            Assert.Same(form, _service.LastArgument);
            await controller.SaveStoreItemImage(image);
            Assert.Same(image, _service.LastArgument);
            await controller.UpdateStoreItem(update);
            Assert.Same(update, _service.LastArgument);
            await controller.UpdateStoreItemStatus(status);
            Assert.Same(status, _service.LastArgument);
            await controller.UpdateStoreItemQuantity(quantity);
            Assert.Same(quantity, _service.LastArgument);
            await controller.UpdateStoreItemQuantities(grid);
            Assert.Same(grid, _service.LastArgument);
            await controller.UpdateStoreItemMainImage(main);
            Assert.Same(main, _service.LastArgument);
            await controller.DeleteStoreItem(5);
            Assert.Equal(5, _service.LastArgument);
            await controller.DeleteStoreItemImage(5, 10);
            Assert.Equal(10, _service.LastArgument);
            Assert.Equal(5, _service.LastItemId);

            Assert.Equal(
                [
                    nameof(IStoreItemService.GetStoreItemsAsync), nameof(IStoreItemService.GetStoreItemAsync), nameof(IStoreItemService.GetStoreItemOptionsAsync),
                    nameof(IStoreItemService.GetStoreItemOverviewAsync), nameof(IStoreItemService.GetStoreItemImageAsync), nameof(IStoreItemService.GetStoreItemHistoryAsync), nameof(IStoreItemService.GetStoreItemAnnouncementAsync),
                    nameof(IStoreItemService.PrintStoreItemsAsync), nameof(IStoreItemService.ExportStoreItemsAsync), nameof(IStoreItemService.AddStoreItemAsync),
                    nameof(IStoreItemService.AddStoreItemImageAsync), nameof(IStoreItemService.UpdateStoreItemAsync), nameof(IStoreItemService.UpdateStoreItemStatusAsync),
                    nameof(IStoreItemService.UpdateStoreItemQuantityAsync), nameof(IStoreItemService.UpdateStoreItemQuantitiesAsync), nameof(IStoreItemService.UpdateStoreItemMainImageAsync),
                    nameof(IStoreItemService.DeleteStoreItemAsync), nameof(IStoreItemService.RemoveStoreItemImageAsync)
                ],
                _service.Calls);
        }

        /// <summary>The adds answer 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Adds_Created_Return201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var controller = Create();

            IActionResult[] results = [await controller.SaveStoreItem(new StoreItemDTO { CategoryId = 5, Name = "Wooden Rosary" }), await controller.SaveStoreItemImage(new StoreItemImageDTO { ItemId = 5, File = Png() })];

            Assert.All(results, result => Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>Every action that answers the envelope maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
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
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetStoreItems(new StoreItemQueryDTO()), await controller.GetStoreItem(7), await controller.GetStoreItemOptions(), await controller.GetStoreItemOverview(), await controller.GetStoreItemImage(5, 9),
                await controller.GetStoreItemHistory(5), await controller.GetStoreItemAnnouncement(5), await controller.PrintStoreItems(new StoreItemQueryDTO()),
                await controller.ExportStoreItems(new StoreItemQueryDTO()), await controller.SaveStoreItem(new StoreItemDTO()), await controller.SaveStoreItemImage(new StoreItemImageDTO()),
                await controller.UpdateStoreItem(new StoreItemUpdateDTO()), await controller.UpdateStoreItemStatus(new StoreItemStatusDTO()), await controller.UpdateStoreItemQuantity(new StoreItemQuantityDTO()),
                await controller.UpdateStoreItemQuantities(new StoreItemQuantitiesDTO()), await controller.UpdateStoreItemMainImage(new StoreItemMainImageDTO()), await controller.DeleteStoreItem(5),
                await controller.DeleteStoreItemImage(5, 10)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>The photo read answers the image itself with its content type and nosniff.</summary>
        /// <param name="contentType">The content type the service answers.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(ContentTypes))]
        public async Task GetStoreItemImage_ServiceReturnsAFile_ReturnsTheImage(string contentType)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = _png, ContentType = contentType } };
            var controller = Create();

            var result = await controller.GetStoreItemImage(5, 9);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.FileContents);
            Assert.Equal("nosniff", controller.Response.Headers.XContentTypeOptions.ToString());
        }

        /// <summary>The export answers the workbook itself; a refusal answers the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportStoreItems_ReturnsTheWorkbookOrTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = ExcelWorkbookHelper.ContentType } };
            var file = Assert.IsType<FileContentResult>(await Create().ExportStoreItems(new StoreItemQueryDTO()));
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ReportTooManyRowsToExport };
            var refused = await Create().ExportStoreItems(new StoreItemQueryDTO());
            Assert.IsNotType<FileContentResult>(refused);
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
        }
    }
}
