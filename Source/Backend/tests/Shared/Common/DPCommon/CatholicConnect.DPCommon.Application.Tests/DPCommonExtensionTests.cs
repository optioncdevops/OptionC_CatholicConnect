namespace CatholicConnect.DPCommon.Application.Tests
{
    /// <summary>
    /// Tests for <see cref="DPCommonExtension"/>: the registration entry point the Diocese and Parish hosts call.
    /// </summary>
    public class DPCommonExtensionTests
    {
        [Fact]
        public void AddDPCommonSetup_Services_ReturnsTheSameCollection()
        {
            var services = new ServiceCollection();

            var result = services.AddDPCommonSetup();

            Assert.Same(services, result);
        }

        [Fact]
        public void AddDPCommonSetup_NullServices_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => DPCommonExtension.AddDPCommonSetup(null!));
        }
    }
}
