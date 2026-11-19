namespace CatholicConnect.Donor.Application.Tests.Services.Organization
{
    /// <summary>
    /// Tests for the SQL parameters the organisation repository builds from the form (<see cref="OrganizationRepository.AddOrganizationParameters"/>):
    /// the Event Access switch travels as @IsEMSAccess next to the Donor switch.
    /// </summary>
    public class OrganizationParameterTests
    {
        /// <summary>
        /// The Event Access switch is sent as the boolean parameter @IsEMSAccess, false by default.
        /// </summary>
        /// <param name="isEventAccess">The switch of the form.</param>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AddOrganizationParameters_EventAccess_IsSentAsIsEmsAccess(bool isEventAccess)
        {
            var parameters = new DynamicParameters();
            var form = new OrganizationCreateDTO { OrganizationName = "Org", IsDmsAccess = true, IsEventAccess = isEventAccess };

            OrganizationRepository.AddOrganizationParameters(parameters, form);

            Assert.Equal(isEventAccess, parameters.Get<bool>(Params.Organization.IsEMSAccess));
            Assert.True(parameters.Get<bool>(Params.Organization.IsDMSAccess));
        }

        /// <summary>
        /// A form that never mentions Event Access leaves it off.
        /// </summary>
        [Fact]
        public void AddOrganizationParameters_DefaultForm_EventAccessIsOff()
        {
            var parameters = new DynamicParameters();

            OrganizationRepository.AddOrganizationParameters(parameters, new OrganizationUpdateDTO { OrganizationId = 1104 });

            Assert.False(parameters.Get<bool>(Params.Organization.IsEMSAccess));
        }
    }
}
