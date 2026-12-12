namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AISetting
{
    /// <summary>
    /// The code of one setting of the AI Settings page: the property name of the settings class (AIChatSetting or AIRetentionSetting).
    /// </summary>
    public class AISettingCodeDTO
    {
        /// <summary>
        /// Gets or sets the setting code, for example MaxOutputTokens.
        /// </summary>
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>
    /// One setting value to save: the code and the new value as text (a number, true or false, or a short text; the type comes from the catalog of the service).
    /// </summary>
    public class AISettingValueDTO: AISettingCodeDTO
    {
        /// <summary>
        /// Gets or sets the new value as text.
        /// </summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of AISettingController.UpdateAISettings: the settings that changed. Only the codes sent are saved; a setting that is not sent is left as it is.
    /// </summary>
    public class AISettingUpdateDTO
    {
        /// <summary>
        /// Gets or sets the settings to save (at least one, each code once).
        /// </summary>
        public List<AISettingValueDTO> Settings { get; set; } = [];
    }

    /// <summary>
    /// The sizes of the AIAssistant.SettingOverride columns and the most settings one save carries.
    /// </summary>
    public static class AISettingLimits
    {
        /// <summary>The size of the Code column (AIAssistant.SettingOverride.Code), the SQL parameter size.</summary>
        public const int CodeMaxLength = 60;

        /// <summary>The size of the Value column (AIAssistant.SettingOverride.Value).</summary>
        public const int ValueMaxLength = 1000;

        /// <summary>The most settings one save may carry (more than the catalog has, so a full save of every setting passes).</summary>
        public const int MaxItems = 100;
    }
}
