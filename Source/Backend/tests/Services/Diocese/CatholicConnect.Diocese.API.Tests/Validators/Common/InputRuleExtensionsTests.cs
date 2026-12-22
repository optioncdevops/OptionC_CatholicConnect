namespace CatholicConnect.Diocese.API.Tests.Validators.Common
{
    /// <summary>
    /// Tests for <see cref="InputRuleExtensions"/>: each rule fails with the message it was given and lets an empty value through.
    /// </summary>
    public class InputRuleExtensionsTests
    {
        /// <summary>
        /// The object the rules are tried on.
        /// </summary>
        public class Sample
        {
            /// <summary>Gets or sets the phone number.</summary>
            public string? Phone { get; set; }

            /// <summary>Gets or sets the city.</summary>
            public string? City { get; set; }

            /// <summary>Gets or sets the website.</summary>
            public string? Website { get; set; }

            /// <summary>Gets or sets the name.</summary>
            public string? Name { get; set; }
        }

        /// <summary>
        /// A validator that uses every rule with a message that holds the {PropertyName} placeholder.
        /// </summary>
        public class SampleValidator: FluentValidation.AbstractValidator<Sample>
        {
            /// <summary>
            /// Declares one rule per property.
            /// </summary>
            public SampleValidator()
            {
                RuleFor(input => input.Phone).MustBeUsPhoneNumber("{PropertyName} is not a phone number.");
                RuleFor(input => input.City).MustBeCityName("{PropertyName} is not a city.");
                RuleFor(input => input.Website).MustBeWebsiteAddress("{PropertyName} is not a website.");
                RuleFor(input => input.Name).MustNotContainHtml("{PropertyName} has a tag.");
            }
        }

        private readonly SampleValidator _validator = new();

        /// <summary>
        /// Empty values pass every rule.
        /// </summary>
        [Fact]
        public void Validate_EmptyValues_IsValid()
        {
            Assert.True(_validator.Validate(new Sample()).IsValid);
            Assert.True(_validator.Validate(new Sample { Phone = string.Empty, City = " ", Website = string.Empty, Name = string.Empty }).IsValid);
        }

        /// <summary>
        /// Good values pass every rule.
        /// </summary>
        [Fact]
        public void Validate_GoodValues_IsValid()
        {
            Assert.True(_validator.Validate(new Sample { Phone = "(415) 555-2671", City = "St. Louis", Website = "https://www.example.org", Name = "Archdiocese of Cincinnati" }).IsValid);
        }

        /// <summary>
        /// Each bad value fails its own rule with the given message and the humanised property name.
        /// </summary>
        [Fact]
        public void Validate_BadValues_FailEachRuleWithItsMessage()
        {
            var result = _validator.Validate(new Sample { Phone = "(000) 000-0000", City = "12345 @#$", Website = "http://x", Name = "<b>Name</b>" });

            Assert.Equal(4, result.Errors.Count);
            Assert.Contains(result.Errors, error => error.PropertyName == nameof(Sample.Phone) && error.ErrorMessage == "Phone is not a phone number.");
            Assert.Contains(result.Errors, error => error.PropertyName == nameof(Sample.City) && error.ErrorMessage == "City is not a city.");
            Assert.Contains(result.Errors, error => error.PropertyName == nameof(Sample.Website) && error.ErrorMessage == "Website is not a website.");
            Assert.Contains(result.Errors, error => error.PropertyName == nameof(Sample.Name) && error.ErrorMessage == "Name has a tag.");
        }
    }
}
