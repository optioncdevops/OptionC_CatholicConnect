namespace CatholicConnect.Report.API.Common
{
    /// <summary>
    /// Extension methods that wire FluentValidation into the API pipeline.
    /// </summary>
    public static class FluentValidationExtension
    {
        /// <summary>
        /// Enables FluentValidation for every controller (through <see cref="FluentValidationFilter"/>) so DTOs are validated
        /// before controller actions run. Invalid model state is returned as a <see cref="ResultArgs"/> with field-level errors and status 400.
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddFluentValidationSetup(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.Configure<MvcOptions>(options => options.Filters.Add<FluentValidationFilter>());

            services.Configure<ApiBehaviorOptions>(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    List<ErrorDetail> errors = [.. context.ModelState
                        .Where(entry => entry.Value is { Errors.Count: > 0 })
                        .SelectMany(entry => entry.Value!.Errors.Select(error => new ErrorDetail(
                            string.IsNullOrWhiteSpace(entry.Key) ? "request" : entry.Key,
                            string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Invalid value." : error.ErrorMessage)))];

                    var result = new ResultArgs
                    {
                        StatusCode = ErrorCodes.BadRequest,
                        StatusMessage = ErrorMessages.BadRequest,
                        Errors = errors,
                        TraceId = context.HttpContext.TraceIdentifier
                    };

                    return new BadRequestObjectResult(result);
                };
            });

            return services;
        }
    }
}
