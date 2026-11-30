namespace CatholicConnect.Report.API.Common
{
    /// <summary>
    /// Action filter that runs the FluentValidation validator of every action argument before the action executes.
    /// Failures are added to the model state and answered through <see cref="ApiBehaviorOptions.InvalidModelStateResponseFactory"/>,
    /// so a binding error and a validator error produce the same 400 <see cref="ResultArgs"/> body.
    /// </summary>
    /// <param name="options">API behaviour options that hold the invalid-model-state response factory.</param>
    public sealed class FluentValidationFilter(IOptions<ApiBehaviorOptions> options): IAsyncActionFilter
    {
        /// <summary>
        /// Validates the action arguments that have a registered validator and short-circuits with 400 when any rule fails.
        /// </summary>
        /// <param name="context">Context of the action about to execute.</param>
        /// <param name="next">Delegate that runs the action.</param>
        /// <returns>A task that completes when the action, or the 400 response, has finished.</returns>
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(next);

            foreach (object? argument in context.ActionArguments.Values)
            {
                if (argument is null || context.HttpContext.RequestServices.GetService(typeof(IValidator<>).MakeGenericType(argument.GetType())) is not IValidator validator)
                {
                    continue;
                }

                var outcome = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
                foreach (var failure in outcome.Errors)
                {
                    context.ModelState.AddModelError(failure.PropertyName, failure.ErrorMessage);
                }
            }

            if (!context.ModelState.IsValid)
            {
                context.Result = options.Value.InvalidModelStateResponseFactory(context);
                return;
            }

            await next();
        }
    }
}
