namespace CatholicConnect.Core
{
    /// <summary>
    /// Extension methods that register the shared services (controllers, Swagger, JWT authentication) used by every API host.
    /// </summary>
    public static class CommonServiceExtension
    {
        private const int MinimumSecurityKeyLength = 32;

        /// <summary>The namespace start of every Catholic Connect type; the next part names the shared library (EDCommon, DPCommon) a schema id is prefixed with.</summary>
        private const string RootNamespace = "CatholicConnect.";

        /// <summary>The shared libraries whose types are prefixed with the library name in a Swagger schema id: a service may have its own class with the same name.</summary>
        private static readonly string[] _sharedLibraries = ["EDCommon", "DPCommon"];

        /// <summary>
        /// Registers the framework services every API host needs.
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddCommonServicesSetup(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddControllers();
            services.AddEndpointsApiExplorer();
            services.AddHttpContextAccessor();

            // The signed-in user of each request, rebuilt from the validated token's claims (backend-api-standards rule 0.9).
            services.AddScoped(provider => UserContextData.FromClaims(provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User));

            return services;
        }

        /// <summary>
        /// Registers Swagger generation with one document per module name and JWT bearer security.
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <param name="moduleNames">Comma-separated list of module names, each becoming a Swagger document.</param>
        /// <param name="apiAssembly">Optional API host assembly whose XML documentation file is included.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddSwaggerGenSetup(this IServiceCollection services, string moduleNames, Assembly? apiAssembly = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(moduleNames);

            services.AddSwaggerGen(options =>
            {
                foreach (string item in moduleNames.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    options.SwaggerDoc(item, new OpenApiInfo
                    {
                        Title = item,
                        Version = SwaggerDocs.Version,
                        Description = SwaggerDocs.Description.Replace("{0}", item, StringComparison.Ordinal),
                        Contact = new OpenApiContact { Name = SwaggerDocs.ContactName }
                    });
                }

                options.DocInclusionPredicate((docName, apiDescription) =>
                    string.IsNullOrWhiteSpace(apiDescription.GroupName) || docName == apiDescription.GroupName);

                options.EnableAnnotations();
                options.CustomSchemaIds(SchemaIdOf);
                IncludeXmlCommentsIfPresent(options, apiAssembly);
                IncludeXmlCommentsIfPresent(options, typeof(BaseController).Assembly);

                options.AddSecurityDefinition(JWTDocs.Bearer, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Name = JWTDocs.Authorization,
                    In = ParameterLocation.Header,
                    Description = JWTDocs.Description
                });

                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(JWTDocs.Bearer, document)] = []
                });
            });

            return services;
        }

        /// <summary>
        /// Registers JWT bearer authentication from the JWTSetting configuration section.
        /// </summary>
        /// <remarks>
        /// Throws InvalidOperationException at startup when the section or a signing key of at least 32 characters is missing.
        /// The issuer and audience are validated only when they are configured. Supply the key outside source control
        /// (the JWTSetting__SecurityKey environment variable or user secrets) for every environment except local development.
        /// </remarks>
        /// <param name="services">Service collection being configured.</param>
        /// <param name="configuration">Application configuration holding the JWTSetting section.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddAuthenticationSetup(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            var section = configuration.GetSection(ConfigSection.JWTSetting);
            services.Configure<JWTSetting>(section);

            var settings = section.Get<JWTSetting>()
                ?? throw new InvalidOperationException(ExceptionMessages.JwtSettingMissing);

            if (string.IsNullOrWhiteSpace(settings.SecurityKey) || settings.SecurityKey.Length < MinimumSecurityKeyLength)
            {
                throw new InvalidOperationException(ExceptionMessages.JwtSecurityKeyTooShort.Replace("{0}", MinimumSecurityKeyLength.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal));
            }

            var securityKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(settings.SecurityKey));

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.SaveToken = true;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = securityKey,
                        ValidateIssuer = !string.IsNullOrWhiteSpace(settings.Issuer),
                        ValidIssuer = settings.Issuer,
                        ValidateAudience = !string.IsNullOrWhiteSpace(settings.Audience),
                        ValidAudience = settings.Audience,
                        ClockSkew = TimeSpan.Zero
                    };
                });

            services.AddAuthorization();

            return services;
        }

        /// <summary>
        /// The Swagger schema id of a type: its class name as Swashbuckle names it by default (a generic type is its arguments' ids followed by its name,
        /// PagedResult&lt;ParishResult&gt; is ParishResultPagedResult), prefixed with the shared library's name for a type of EDCommon or DPCommon, so a shared
        /// CfrSyncRunDTO (EDCommonCfrSyncRunDTO) and a service's own CfrSyncRunDTO can be in one document.
        /// </summary>
        /// <param name="type">The type a schema is generated for.</param>
        /// <returns>The schema id.</returns>
        public static string SchemaIdOf(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);

            string name = type.IsGenericType ? string.Concat(type.GetGenericArguments().Select(SchemaIdOf)) + type.Name[..type.Name.IndexOf('`', StringComparison.Ordinal)] : type.Name;
            string? library = type.Namespace is { } space && space.StartsWith(RootNamespace, StringComparison.Ordinal) ? space[RootNamespace.Length..].Split('.')[0] : null;
            return library is not null && _sharedLibraries.Contains(library, StringComparer.Ordinal) ? library + name : name;
        }

        /// <summary>Adds the XML documentation file of an assembly to Swagger when the file was built next to the host.</summary>
        /// <param name="options">The Swagger generation options.</param>
        /// <param name="assembly">The assembly whose XML file is read; nothing is done when null.</param>
        private static void IncludeXmlCommentsIfPresent(SwaggerGenOptions options, Assembly? assembly)
        {
            if (assembly is null)
            {
                return;
            }

            string xmlPath = Path.Combine(AppContext.BaseDirectory, $"{assembly.GetName().Name}.xml");
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }
        }
    }
}
