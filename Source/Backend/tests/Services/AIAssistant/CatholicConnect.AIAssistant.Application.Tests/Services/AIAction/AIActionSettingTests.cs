namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for the action settings of <see cref="AIChatSetting"/> and their entries in the AI Settings catalog (group Actions): the defaults (off, 15 minutes, 20 seconds), the clamped setters, the catalog ranges equal to what the
    /// setters accept, that all three apply live, and the address setting <see cref="AIPortalApiSetting"/> (a deployment value, plain http or https only).
    /// </summary>
    public class AIActionSettingTests
    {
        /// <summary>The defaults: off, 15 minutes, 20 seconds.</summary>
        [Fact]
        public void Defaults_AreOffFifteenTwenty()
        {
            var setting = new AIChatSetting();

            Assert.False(setting.ActionsEnabled);
            Assert.Equal(15, setting.ActionApprovalMinutes);
            Assert.Equal(20, setting.ActionTimeoutSeconds);
        }

        /// <summary>The approval time is clamped: below 1 gives the default, above 120 gives 120.</summary>
        [Theory]
        [InlineData(-3, 15)]
        [InlineData(0, 15)]
        [InlineData(1, 1)]
        [InlineData(45, 45)]
        [InlineData(120, 120)]
        [InlineData(121, 120)]
        [InlineData(99999, 120)]
        public void ActionApprovalMinutes_IsClamped(int value, int expected)
        {
            Assert.Equal(expected, new AIChatSetting { ActionApprovalMinutes = value }.ActionApprovalMinutes);
        }

        /// <summary>The portal timeout is clamped: below 1 gives the default, above 60 gives 60.</summary>
        [Theory]
        [InlineData(-1, 20)]
        [InlineData(0, 20)]
        [InlineData(1, 1)]
        [InlineData(60, 60)]
        [InlineData(61, 60)]
        [InlineData(3600, 60)]
        public void ActionTimeoutSeconds_IsClamped(int value, int expected)
        {
            Assert.Equal(expected, new AIChatSetting { ActionTimeoutSeconds = value }.ActionTimeoutSeconds);
        }

        /// <summary>The three settings are in the catalog, in their own group, live, with the ranges of the setters and the class defaults (the switch off).</summary>
        [Fact]
        public void Catalog_HasTheThreeSettings()
        {
            var expected = new Dictionary<string, (string Type, decimal? Min, decimal? Max, string Default)>
            {
                [nameof(AIChatSetting.ActionsEnabled)] = (AISettingTypes.Bool, null, null, "false"),
                [nameof(AIChatSetting.ActionApprovalMinutes)] = (AISettingTypes.Int, 1, 120, "15"),
                [nameof(AIChatSetting.ActionTimeoutSeconds)] = (AISettingTypes.Int, 1, 60, "20")
            };

            foreach (var (code, (type, min, max, defaultValue)) in expected)
            {
                var definition = AISettingCatalog.Find(code);
                Assert.NotNull(definition);
                Assert.Equal(AISettingTargets.Chat, definition.Target);
                Assert.Equal(AISettingGroups.Actions, definition.Group);
                Assert.Equal(type, definition.Type);
                Assert.Equal(min, definition.Min);
                Assert.Equal(max, definition.Max);
                Assert.Equal(defaultValue, definition.DefaultValue);
                Assert.True(definition.AppliesLive);
            }
        }

        /// <summary>The catalog accepts the lowest and highest value of each range and refuses one outside it.</summary>
        [Theory]
        [InlineData(nameof(AIChatSetting.ActionApprovalMinutes), "1", "120", "0", "121")]
        [InlineData(nameof(AIChatSetting.ActionTimeoutSeconds), "1", "60", "0", "61")]
        public void Catalog_Check_AcceptsTheRangeAndRefusesOutside(string code, string low, string high, string below, string above)
        {
            Assert.Equal(AISettingCheckOutcome.Valid, AISettingCatalog.Check(code, low, out _));
            Assert.Equal(AISettingCheckOutcome.Valid, AISettingCatalog.Check(code, high, out _));
            Assert.Equal(AISettingCheckOutcome.OutOfRange, AISettingCatalog.Check(code, below, out _));
            Assert.Equal(AISettingCheckOutcome.OutOfRange, AISettingCatalog.Check(code, above, out _));
            Assert.Equal(AISettingCheckOutcome.InvalidValue, AISettingCatalog.Check(code, "soon", out _));
        }

        /// <summary>The switch takes true and false only, and a stored value goes through the setter.</summary>
        [Fact]
        public void Catalog_ActionsEnabled_TakesAFlagAndApplies()
        {
            Assert.Equal(AISettingCheckOutcome.Valid, AISettingCatalog.Check(nameof(AIChatSetting.ActionsEnabled), "true", out string canonical));
            Assert.Equal("true", canonical);
            Assert.Equal(AISettingCheckOutcome.InvalidValue, AISettingCatalog.Check(nameof(AIChatSetting.ActionsEnabled), "on", out _));
            var setting = new AIChatSetting();

            AISettingCatalog.Apply(setting, new AIRetentionSetting(), AISettingCatalog.Find(nameof(AIChatSetting.ActionsEnabled))!, "true");
            AISettingCatalog.Apply(setting, new AIRetentionSetting(), AISettingCatalog.Find(nameof(AIChatSetting.ActionApprovalMinutes))!, "500");

            Assert.True(setting.ActionsEnabled);
            Assert.Equal(120, setting.ActionApprovalMinutes);
        }

        /// <summary>The address of a portal API is a plain http or https address (any trailing slash is added); a path is kept; anything else is no address.</summary>
        [Theory]
        [InlineData("https://localhost:5083", "diocese", "https://localhost:5083/")]
        [InlineData("https://localhost:5083/", "diocese", "https://localhost:5083/")]
        [InlineData("  http://gateway.test/diocese  ", "diocese", "http://gateway.test/diocese/")]
        [InlineData("https://parish.test:5084", "parish", "https://parish.test:5084/")]
        [InlineData("", "diocese", null)]
        [InlineData("localhost:5083", "diocese", null)]
        [InlineData("/relative", "diocese", null)]
        [InlineData("ftp://host", "diocese", null)]
        [InlineData("file:///c:/x", "diocese", null)]
        [InlineData("https://u:p@host", "diocese", null)]
        [InlineData("https://host?a=b", "diocese", null)]
        [InlineData("https://host#frag", "diocese", null)]
        [InlineData("https://host", "event", null)]
        public void PortalApiSetting_GetBaseUri_AcceptsOnlyPlainAddresses(string value, string portal, string? expected)
        {
            var setting = new AIPortalApiSetting { DioceseBaseUrl = value, ParishBaseUrl = value };

            Assert.Equal(expected, setting.GetBaseUri(portal)?.ToString());
        }

        /// <summary>No address is set by default, so a deployment that does not provide one has no actions; a null value is read as empty.</summary>
        [Fact]
        public void PortalApiSetting_DefaultsToNoAddress()
        {
            var setting = new AIPortalApiSetting { DioceseBaseUrl = null! };

            Assert.Equal(string.Empty, setting.DioceseBaseUrl);
            Assert.Null(setting.GetBaseUri(AIChatLimits.DiocesePortal));
            Assert.Null(new AIPortalApiSetting().GetBaseUri(AIChatLimits.ParishPortal));
        }
    }
}
