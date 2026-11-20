namespace CatholicConnect.Diocese.API.Security
{
    /// <summary>
    /// The JWT bearer scheme of the Congregation portal (Religious Congregations decision RC16, the pattern of the Event Participant scheme). A congregation token is signed with the
    /// shared JWTSetting key and issuer but carries its own audience (JWTSetting:Audience plus ".Congregation"), so the default scheme of every service, which validates the configured
    /// audience, refuses it on every staff endpoint; the portal controllers name this scheme and therefore refuse a staff token. The Diocese API does not start without
    /// JWTSetting:Audience, because without it the default scheme would not check the audience.
    /// </summary>
    public static class CongregationAuthentication
    {
        /// <summary>The name of the scheme, used by [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)].</summary>
        public const string Scheme = "Congregation";

        /// <summary>The suffix added to JWTSetting:Audience to make the congregation audience.</summary>
        public const string AudienceSuffix = ".Congregation";

        /// <summary>
        /// Registers the Congregation JWT bearer scheme next to the default scheme of AddAuthenticationSetup.
        /// </summary>
        /// <remarks>
        /// Purpose: Validate congregation tokens on the portal endpoints only.
        /// Request Flow: Program -> AddCongregationAuthentication() (after AddAuthenticationSetup).
        /// Validation Details: The JWTSetting section must exist with a key and an audience; otherwise the host stops at start-up.
        /// Business Logic: Same signing key and issuer as the staff tokens, audience JWTSetting:Audience + AudienceSuffix, no clock skew.
        /// Repository Interaction: None.
        /// Response Details: The service collection.
        /// </remarks>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">The configuration holding the JWTSetting section.</param>
        /// <returns>The same service collection for chaining.</returns>
        /// <exception cref="InvalidOperationException">JWTSetting, its key or its audience is missing.</exception>
        public static IServiceCollection AddCongregationAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);
            var settings = configuration.GetSection(ConfigSection.JWTSetting).Get<JWTSetting>();
            if (settings is null || string.IsNullOrWhiteSpace(settings.SecurityKey))
            {
                throw new InvalidOperationException(ExceptionMessages.JwtSettingMissing);
            }

            if (string.IsNullOrWhiteSpace(settings.Audience))
            {
                throw new InvalidOperationException(CongregationPortalMessages.JwtAudienceMissing);
            }

            services.AddAuthentication().AddJwtBearer(Scheme, options =>
            {
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(settings.SecurityKey)),
                    ValidateIssuer = !string.IsNullOrWhiteSpace(settings.Issuer),
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience + AudienceSuffix,
                    ClockSkew = TimeSpan.Zero
                };
            });
            return services;
        }
    }

    /// <summary>
    /// Signs the access tokens of the Congregation portal: the shared JWTSetting key and issuer, the congregation audience (CongregationAuthentication.AudienceSuffix), the claims of
    /// the account's congregation, province, house and portal role, and no RoleId, DioceseId or ParishId. It lives in the API project because JWTSetting belongs to
    /// CatholicConnect.Core; the Application layer uses it through ICongregationTokenGenerator.
    /// </summary>
    public sealed class CongregationTokenGenerator(IOptions<JWTSetting> options): ICongregationTokenGenerator
    {
        /// <summary>
        /// Signs a Congregation portal access token.
        /// </summary>
        /// <remarks>
        /// Purpose: Issue the portal token after a sign-in.
        /// Request Flow: CongregationAuthenticationService.SignInAsync() -> CongregationTokenGenerator.CreateToken().
        /// Validation Details: None; the service has checked the password and the account state.
        /// Business Logic: Writes the claims UserId, UserName and Email (the e-mail), FirstName, LastName, CongregationId, ProvinceId (0 for none), HouseId (0 for none) and
        /// PortalRole; signs them with HMAC-SHA256 and the JWTSetting key (ASCII, as the validation), the configured issuer and the congregation audience; valid
        /// JWTSetting.AccessTokenMinutes from now (UTC).
        /// Repository Interaction: None.
        /// Response Details: The token and its expiry.
        /// </remarks>
        /// <param name="account">The signed-in account.</param>
        /// <returns>The signed token and its expiry.</returns>
        /// <exception cref="InvalidOperationException">The JWTSetting key is missing (the host refuses to start in that case already).</exception>
        public TokenResult CreateToken(CongregationAccountResult account)
        {
            ArgumentNullException.ThrowIfNull(account);
            var setting = options.Value;
            if (string.IsNullOrWhiteSpace(setting.SecurityKey))
            {
                throw new InvalidOperationException(ExceptionMessages.JwtSettingMissing);
            }

            var expiresAt = DateTime.UtcNow.AddMinutes(setting.AccessTokenMinutes);
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = setting.Issuer,
                Audience = setting.Audience + CongregationAuthentication.AudienceSuffix,
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.ASCII.GetBytes(setting.SecurityKey)), SecurityAlgorithms.HmacSha256),
                Subject = new ClaimsIdentity(
                [
                    new Claim(SessionField.UserId, ConversionHelper.ToText(account.UserId)),
                    new Claim(SessionField.UserName, account.Email),
                    new Claim(SessionField.Email, account.Email),
                    new Claim(SessionField.FirstName, account.FirstName),
                    new Claim(SessionField.LastName, account.LastName),
                    new Claim(SessionField.CongregationId, ConversionHelper.ToText(account.CongregationId)),
                    new Claim(SessionField.ProvinceId, ConversionHelper.ToText(account.ProvinceId ?? 0)),
                    new Claim(SessionField.HouseId, ConversionHelper.ToText(account.HouseId ?? 0)),
                    new Claim(SessionField.PortalRole, ConversionHelper.ToText(account.Role))
                ])
            };
            string token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new TokenResult { Token = token, ExpiresAt = expiresAt };
        }
    }

    /// <summary>
    /// Marks a Congregation portal controller or action whose account CongregationAccessFilter checks fresh from the database before the action runs: the account must be an active
    /// congregation account whose role, congregation, province and house still match the token, and hold the required role when one is named. An action-level attribute wins.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class CongregationAccessAttribute: Attribute
    {
        /// <summary>
        /// Initialises the attribute for any portal role.
        /// </summary>
        public CongregationAccessAttribute()
        {
        }

        /// <summary>
        /// Initialises the attribute for one portal role.
        /// </summary>
        /// <param name="role">The role the controller or action needs.</param>
        public CongregationAccessAttribute(CongregationPortalRole role)
        {
            Role = role;
        }

        /// <summary>
        /// Gets the role the controller or action needs, or null for any portal role.
        /// </summary>
        public CongregationPortalRole? Role { get; }
    }

    /// <summary>
    /// The server-side access check of the Congregation portal. Registered for every action; it acts only on actions whose controller or action carries a
    /// CongregationAccessAttribute, and answers with the ResultArgs of ICongregationAuthenticationService.CheckPortalAccessAsync (401, 403 or 500) instead of running the action.
    /// </summary>
    public sealed class CongregationAccessFilter(ICongregationAuthenticationService service): IAsyncActionFilter
    {
        /// <summary>
        /// The order the filter is registered with: below the FluentValidation filter (0), so a refused caller gets 401 / 403 for any body, never the 400 validation answer.
        /// </summary>
        public const int FilterOrder = -1000;

        /// <summary>
        /// Checks the signed-in congregation account, then runs the action or answers with the refusal.
        /// </summary>
        /// <remarks>
        /// Purpose: Enforce the portal roles on the server, read fresh from the database on every request (a deactivated account loses access at once).
        /// Request Flow: MVC pipeline -> CongregationAccessFilter.OnActionExecutionAsync() -> ICongregationAuthenticationService.CheckPortalAccessAsync() -> action.
        /// Business Logic: The last CongregationAccessAttribute of the endpoint (action over controller) names the required role, or none.
        /// Response Details: The action's own answer, or the ResultArgs of the refusal with its status code.
        /// </remarks>
        /// <param name="context">The action about to run.</param>
        /// <param name="next">Runs the action.</param>
        /// <returns>A task that completes when the action has run or has been refused.</returns>
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(next);
            var access = context.ActionDescriptor.EndpointMetadata.OfType<CongregationAccessAttribute>().LastOrDefault();
            if (access is null)
            {
                await next();
                return;
            }

            var result = await service.CheckPortalAccessAsync(access.Role);
            if (result.StatusCode == ErrorCodes.Success)
            {
                await next();
                return;
            }

            context.Result = new ObjectResult(result) { StatusCode = (int)result.StatusCode };
        }
    }
}
