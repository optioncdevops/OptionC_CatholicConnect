namespace CatholicConnect.ParishAcutis.API.Tests.Validators.Role
{
    /// <summary>
    /// Tests for <see cref="RoleDTOValidator"/>, <see cref="RoleUpdateDTOValidator"/>, <see cref="RoleKeyDTOValidator"/> and <see cref="RoleQueryDTOValidator"/>: a valid request
    /// passes and each failing rule gives its catalog message.
    /// </summary>
    public class RoleValidatorTests
    {
        /// <summary>
        /// A name within the column size passes.
        /// </summary>
        [Fact]
        public void Add_ValidName_IsValid()
        {
            Assert.True(new RoleDTOValidator().Validate(new RoleDTO { Name = "Auditor" }).IsValid);
        }

        /// <summary>
        /// An empty or blank name fails with the required message.
        /// </summary>
        /// <param name="name">The name.</param>
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Add_NameMissing_FailsWithNameRequired(string name)
        {
            string[] messages = [.. new RoleDTOValidator().Validate(new RoleDTO { Name = name }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([RoleMessages.NameRequired], messages);
        }

        /// <summary>
        /// A name of 50 characters passes and one of 51 fails.
        /// </summary>
        [Fact]
        public void Add_NameLength_IsCheckedAgainstTheColumnSize()
        {
            Assert.True(new RoleDTOValidator().Validate(new RoleDTO { Name = new string('a', RoleLimits.NameMaxLength) }).IsValid);

            string[] messages = [.. new RoleDTOValidator().Validate(new RoleDTO { Name = new string('a', RoleLimits.NameMaxLength + 1) }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([RoleMessages.NameTooLong], messages);
        }

        /// <summary>
        /// A valid update passes.
        /// </summary>
        [Fact]
        public void Update_ValidRequest_IsValid()
        {
            Assert.True(new RoleUpdateDTOValidator().Validate(new RoleUpdateDTO { Id = 4, Name = "Auditor" }).IsValid);
        }

        /// <summary>
        /// An update without an identifier fails with the identifier message.
        /// </summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Update_IdNotPositive_FailsWithIdRequired(int id)
        {
            string[] messages = [.. new RoleUpdateDTOValidator().Validate(new RoleUpdateDTO { Id = id, Name = "Auditor" }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([RoleMessages.IdRequired], messages);
        }

        /// <summary>
        /// An update with an empty name fails with the required message.
        /// </summary>
        [Fact]
        public void Update_NameMissing_FailsWithNameRequired()
        {
            string[] messages = [.. new RoleUpdateDTOValidator().Validate(new RoleUpdateDTO { Id = 4, Name = string.Empty }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([RoleMessages.NameRequired], messages);
        }

        /// <summary>
        /// A positive key passes and a non-positive one fails.
        /// </summary>
        [Fact]
        public void Key_PositiveId_IsValidAndZeroFails()
        {
            Assert.True(new RoleKeyDTOValidator().Validate(new RoleKeyDTO { Id = 4 }).IsValid);

            string[] messages = [.. new RoleKeyDTOValidator().Validate(new RoleKeyDTO { Id = 0 }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([RoleMessages.IdRequired], messages);
        }

        /// <summary>
        /// The default query passes and a page size of zero fails (the shared paging rules run).
        /// </summary>
        [Fact]
        public void Query_DefaultPassesAndPageSizeZeroFails()
        {
            Assert.True(new RoleQueryDTOValidator().Validate(new RoleQueryDTO()).IsValid);
            Assert.False(new RoleQueryDTOValidator().Validate(new RoleQueryDTO { PageSize = 0 }).IsValid);
        }
    }
}
