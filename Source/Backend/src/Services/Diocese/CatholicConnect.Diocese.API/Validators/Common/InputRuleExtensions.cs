namespace CatholicConnect.Diocese.API.Validators.Common
{
    /// <summary>
    /// FluentValidation rules that call the shared checks of <see cref="InputRules"/>, so a validator states a rule in one line and the message comes from the service's own
    /// catalog. Every rule passes an empty value: pair it with <c>NotEmpty()</c> when the field is required, or with <c>When(...)</c> when it is optional.
    /// </summary>
    public static class InputRuleExtensions
    {
        /// <summary>
        /// Requires a phone number that can exist in the North American numbering plan (see <see cref="InputRules.IsUsPhoneNumber"/>).
        /// </summary>
        /// <typeparam name="T">The type of the object being validated.</typeparam>
        /// <param name="ruleBuilder">The rule builder of the phone, mobile or fax property.</param>
        /// <param name="message">The message of the failure; it may hold the {PropertyName} placeholder.</param>
        /// <returns>The rule builder, so another rule or a condition can follow.</returns>
        public static IRuleBuilderOptions<T, string?> MustBeUsPhoneNumber<T>(this IRuleBuilder<T, string?> ruleBuilder, string message)
        {
            return ruleBuilder.Must(InputRules.IsUsPhoneNumber).WithMessage(message);
        }

        /// <summary>
        /// Requires a city name made of letters, spaces, periods, apostrophes and hyphens (see <see cref="InputRules.IsCityName"/>).
        /// </summary>
        /// <typeparam name="T">The type of the object being validated.</typeparam>
        /// <param name="ruleBuilder">The rule builder of the city property.</param>
        /// <param name="message">The message of the failure; it may hold the {PropertyName} placeholder.</param>
        /// <returns>The rule builder, so another rule or a condition can follow.</returns>
        public static IRuleBuilderOptions<T, string?> MustBeCityName<T>(this IRuleBuilder<T, string?> ruleBuilder, string message)
        {
            return ruleBuilder.Must(InputRules.IsCityName).WithMessage(message);
        }

        /// <summary>
        /// Requires a name made of letters, spaces, periods, apostrophes and hyphens (see <see cref="InputRules.IsNameText"/>).
        /// </summary>
        /// <typeparam name="T">The type of the object being validated.</typeparam>
        /// <param name="ruleBuilder">The rule builder of the name property.</param>
        /// <param name="message">The message of the failure; it may hold the {PropertyName} placeholder.</param>
        /// <returns>The rule builder, so another rule or a condition can follow.</returns>
        public static IRuleBuilderOptions<T, string?> MustBeNameText<T>(this IRuleBuilder<T, string?> ruleBuilder, string message)
        {
            return ruleBuilder.Must(InputRules.IsNameText).WithMessage(message);
        }

        /// <summary>
        /// Refuses a zip code that cannot exist, five zeros or a ZIP+4 add-on of four zeros (see <see cref="InputRules.IsPossibleZipCode"/>); the format of the zip code is a separate rule.
        /// </summary>
        /// <typeparam name="T">The type of the object being validated.</typeparam>
        /// <param name="ruleBuilder">The rule builder of the zip code property.</param>
        /// <param name="message">The message of the failure; it may hold the {PropertyName} placeholder.</param>
        /// <returns>The rule builder, so another rule or a condition can follow.</returns>
        public static IRuleBuilderOptions<T, string?> MustBePossibleZipCode<T>(this IRuleBuilder<T, string?> ruleBuilder, string message)
        {
            return ruleBuilder.Must(InputRules.IsPossibleZipCode).WithMessage(message);
        }

        /// <summary>
        /// Requires an id or code made of letters, digits, periods, underscores and hyphens (see <see cref="InputRules.IsCodeText"/>).
        /// </summary>
        /// <typeparam name="T">The type of the object being validated.</typeparam>
        /// <param name="ruleBuilder">The rule builder of the id or code property.</param>
        /// <param name="message">The message of the failure; it may hold the {PropertyName} placeholder.</param>
        /// <returns>The rule builder, so another rule or a condition can follow.</returns>
        public static IRuleBuilderOptions<T, string?> MustBeCodeText<T>(this IRuleBuilder<T, string?> ruleBuilder, string message)
        {
            return ruleBuilder.Must(InputRules.IsCodeText).WithMessage(message);
        }

        /// <summary>
        /// Requires a full website address with a real-looking domain (see <see cref="InputRules.IsWebsiteAddress"/>).
        /// </summary>
        /// <typeparam name="T">The type of the object being validated.</typeparam>
        /// <param name="ruleBuilder">The rule builder of the website property.</param>
        /// <param name="message">The message of the failure; it may hold the {PropertyName} placeholder.</param>
        /// <returns>The rule builder, so another rule or a condition can follow.</returns>
        public static IRuleBuilderOptions<T, string?> MustBeWebsiteAddress<T>(this IRuleBuilder<T, string?> ruleBuilder, string message)
        {
            return ruleBuilder.Must(InputRules.IsWebsiteAddress).WithMessage(message);
        }

        /// <summary>
        /// Refuses a plain-text value that carries an HTML tag (see <see cref="InputRules.ContainsHtmlTag"/>). Never use it on a rich-text field: that one is sanitised, not refused.
        /// </summary>
        /// <typeparam name="T">The type of the object being validated.</typeparam>
        /// <param name="ruleBuilder">The rule builder of a plain-text property.</param>
        /// <param name="message">The message of the failure; it may hold the {PropertyName} placeholder.</param>
        /// <returns>The rule builder, so another rule or a condition can follow.</returns>
        public static IRuleBuilderOptions<T, string?> MustNotContainHtml<T>(this IRuleBuilder<T, string?> ruleBuilder, string message)
        {
            return ruleBuilder.Must(value => !InputRules.ContainsHtmlTag(value)).WithMessage(message);
        }
    }
}
