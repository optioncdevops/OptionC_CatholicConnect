namespace CatholicConnect.AIAssistant.API.Tests.Security
{
    /// <summary>
    /// The architecture test of the controller classification (security review: the staff filter lets an action without [StaffAccess] through, so every controller must be classified on purpose). Every
    /// controller type of the API assembly either carries [StaffAccess] on the class itself, or is on the explicit allow-list of the portal controllers. A new controller fails this test until it is
    /// classified: add [StaffAccess(feature)] for a staff page, or, for a portal controller, add it to the allow-list below after a security review.
    /// </summary>
    public class ControllerClassificationTests
    {
        /// <summary>The portal controllers: signed-in Diocese and Parish users, no staff right (the user, diocese and parish come only from the token).</summary>
        private static readonly Type[] _portalControllers = [typeof(AIChatController), typeof(AIAssistantController)];

        private static List<Type> Controllers()
        {
            return [.. typeof(AICustomerController).Assembly.GetTypes().Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)];
        }

        /// <summary>
        /// Every controller has [StaffAccess] on its own class (not inherited) or is on the allow-list; a controller that is on neither fails with its name.
        /// </summary>
        [Fact]
        public void EveryController_HasAStaffRightOrIsOnTheAllowList()
        {
            var unclassified = Controllers().Where(type => type.GetCustomAttribute<StaffAccessAttribute>(inherit: false) is null && !_portalControllers.Contains(type)).Select(type => type.Name).ToList();

            Assert.True(unclassified.Count == 0, "Controllers with no [StaffAccess] that are not on the allow-list: " + string.Join(", ", unclassified));
        }

        /// <summary>
        /// The allow-list is exactly the two portal controllers: both are in the assembly, neither carries [StaffAccess] (a controller is classified one way only), and both need a token.
        /// </summary>
        [Fact]
        public void AllowList_IsTheTwo_portalControllers_WithATokenAndNoStaffRight()
        {
            var controllers = Controllers();

            Assert.Equal(2, _portalControllers.Length);
            Assert.All(_portalControllers, portal =>
            {
                Assert.Contains(portal, controllers);
                Assert.Null(portal.GetCustomAttribute<StaffAccessAttribute>(inherit: false));
                Assert.NotNull(portal.GetCustomAttribute<AuthorizeAttribute>(inherit: false));
            });
        }

        /// <summary>
        /// Every controller needs a token, and every staff controller is bound to a feature of the AI Integration menu (a defined value of AIAssistantFeature).
        /// </summary>
        [Fact]
        public void EveryController_NeedsATokenAndEveryStaffControllerHasADefinedFeature()
        {
            var controllers = Controllers();

            Assert.NotEmpty(controllers);
            Assert.All(controllers, type => Assert.True(type.GetCustomAttribute<AuthorizeAttribute>(inherit: false) is not null, type.Name + " has no [Authorize]."));
            Assert.All(controllers.Where(type => !_portalControllers.Contains(type)), type => Assert.True(Enum.IsDefined(type.GetCustomAttribute<StaffAccessAttribute>(inherit: false)!.Feature), type.Name + " has an undefined feature."));
        }

        /// <summary>
        /// No action of a staff controller opts out of its class-level right: no action carries [AllowAnonymous], and the staff right is on the class, so it cannot be dropped for one action.
        /// </summary>
        [Fact]
        public void NoActionOfAnyController_IsAnonymous()
        {
            var anonymous = Controllers().SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null).Select(method => type.Name + "." + method.Name)).ToList();

            Assert.Empty(anonymous);
        }
    }
}
