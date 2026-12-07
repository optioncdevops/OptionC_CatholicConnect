namespace CatholicConnect.Seminary.API.Tests.Fakes
{
    /// <summary>
    /// Assertions on the access attributes of a Seminary controller, shared by the controller tests: the class needs a token and the right on its feature, and the actions that change
    /// data carry the permission group they need.
    /// </summary>
    public static class ControllerAccess
    {
        /// <summary>
        /// Asserts that the controller needs a token and the right on the feature, with no permission group at the class level.
        /// </summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="feature">The feature it guards.</param>
        public static void AssertClassAccess(Type controller, SeminaryFeature feature)
        {
            ArgumentNullException.ThrowIfNull(controller);
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>();
            Assert.NotNull(access);
            Assert.Equal(feature, access.Feature);
            Assert.Equal(PermissionGroup.None, access.Group);
        }

        /// <summary>
        /// Asserts that every action that changes data names the feature and the group, and that no reading action carries its own attribute.
        /// </summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="feature">The feature it guards.</param>
        /// <param name="group">The group every change needs.</param>
        public static void AssertEveryChangeNeedsGroup(Type controller, SeminaryFeature feature, PermissionGroup group)
        {
            ArgumentNullException.ThrowIfNull(controller);
            foreach (var action in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                var access = action.GetCustomAttribute<FeatureAccessAttribute>();
                if (action.GetCustomAttribute<HttpGetAttribute>() is not null)
                {
                    Assert.Null(access);
                }
                else
                {
                    Assert.NotNull(access);
                    Assert.Equal(feature, access.Feature);
                    Assert.Equal(group, access.Group);
                }
            }
        }

        /// <summary>
        /// Gives the permission group an action needs on top of the class attribute, or None.
        /// </summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The action name.</param>
        /// <returns>The group, or None when the action has no attribute of its own.</returns>
        public static PermissionGroup GroupOf(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var method = controller.GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            Assert.NotNull(method);
            return method.GetCustomAttribute<FeatureAccessAttribute>()?.Group ?? PermissionGroup.None;
        }
    }
}
