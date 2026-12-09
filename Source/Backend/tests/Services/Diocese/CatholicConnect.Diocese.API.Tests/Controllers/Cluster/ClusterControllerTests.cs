namespace CatholicConnect.Diocese.API.Tests.Controllers.Cluster
{
    /// <summary>
    /// Tests for <see cref="ClusterController"/>: token and feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ClusterControllerTests
    {
        private readonly FakeServices _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheClusterFeature()
        {
            Assert.NotNull(typeof(ClusterController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Cluster, typeof(ClusterController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Theory]
        [InlineData(nameof(ClusterController.GetClusters), typeof(HttpGetAttribute))]
        [InlineData(nameof(ClusterController.GetCluster), typeof(HttpGetAttribute))]
        [InlineData(nameof(ClusterController.GetClusterOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(ClusterController.SaveCluster), typeof(HttpPostAttribute))]
        [InlineData(nameof(ClusterController.UpdateCluster), typeof(HttpPutAttribute))]
        [InlineData(nameof(ClusterController.DeleteCluster), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(ClusterController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetClusters_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ClusterQueryDTO { ParishId = 4 };

            var result = await new ClusterController(_service).GetClusters(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IClusterService.GetClusterListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCluster_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new ClusterController(_service).GetCluster(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetClusterOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await new ClusterController(_service).GetClusterOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IClusterService.GetClusterOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveCluster_ServiceAnswersCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 30 };

            var result = await new ClusterController(_service).SaveCluster(new ClusterDTO());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IClusterService.AddClusterAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveCluster_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.ClusterCodeExists };

            var result = await new ClusterController(_service).SaveCluster(new ClusterDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateCluster_ServiceAnswersUnprocessable_Returns422()
        {
            var input = new ClusterUpdateDTO { Id = 3 };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.ClusterMainParishNotInCluster };

            var result = await new ClusterController(_service).UpdateCluster(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IClusterService.UpdateClusterAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteCluster_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.ClusterHasClergy };

            var result = await new ClusterController(_service).DeleteCluster(5);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IClusterService.DeleteClusterAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }
    }
}
