namespace CatholicConnect.Donor.API.Security
{
    /// <summary>
    /// Marks a controller or action whose request must carry a valid payment provider signature (PaymentController). PaymentSignatureFilter
    /// checks it before the body is bound and answers 401 without running the action when it is missing or wrong.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class PaymentSignatureAttribute: Attribute
    {
    }

    /// <summary>
    /// The signature check of the payment callbacks (the legacy callbacks had none, defect 2). Registered for every action as a resource filter, so
    /// it runs before model binding and validation; it acts only on actions whose controller or action carries PaymentSignatureAttribute. It reads
    /// the raw body (at most PaymentLimits.CallbackBodyMaxBytes; a larger body is not read and fails the check), rewinds it for the model binder,
    /// and asks IPaymentService.CheckSignature with the X-Payment-Signature header.
    /// </summary>
    public sealed class PaymentSignatureFilter(IPaymentService service): IAsyncResourceFilter
    {
        /// <summary>
        /// Checks the signature of the request, then runs the action or answers with the refusal.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept only callbacks signed by the provider.
        /// Request Flow: MVC pipeline -> PaymentSignatureFilter.OnResourceExecutionAsync() -> IPaymentService.CheckSignature() -> model binding -> action.
        /// Business Logic: The body is buffered so the model binder reads it again; neither the body nor the signature is logged.
        /// Response Details: The action's own answer, or the ResultArgs of the refusal with status 401.
        /// </remarks>
        /// <param name="context">The request about to be bound.</param>
        /// <param name="next">Runs the rest of the pipeline.</param>
        /// <returns>A task that completes when the action has run or has been refused.</returns>
        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(next);
            if (!context.ActionDescriptor.EndpointMetadata.OfType<PaymentSignatureAttribute>().Any())
            {
                await next();
                return;
            }

            var request = context.HttpContext.Request;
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
                await next();
                return;
            }

            context.Result = new ObjectResult(check) { StatusCode = (int)check.StatusCode };
        }
    }
}
