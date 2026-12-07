using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace CatholicConnect.Event.API.Security
{
    /// <summary>
    /// The deny list of signed-out access tokens (QA D68): after a token is validated, a token whose id is on the list is refused with 401, and the id and expiry of
    /// the token are kept on the request for Sign Out. It is wired to the default scheme (Event portal users) and to the participant scheme.
    /// </summary>
    public static class TokenRevocationEvents
    {
        /// <summary>The request item that holds the jti claim of the validated token.</summary>
        public const string TokenIdItem = "Event.TokenId";

        /// <summary>The request item that holds the expiry time (UTC) of the validated token.</summary>
        public const string TokenExpiryItem = "Event.TokenExpiresAtUtc";

        /// <summary>
        /// Registers the check on the default scheme and on the participant scheme, and the accessor of the current token.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <returns>The same service collection for chaining.</returns>
        public static IServiceCollection AddTokenRevocation(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);
            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentToken, CurrentToken>();
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options => options.Events.OnTokenValidated += OnTokenValidatedAsync);
            services.PostConfigure<JwtBearerOptions>(ParticipantAuthentication.Scheme, options => options.Events.OnTokenValidated += OnTokenValidatedAsync);
            return services;
        }

        /// <summary>
        /// Keeps the id and expiry of the validated token on the request and fails the validation when the token was signed out.
        /// </summary>
        /// <param name="context">The validated token.</param>
        /// <returns>A task that completes when the check is done.</returns>
        public static async Task OnTokenValidatedAsync(TokenValidatedContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (context.SecurityToken is not JsonWebToken token || string.IsNullOrEmpty(token.Id))
            {
                return;
            }

            context.HttpContext.Items[TokenIdItem] = token.Id;
            context.HttpContext.Items[TokenExpiryItem] = token.ValidTo;
            var repository = context.HttpContext.RequestServices.GetRequiredService<ITokenRevocationRepository>();
            if (await repository.IsRevokedAsync(token.Id))
            {
                context.Fail(EventMessages.TokenRevoked);
                return;
            }

            // QA D71: a staff token issued before the user's last password change is refused. A token without an issue time counts as older than any cut-off.
            if (context.Scheme.Name == JwtBearerDefaults.AuthenticationScheme && int.TryParse(token.Claims.FirstOrDefault(claim => claim.Type == SessionField.UserId)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out int userId) && userId > 0)
            {
                var cutoff = await repository.GetCutoffAsync(userId);
                if (cutoff is not null && token.IssuedAt < cutoff.Value)
                {
                    context.Fail(EventMessages.TokenRevoked);
                }
            }
        }
    }

    /// <summary>
    /// ICurrentToken of the Event API: reads the id and expiry that TokenRevocationEvents kept on the request.
    /// </summary>
    /// <param name="accessor">The accessor of the current HTTP request.</param>
    public sealed class CurrentToken(IHttpContextAccessor accessor): ICurrentToken
    {
        /// <summary>Gets the jti claim of the token of the request; empty when there is none.</summary>
        public string TokenId => accessor.HttpContext?.Items[TokenRevocationEvents.TokenIdItem] as string ?? string.Empty;

        /// <summary>Gets the expiry time (UTC) of the token of the request; the minimum date when there is none.</summary>
        public DateTime ExpiresAtUtc => accessor.HttpContext?.Items[TokenRevocationEvents.TokenExpiryItem] is DateTime expiry ? expiry : DateTime.MinValue;
    }
}
