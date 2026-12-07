namespace CatholicConnect.Congregation.API.Tests.Controllers.Seminary
{
    /// <summary>
    /// Hand-written fake of IOwnerSeminaryService for the SeminaryController tests: records the calls and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeOwnerSeminaryService: IOwnerSeminaryService
    {
        /// <summary>Gets or sets the answer of every call.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the argument of the last call.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call of GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(OwnerSeminaryQueryDTO query)
        {
            Calls.Add(nameof(GetListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records a call of GetByIdAsync.</summary>
        /// <param name="id">The seminary.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int id)
        {
            Calls.Add(nameof(GetByIdAsync));
            LastArgument = id;
            return Task.FromResult(Answer);
        }

        /// <summary>Records a call of GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            Calls.Add(nameof(GetOptionsAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records a call of AddAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(OwnerSeminaryDTO input)
        {
            Calls.Add(nameof(AddAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records a call of UpdateAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(OwnerSeminaryUpdateDTO input)
        {
            Calls.Add(nameof(UpdateAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records a call of SetStatusAsync.</summary>
        /// <param name="input">The status.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetStatusAsync(OwnerSeminaryStatusDTO input)
        {
            Calls.Add(nameof(SetStatusAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="SeminaryController"/> of the Congregation API: the class needs a token, the right on the Seminaries feature (15) and a Provincial; each action has its verb and its
    /// body binding, calls its service method once with the bound value, and the status of the ResultArgs becomes the HTTP answer.
    /// </summary>
    public class SeminaryControllerTests
    {
        private readonly FakeOwnerSeminaryService _service = new();

        private SeminaryController Controller()
        {
            return new SeminaryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsATokenTheSeminariesRightAndAProvincial()
        {
            Assert.NotNull(typeof(SeminaryController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(CongregationFeature.Seminaries, typeof(SeminaryController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.True(typeof(SeminaryController).GetCustomAttribute<FeatureAccessAttribute>()!.ProvincialOnly);
            Assert.Equal(15, (int)CongregationFeature.Seminaries);
        }

        [Theory]
        [InlineData(nameof(SeminaryController.GetSeminaries), typeof(HttpGetAttribute))]
        [InlineData(nameof(SeminaryController.GetSeminary), typeof(HttpGetAttribute))]
        [InlineData(nameof(SeminaryController.GetSeminaryOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(SeminaryController.SaveSeminary), typeof(HttpPostAttribute))]
        [InlineData(nameof(SeminaryController.UpdateSeminary), typeof(HttpPutAttribute))]
        [InlineData(nameof(SeminaryController.SetSeminaryStatus), typeof(HttpPutAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Single(typeof(SeminaryController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.GetCustomAttributes(verb, false));
        }

        [Fact]
        public async Task SaveSeminary_Created_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };
            var input = new OwnerSeminaryDTO { Name = "St. Mary Seminary" };

            var result = await Controller().SaveSeminary(input);

            Assert.Equal(StatusCodes.Status201Created, StatusOf(result));
            Assert.Equal([nameof(IOwnerSeminaryService.AddAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveSeminary_NameUsed_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.SeminaryNameExists };

            var result = await Controller().SaveSeminary(new OwnerSeminaryDTO());

            Assert.Equal(StatusCodes.Status409Conflict, StatusOf(result));
        }

        [Fact]
        public async Task UpdateSeminary_NotTheCongregationsOwn_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().UpdateSeminary(new OwnerSeminaryUpdateDTO { Id = 5 });

            Assert.Equal(StatusCodes.Status404NotFound, StatusOf(result));
            Assert.Equal([nameof(IOwnerSeminaryService.UpdateAsync)], _service.Calls);
        }

        [Fact]
        public async Task SetSeminaryStatus_CallsTheService()
        {
            var input = new OwnerSeminaryStatusDTO { Id = 5, IsActive = false };

            var result = await Controller().SetSeminaryStatus(input);

            Assert.Equal(StatusCodes.Status200OK, StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task GetSeminaries_PassesTheQuery()
        {
            var query = new OwnerSeminaryQueryDTO { Search = "Mary" };

            await Controller().GetSeminaries(query);

            Assert.Equal([nameof(IOwnerSeminaryService.GetListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetSeminary_PassesTheId()
        {
            await Controller().GetSeminary(5);

            Assert.Equal(5, _service.LastArgument);
        }
    }
}
