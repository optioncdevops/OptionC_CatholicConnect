namespace CatholicConnect.EDCommon.Application.Tests
{
    /// <summary>
    /// Tests for <see cref="EDCommonExtension"/>: the registration entry point the Event and Donor hosts call.
    /// </summary>
    public class EDCommonExtensionTests
    {
        [Fact]
        public void AddEDCommonSetup_Services_ReturnsTheSameCollection()
        {
            var services = new ServiceCollection();

            var result = services.AddEDCommonSetup();

            Assert.Same(services, result);
        }

        [Fact]
        public void AddEDCommonSetup_NullServices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => EDCommonExtension.AddEDCommonSetup(null!));
        }
    }
}
