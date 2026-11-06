namespace CatholicConnect.Core.Tests.Support
{
    /// <summary>A controller with a group name, a tag description and fully documented actions; helper methods that are not actions carry no text.</summary>
    [ApiExplorerSettings(GroupName = "Sample")]
    [SwaggerTag("Sample endpoints.")]
    public sealed class DocumentedSampleController: BaseController
    {
        /// <summary>A documented action.</summary>
        /// <returns>An empty result.</returns>
        [SwaggerOperation(Summary = "Gets items", Description = "Returns every item.")]
        public IActionResult GetItems()
        {
            return Ok();
        }

        /// <summary>A public helper the router never calls.</summary>
        [NonAction]
        public void Helper()
        {
        }

        /// <summary>An action kept out of the documentation.</summary>
        [ApiExplorerSettings(IgnoreApi = true)]
        public void Hidden()
        {
        }
    }

    /// <summary>A controller with neither a group name nor a tag description.</summary>
    public sealed class BareSampleController: BaseController
    {
    }

    /// <summary>A controller whose tag description is blank.</summary>
    [ApiExplorerSettings(GroupName = "Sample")]
    [SwaggerTag(" ")]
    public sealed class BlankTagSampleController: BaseController
    {
    }

    /// <summary>A controller whose actions lack a summary, a description or the whole attribute.</summary>
    [ApiExplorerSettings(GroupName = "Sample")]
    [SwaggerTag("Sample endpoints.")]
    public sealed class UndocumentedActionsSampleController: BaseController
    {
        /// <summary>An action with no SwaggerOperation attribute.</summary>
        /// <returns>An empty result.</returns>
        public IActionResult NoAttribute()
        {
            return Ok();
        }

        /// <summary>An action with a description only.</summary>
        /// <returns>An empty result.</returns>
        [SwaggerOperation(Description = "Has only a description.")]
        public IActionResult OnlyDescription()
        {
            return Ok();
        }

        /// <summary>An action with a summary only.</summary>
        /// <returns>An empty result.</returns>
        [SwaggerOperation(Summary = "Has only a summary")]
        public IActionResult OnlySummary()
        {
            return Ok();
        }
    }
}
