namespace CatholicConnect.Core.Tests.Support
{
    /// <summary>
    /// Test DTO validated by <see cref="SampleDtoValidator"/>.
    /// </summary>
    public sealed class SampleDto
    {
        /// <summary>
        /// Gets or sets the name; required.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the age; must be greater than zero.
        /// </summary>
        public int Age { get; set; }
    }

    /// <summary>
    /// Second test DTO validated by <see cref="OtherDtoValidator"/>.
    /// </summary>
    public sealed class OtherDto
    {
        /// <summary>
        /// Gets or sets the code; required.
        /// </summary>
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>
    /// Test DTO that has no validator registered.
    /// </summary>
    public sealed class UnvalidatedDto
    {
        /// <summary>
        /// Gets or sets a free text value.
        /// </summary>
        public string Text { get; set; } = string.Empty;
    }
}
