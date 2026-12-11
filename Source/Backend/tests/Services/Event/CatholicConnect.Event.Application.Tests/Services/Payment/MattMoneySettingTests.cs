namespace CatholicConnect.Event.Application.Tests.Services.Payment
{
    /// <summary>Tests of MattMoneySetting (the built-in passphrase of the stored organisation keys).</summary>
    public class MattMoneySettingTests
    {
        /// <summary>An empty MattMoney:OrgKeyEncryptionKey falls back to the built-in passphrase, the same one ParishAcutis saves the keys under.</summary>
        [Fact]
        public void OrgKeyEncryptionKey_Empty_UsesTheBuiltInPassphrase()
        {
            var setting = new MattMoneySetting { BaseUrl = "https://mm.test", OrgKeyEncryptionKey = " " };

            Assert.Equal(MattMoneyKeyDefaults.OrgKeyPassphrase, setting.OrgKeyEncryptionKey);
            Assert.True(setting.IsConfigured);
        }

        /// <summary>A passphrase in the settings overrides the built-in one.</summary>
        [Fact]
        public void OrgKeyEncryptionKey_Set_OverridesTheBuiltInPassphrase()
        {
            var setting = new MattMoneySetting { OrgKeyEncryptionKey = "another-passphrase-of-at-least-32-characters" };

            Assert.Equal("another-passphrase-of-at-least-32-characters", setting.OrgKeyEncryptionKey);
        }
    }
}
