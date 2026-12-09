namespace CatholicConnect.JobPortal.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="TooManyRequestsResultFilter"/> (PHASE.md D5-8): a ResultArgs with JobPortalErrorCodes.TooManyRequests answers 429 with its body
    /// unchanged; every other answer is left alone.
    /// </summary>
    public class TooManyRequestsResultFilterTests
    {
        /// <summary>Runs the filter on a result.</summary>
        /// <param name="result">The action result.</param>
        /// <returns>The result after the filter.</returns>
        private static IActionResult Run(IActionResult result)
        {
            var context = new ResultExecutingContext(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()), [], result, new object());
            var filter = new TooManyRequestsResultFilter();
            filter.OnResultExecuting(context);
            filter.OnResultExecuted(new ResultExecutedContext(context, [], context.Result, new object()));
            return context.Result;
        }

        [Fact]
        public void TooManyRequests_Answers429WithTheSameBody()
        {
            var body = new ResultArgs { StatusCode = JobPortalErrorCodes.TooManyRequests, StatusMessage = JobPortalMessages.MessagesTooFast };

            var result = Assert.IsType<BadRequestObjectResult>(Run(new BadRequestObjectResult(body)));

            Assert.Equal(StatusCodes.Status429TooManyRequests, result.StatusCode);
            Assert.Same(body, result.Value);
        }

        [Fact]
        public void OtherAnswers_AreLeftAlone()
        {
            Assert.Equal(StatusCodes.Status400BadRequest, ActionResults.StatusOf(Run(new BadRequestObjectResult(new ResultArgs { StatusCode = ErrorCodes.BadRequest }))));
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(Run(new ConflictObjectResult(new ResultArgs { StatusCode = ErrorCodes.Conflict }))));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(Run(new OkObjectResult("text"))));
        }
    }
}
