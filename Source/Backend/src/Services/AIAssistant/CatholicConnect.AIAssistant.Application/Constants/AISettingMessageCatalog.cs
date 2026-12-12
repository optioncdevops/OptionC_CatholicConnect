namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the AI Settings page: the validation messages and the outcomes the service maps to a status code. Sentence case. A text with {0}, {1} or {2} is formatted by the catalog
    /// (<see cref="AISettingCatalog.Describe"/>) with the label of the setting and its limits before it is sent.
    /// </summary>
    public static class AISettingMessages
    {
        /// <summary>The code is not a setting of the page (or it is one of the settings that stay in appsettings).</summary>
        public const string UnknownCode = "This setting is not known.";

        /// <summary>A whole number was expected; {0} is the label of the setting.</summary>
        public const string ValueNotWholeNumber = "{0} must be a whole number.";

        /// <summary>A decimal number was expected; {0} is the label of the setting.</summary>
        public const string ValueNotDecimalNumber = "{0} must be a number, for example 0.85.";

        /// <summary>On or off was expected; {0} is the label of the setting.</summary>
        public const string ValueNotFlag = "{0} must be on or off.";

        /// <summary>A text holds a character that is not allowed; {0} is the label of the setting.</summary>
        public const string ValueInvalidCharacters = "{0} may hold letters, digits, dots, dashes and underscores only.";

        /// <summary>A number is outside the range; {0} is the label, {1} the lowest and {2} the highest value.</summary>
        public const string ValueOutOfRange = "{0} must be between {1} and {2}.";

        /// <summary>A text has the wrong length; {0} is the label, {1} the shortest and {2} the longest length.</summary>
        public const string TextLengthOutOfRange = "{0} must be between {1} and {2} characters.";

        /// <summary>The list of settings to save is missing or empty.</summary>
        public const string SettingsRequired = "Send at least one setting.";

        /// <summary>The list holds more settings than one save may carry.</summary>
        public const string TooManySettings = "Too many settings were sent.";

        /// <summary>A setting appears more than once in the list.</summary>
        public const string DuplicateCode = "Each setting may be sent once.";

        /// <summary>The setting code is empty.</summary>
        public const string CodeRequired = "Enter the setting code.";

        /// <summary>The setting code is longer than the column.</summary>
        public const string CodeTooLong = "The setting code is too long.";

        /// <summary>The value is longer than the column.</summary>
        public const string ValueTooLong = "The value is too long.";

        /// <summary>A setting was reset to its default.</summary>
        public const string SettingReset = "The setting was reset to its default.";

        /// <summary>The setting had no stored value, so it already uses its default.</summary>
        public const string SettingAlreadyDefault = "The setting already uses its default.";

        /// <summary>Every stored setting was removed.</summary>
        public const string AllSettingsReset = "All settings were reset to their defaults.";
    }

    /// <summary>
    /// Log templates of the AI Settings feature and of the store that holds the current values. They carry codes and counts only, never a value.
    /// </summary>
    public static class AISettingLogMessages
    {
        /// <summary>Reading the settings for the page failed; the argument is the staff user.</summary>
        public const string GetSettingsFailed = "Reading the AI settings failed for user {UserId}.";

        /// <summary>Saving settings failed; the arguments are the number of settings and the staff user.</summary>
        public const string UpdateSettingsFailed = "Saving {Count} AI settings failed for user {UserId}.";

        /// <summary>Resetting one setting failed; the arguments are the code and the staff user.</summary>
        public const string ResetSettingFailed = "Resetting AI setting {Code} failed for user {UserId}.";

        /// <summary>Resetting every setting failed; the argument is the staff user.</summary>
        public const string ResetSettingsFailed = "Resetting every AI setting failed for user {UserId}.";

        /// <summary>The refresh of the stored settings failed; the last good values stay in use.</summary>
        public const string StoreRefreshFailed = "The AI settings could not be read from the database; the last good values stay in use.";

        /// <summary>Stored settings were skipped because their code or value is not valid; the argument is how many.</summary>
        public const string StoredSettingsIgnored = "{Count} stored AI settings were ignored because their code or value is not valid.";
    }
}
