namespace CatholicConnect.Parish.API.Security
{
    /// <summary>
    /// Marks a controller or action whose request must carry a valid payment provider signature (StorePaymentCallbackController). StorePaymentSignatureFilter checks it before the
    /// body is bound and answers without running the action when it is missing or wrong.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class StorePaymentSignatureAttribute: Attribute
    {
    }

    /// <summary>
    /// The signature check of the payment provider's callbacks. Registered for every action as a resource filter, so it runs before model binding and validation; it acts only on
    /// actions whose controller or action carries StorePaymentSignatureAttribute. It refuses a content type that is not JSON (415), reads the raw body (at most
    /// PaymentLimits.CallbackBodyMaxBytes; a larger body is not read and fails the check), asks IStorePaymentCallbackService.CheckSignature with the X-Payment-Signature header, keeps
    /// the SHA-256 of the body for the service in StorePaymentCallbackContext, and rewinds the body for the model binder. Neither the body nor the signature is logged.
    /// </summary>
    public sealed class StorePaymentSignatureFilter(IStorePaymentCallbackService service): IAsyncResourceFilter
    {
        /// <summary>
        /// Checks the signature of the request, then runs the action or answers with the refusal.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept only callbacks signed by the provider.
        /// Request Flow: MVC pipeline -> StorePaymentSignatureFilter.OnResourceExecutionAsync() -> IStorePaymentCallbackService.CheckSignature() -> model binding -> action.
        /// Business Logic: The body is buffered so the model binder reads it again; its SHA-256 is stored in the scoped StorePaymentCallbackContext.
        /// Response Details: The action's own answer, or the ResultArgs of the refusal with status 401 (415 for a body that is not JSON).
        /// </remarks>
        /// <param name="context">The request about to be bound.</param>
        /// <param name="next">Runs the rest of the pipeline.</param>
        /// <returns>A task that completes when the action has run or has been refused.</returns>
        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(next);
            if (!context.ActionDescriptor.EndpointMetadata.OfType<StorePaymentSignatureAttribute>().Any())
            {
                await next();
                return;
            }

            var request = context.HttpContext.Request;
            if (!request.HasJsonContentType())
            {
                context.Result = new ObjectResult(new ResultArgs { StatusCode = ErrorCodes.UnsupportedMediaType, StatusMessage = StorePaymentMessages.MediaTypeInvalid }) { StatusCode = ErrorCodes.UnsupportedMediaType };
                return;
            }

            string body = string.Empty;
            if (request.ContentLength is null or <= PaymentLimits.CallbackBodyMaxBytes)
            {
                request.EnableBuffering(PaymentLimits.CallbackBodyMaxBytes, PaymentLimits.CallbackBodyMaxBytes);
                using var reader = new StreamReader(request.Body, Encoding.UTF8, false, PaymentLimits.CallbackBodyMaxBytes, true);
                body = await reader.ReadToEndAsync(context.HttpContext.RequestAborted);
                request.Body.Position = 0;
            }

            var check = service.CheckSignature(request.Headers[PaymentLimits.SignatureHeader].FirstOrDefault(), body);
            if (check.StatusCode == ErrorCodes.Success)
            {
                context.HttpContext.RequestServices.GetRequiredService<StorePaymentCallbackContext>().BodyHash = SHA256.HashData(Encoding.UTF8.GetBytes(body));
                await next();
                return;
            }

            context.Result = new ObjectResult(check) { StatusCode = (int)check.StatusCode };
        }
    }
}
