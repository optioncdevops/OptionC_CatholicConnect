namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// Reflection tests over every controller of the ParishAcutis API: the only anonymous actions are the documented sign-in and password-reset
    /// endpoints and the organisation logo image read by Donor's server, and every other action sits behind [Authorize]. A controller with no actions yet (the empty ParishAcutisController) is skipped.
    /// </summary>
    public class AnonymousSurfaceTests
    {
        private static readonly string[] _documentedAnonymousActions =
        [
            nameof(AuthenticationController) + "." + nameof(AuthenticationController.SignIn),
            nameof(AuthenticationController) + "." + nameof(AuthenticationController.ForgotPassword),
            nameof(AuthenticationController) + "." + nameof(AuthenticationController.ValidateResetToken),
            nameof(AuthenticationController) + "." + nameof(AuthenticationController.ResetPassword),
            nameof(OrganizationLogoController) + "." + nameof(OrganizationLogoController.GetOrganizationLogoImage)
        ];

        private static Type[] ControllersWithActions()
        {
            return [.. typeof(AuthenticationController).Assembly.GetTypes()
                .Where(type => type.IsClass && !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type))
                .Where(type => Actions(type).Length > 0)];
        }

        private static MethodInfo[] Actions(Type controller)
        {
            return [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(method => !method.IsSpecialName)];
        }

        [Fact]
        public void Controllers_AreDiscovered()
        {
            Assert.Contains(typeof(AuthenticationController), ControllersWithActions());
            Assert.True(ControllersWithActions().Length >= 10);
        }

        [Fact]
        public void AllowAnonymous_IsOnlyOnTheDocumentedActions()
        {
            List<string> anonymous = [];
            foreach (var controller in ControllersWithActions())
            {
                Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
                anonymous.AddRange(Actions(controller).Where(method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null).Select(method => controller.Name + "." + method.Name));
            }

            Assert.Equal(_documentedAnonymousActions.Order(), anonymous.Order());
        }

        [Fact]
        public void EveryOtherAction_RequiresAuthorization()
        {
            foreach (var controller in ControllersWithActions())
            {
                bool controllerAuthorized = controller.GetCustomAttribute<AuthorizeAttribute>() is not null;
                foreach (var method in Actions(controller))
                {
                    if (_documentedAnonymousActions.Contains(controller.Name + "." + method.Name))
                    {
                        continue;
                    }

                    Assert.True(controllerAuthorized || method.GetCustomAttribute<AuthorizeAttribute>() is not null, $"{controller.Name}.{method.Name} is not protected by [Authorize].");
                }
            }
        }
    }
}
