namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AISetting
{
    /// <summary>
    /// One stored override of a setting (a row of AIAssistant.SettingOverride): the code and the value text. A setting with no row is not overridden.
    /// </summary>
    public class AISettingOverrideResult
    {
        /// <summary>
        /// Gets or sets the setting code (the property name of the settings class).
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the stored value as text.
        /// </summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the override was saved (UTC).
        /// </summary>
        public DateTime UpdatedAt { get; set; }
    }
}
