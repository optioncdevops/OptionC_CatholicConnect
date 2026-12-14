namespace CatholicConnect.AIAssistant.Application.Models.AISetting
{
    /// <summary>
    /// One setting of the AI Settings page as the API returns it: the catalog description, the current effective value, the default and whether a value is stored in the database.
    /// </summary>
    public class AISettingResult
    {
        /// <summary>Gets or sets the setting code (the property name of the settings class).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the group the page shows the setting under.</summary>
        public string Group { get; set; } = string.Empty;

        /// <summary>Gets or sets the label of the field, in Title Case.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the description of the setting.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the value type: Int, Decimal, Bool or Text.</summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>Gets or sets the lowest allowed value (for a text, the shortest length); null for a flag.</summary>
        public decimal? Min { get; set; }

        /// <summary>Gets or sets the highest allowed value (for a text, the longest length); null for a flag.</summary>
        public decimal? Max { get; set; }

        /// <summary>Gets or sets the current effective value as text: the stored value, else the appsettings value, else the default.</summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>Gets or sets the default of the code as text.</summary>
        public string DefaultValue { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether a value is stored in the database for this setting.</summary>
        public bool IsOverridden { get; set; }

        /// <summary>Gets or sets a value indicating whether the running service uses a changed value without a restart.</summary>
        public bool AppliesLive { get; set; }
    }

    /// <summary>
    /// The values the running service uses at one moment: the settings of the AIChat and AIRetention sections as they are in appsettings, with the values stored in the database applied through the
    /// property setters. It is built once and never changed afterwards, so a reader never sees a half-applied change.
    /// </summary>
    public sealed class AISettingSnapshot
    {
        /// <summary>Gets the AIChat settings.</summary>
        public required AIChatSetting Chat { get; init; }

        /// <summary>Gets the AIRetention settings.</summary>
        public required AIRetentionSetting Retention { get; init; }

        /// <summary>Gets how many stored values were skipped because their code or value is not valid.</summary>
        public int IgnoredCount { get; init; }

        /// <summary>
        /// Builds a snapshot: gives every valid stored value to the settings instances through their setters and counts the ones that are not valid (an unknown code or a value outside the catalog). The
        /// instances are used as they are and must not be changed by the caller afterwards.
        /// </summary>
        /// <param name="chat">A fresh AIChat settings instance made from appsettings.</param>
        /// <param name="retention">A fresh AIRetention settings instance made from appsettings.</param>
        /// <param name="overrides">The stored values.</param>
        /// <returns>The snapshot.</returns>
        public static AISettingSnapshot Create(AIChatSetting chat, AIRetentionSetting retention, IEnumerable<AISettingOverrideResult> overrides)
        {
            ArgumentNullException.ThrowIfNull(chat);
            ArgumentNullException.ThrowIfNull(retention);
            ArgumentNullException.ThrowIfNull(overrides);
            int ignored = 0;
            foreach (var item in overrides)
            {
                if (AISettingCatalog.Check(item.Code, item.Value, out string canonical) == AISettingCheckOutcome.Valid)
                {
                    AISettingCatalog.Apply(chat, retention, AISettingCatalog.ByCode[item.Code], canonical);
                }
                else
                {
                    ignored++;
                }
            }

            return new AISettingSnapshot { Chat = chat, Retention = retention, IgnoredCount = ignored };
        }
    }
}
