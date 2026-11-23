namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of WishlistController (legacy AddWishList, donor-wishlist, remove-donor-wishlist and update-wishlist took the donor from
    /// the browser, defect 4): it needs a token and only the Donor role, re-checked on the server by DonorRoleAccessFilter with the real
    /// AuthenticationService (anonymous 401, SuperAdmin and Admin 403, Donor runs), and no action is anonymous.
    /// </summary>
    public class WishlistSecurityTests
    {
        /// <summary>Runs DonorRoleAccessFilter for WishlistController as the given user.</summary>
        /// <param name="user">The signed-in user.</param>
        /// <returns>Whether the action ran and the refusal.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal)> RunWishlist(UserContextData user)
        {
            var service = new AuthenticationService(new FakeAccessRepository(true), new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), user, NullLogger<AuthenticationService>.Instance);
            var action = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { EndpointMetadata = [typeof(WishlistController).GetCustomAttribute<DonorRoleAccessAttribute>()!] });
            var context = new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new DonorRoleAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        /// <summary>WishlistController needs a token and only the Donor role, and no action is anonymous.</summary>
        [Fact]
        public void Wishlist_NeedsATokenAndOnlyTheDonorRole()
        {
            var controller = typeof(WishlistController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal([DonorRole.Donor], controller.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.DoesNotContain(controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        /// <summary>An anonymous call of My Wishlist is refused with 401.</summary>
        [Fact]
        public async Task Wishlist_Anonymous_IsRefusedWith401()
        {
            var (ran, refusal) = await RunWishlist(new UserContextData());

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>The SuperAdmin and an Admin are refused with 403; a Donor runs the action.</summary>
        /// <param name="role">The role.</param>
        /// <param name="runs">Whether the action runs.</param>
        [Theory]
        [InlineData(DonorRole.SuperAdmin, false)]
        [InlineData(DonorRole.Admin, false)]
        [InlineData(DonorRole.Donor, true)]
        public async Task Wishlist_Role_IsCheckedOnTheServer(DonorRole role, bool runs)
        {
            var (ran, refusal) = await RunWishlist(new UserContextData { UserId = 7, OrganizationId = role == DonorRole.SuperAdmin ? 0 : 1047, RoleId = (int)role });

            Assert.Equal(runs, ran);
            Assert.Equal(runs ? null : StatusCodes.Status403Forbidden, refusal?.StatusCode);
        }
    }
}
