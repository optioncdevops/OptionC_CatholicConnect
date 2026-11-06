namespace CatholicConnect.Core.Tests.Support
{
    /// <summary>
    /// Minimal controller that exposes the protected members of <see cref="BaseController"/> to the tests.
    /// </summary>
    public sealed class TestController: BaseController
    {
        /// <summary>
        /// Calls the protected BadRequestApi helper.
        /// </summary>
        /// <param name="message">Message returned to the client.</param>
        /// <returns>The Bad Request action result.</returns>
        public IActionResult InvokeBadRequestApi(string message)
        {
            return BadRequestApi(message);
        }
    }
}
