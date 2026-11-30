namespace CatholicConnect.Report.API.Common
{
    /// <summary>
    /// Checks that every controller and action of an API assembly carries the text the Swagger and Scalar pages show:
    /// a group name and a <see cref="SwaggerTagAttribute"/> description on the controller, and a
    /// <see cref="SwaggerOperationAttribute"/> summary and description on each action.
    /// Each service's API test project runs it, so a missing attribute fails the build instead of leaving an empty entry in the documentation.
    /// </summary>
    public static class SwaggerDocsInspector
    {
        /// <summary>
        /// Finds every concrete controller of an assembly and lists what its Swagger documentation lacks.
        /// </summary>
        /// <param name="apiAssembly">The API project assembly.</param>
        /// <returns>One text per missing attribute; empty when the documentation is complete.</returns>
        public static IReadOnlyList<string> FindMissingDocs(Assembly apiAssembly)
        {
            ArgumentNullException.ThrowIfNull(apiAssembly);

            return FindMissingDocs(apiAssembly.GetTypes().Where(type => type.IsClass && !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type)));
        }

        /// <summary>
        /// Lists what the Swagger documentation of the given controllers lacks.
        /// </summary>
        /// <param name="controllerTypes">The controller types to check.</param>
        /// <returns>One text per missing attribute; empty when the documentation is complete.</returns>
        public static IReadOnlyList<string> FindMissingDocs(IEnumerable<Type> controllerTypes)
        {
            ArgumentNullException.ThrowIfNull(controllerTypes);

            var problems = new List<string>();
            foreach (var controller in controllerTypes.OrderBy(type => type.FullName, StringComparer.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(controller.GetCustomAttribute<ApiExplorerSettingsAttribute>()?.GroupName))
                {
                    problems.Add($"{controller.Name}: {SwaggerDocsMessages.MissingGroupName}");
                }

                if (string.IsNullOrWhiteSpace(controller.GetCustomAttribute<SwaggerTagAttribute>()?.Description))
                {
                    problems.Add($"{controller.Name}: {SwaggerDocsMessages.MissingTagDescription}");
                }

                foreach (var action in GetActions(controller))
                {
                    var operation = action.GetCustomAttribute<SwaggerOperationAttribute>();
                    if (string.IsNullOrWhiteSpace(operation?.Summary))
                    {
                        problems.Add($"{controller.Name}.{action.Name}: {SwaggerDocsMessages.MissingSummary}");
                    }

                    if (string.IsNullOrWhiteSpace(operation?.Description))
                    {
                        problems.Add($"{controller.Name}.{action.Name}: {SwaggerDocsMessages.MissingDescription}");
                    }
                }
            }

            return problems;
        }

        private static IEnumerable<MethodInfo> GetActions(Type controller)
        {
            return controller.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(method => method.DeclaringType?.Assembly == controller.Assembly
                    && !method.IsSpecialName
                    && method.GetCustomAttribute<NonActionAttribute>() is null
                    && method.GetCustomAttribute<ApiExplorerSettingsAttribute>()?.IgnoreApi != true)
                .OrderBy(method => method.Name, StringComparer.Ordinal);
        }
    }
}
