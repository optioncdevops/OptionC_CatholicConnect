namespace CatholicConnect.Parish.Application.Tests.Services.StorePayment
{
    /// <summary>Tests of MattMoneyGatewaySetting (the built-in passphrase of the Parish store payment keys).</summary>
    public class MattMoneyGatewaySettingTests
    {
        /// <summary>An empty MattMoney:OrgKeyEncryptionKey falls back to the built-in passphrase, whose length the save accepts.</summary>
        [Fact]
        public void OrgKeyEncryptionKey_Empty_UsesTheBuiltInPassphrase()
        {
            var setting = new MattMoneyGatewaySetting { OrgKeyEncryptionKey = " " };

            Assert.Equal(MattMoneyGatewaySetting.DefaultOrgKeyPassphrase, setting.OrgKeyEncryptionKey);
            Assert.InRange(setting.OrgKeyEncryptionKey.Length, 32, 128);
        }

        /// <summary>A passphrase in the settings overrides the built-in one.</summary>
        [Fact]
        public void OrgKeyEncryptionKey_Set_OverridesTheBuiltInPassphrase()
        {
            var setting = new MattMoneyGatewaySetting { OrgKeyEncryptionKey = "another-passphrase-of-at-least-32-characters" };

            Assert.Equal("another-passphrase-of-at-least-32-characters", setting.OrgKeyEncryptionKey);
        }
    }
}
