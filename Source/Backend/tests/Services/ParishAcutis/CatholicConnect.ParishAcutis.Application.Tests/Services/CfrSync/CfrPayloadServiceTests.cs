namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrPayloadService"/>: the diocese, parish, mission and administrator payloads, the trim and cut to the CFR limits with the cut named in the note, the
    /// refusals CFR would make (a blank name, an invalid e-mail) and the skips (an administrator without an e-mail, a first name, a last name or a readable password).
    /// </summary>
    public class CfrPayloadServiceTests
    {
        private readonly CfrPayloadService _service = new();

        [Fact]
        public void BuildDiocese_FullRow_MapsEveryFieldAndJoinsTheAddress()
        {
            var row = CfrSyncRows.Diocese(5);
            row.AddressLine1 = " 1 Main Street ";
            row.AddressLine2 = "Suite 2";
            row.City = "Springfield";
            row.StateName = "Illinois";
            row.ZipCode = "62701";
            row.CountryName = "United States";
            row.Email = "diocese@example.org";
            row.Phone = "555-0101";
            row.Website = "https://diocese.example.org";
            row.ContactPerson = "First Last";

            var result = _service.BuildDiocese(row);

            Assert.Equal(CfrPayloadStatus.Ready, result.Status);
            Assert.Null(result.Message);
            var payload = result.Payload!;
            Assert.Equal(5, payload.ProductDioceseId);
            Assert.Equal("Diocese 5", payload.DioceseName);
            Assert.Equal("D5", payload.Code);
            Assert.Equal("1 Main Street, Suite 2", payload.Address);
            Assert.Equal("Springfield", payload.City);
            Assert.Equal("Illinois", payload.State);
            Assert.Equal("62701", payload.Zip);
            Assert.Equal("United States", payload.Country);
            Assert.Equal("diocese@example.org", payload.ContactEmail);
            Assert.Equal("First Last", payload.ContactPerson);
            Assert.Equal("555-0101", payload.ContactPhone);
            Assert.Equal("https://diocese.example.org", payload.Website);
        }

        [Fact]
        public void BuildDiocese_BlankOptionalValues_AreNull()
        {
            var row = CfrSyncRows.Diocese(5);
            row.Code = "  ";
            row.AddressLine1 = null;
            row.AddressLine2 = string.Empty;

            var payload = _service.BuildDiocese(row).Payload!;

            Assert.Null(payload.Code);
            Assert.Null(payload.Address);
            Assert.Null(payload.City);
            Assert.Null(payload.ContactPerson);
        }

        [Fact]
        public void BuildDiocese_AddressLongerThanTheLimit_IsCutAndTheNoteNamesTheField()
        {
            var row = CfrSyncRows.Diocese(5);
            row.AddressLine1 = new string('a', CfrSyncLimits.CfrDioceseAddressMaxLength);
            row.AddressLine2 = "Suite 2";

            var result = _service.BuildDiocese(row);

            Assert.Equal(CfrPayloadStatus.Ready, result.Status);
            Assert.Equal(CfrSyncLimits.CfrDioceseAddressMaxLength, result.Payload!.Address!.Length);
            Assert.Equal("Address Cut To 255 Characters.", result.Message);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void BuildDiocese_BlankName_IsInvalid(string? name)
        {
            var row = CfrSyncRows.Diocese(5);
            row.Name = name;

            var result = _service.BuildDiocese(row);

            Assert.Equal(CfrPayloadStatus.Invalid, result.Status);
            Assert.Null(result.Payload);
            Assert.Equal(ParishAcutisMessages.CfrSyncDioceseNameMissing, result.Message);
        }

        [Fact]
        public void BuildParish_MainParish_HasNoMainParishAndCarriesTheDioceseAndTheVicariate()
        {
            var row = CfrSyncRows.Parish(40, 5);
            row.VicariateName = "Vicariate One";
            row.AddressLine1 = "2 Church Road";

            var result = _service.BuildParish(row);

            Assert.Equal(CfrPayloadStatus.Ready, result.Status);
            var payload = result.Payload!;
            Assert.Equal(40, payload.ProductParishId);
            Assert.Equal(5, payload.ProductDioceseId);
            Assert.Null(payload.ProductMainParishId);
            Assert.Equal("Parish 40", payload.ParishName);
            Assert.Equal("Vicariate One", payload.VicariateName);
            Assert.Equal("2 Church Road", payload.Address);
        }

        [Fact]
        public void BuildParish_Mission_CarriesTheMainParishId()
        {
            var result = _service.BuildParish(CfrSyncRows.Mission(41, 40, 5));

            Assert.Equal(40, result.Payload!.ProductMainParishId);
            Assert.Equal(41, result.Payload.ProductParishId);
            Assert.Equal(5, result.Payload.ProductDioceseId);
        }

        [Fact]
        public void BuildParish_LongAddressAndVicariate_AreCutToTheirOwnLimits()
        {
            var row = CfrSyncRows.Parish(40, 5);
            row.AddressLine1 = new string('a', 400);
            row.AddressLine2 = new string('b', 400);
            row.VicariateName = new string('v', 150);

            var result = _service.BuildParish(row);

            Assert.Equal(CfrSyncLimits.CfrParishAddressMaxLength, result.Payload!.Address!.Length);
            Assert.Equal(CfrSyncLimits.CfrShortTextMaxLength, result.Payload.VicariateName!.Length);
            Assert.Equal("Vicariate Cut To 100 Characters. Address Cut To 500 Characters.", result.Message);
        }

        [Fact]
        public void BuildParish_BlankName_IsInvalid()
        {
            var row = CfrSyncRows.Parish(40, 5);
            row.Name = " ";

            var result = _service.BuildParish(row);

            Assert.Equal(CfrPayloadStatus.Invalid, result.Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncParishNameMissing, result.Message);
        }

        [Fact]
        public void BuildUser_DioceseAdministrator_UsesTheDioceseEntityTypeAndTheCatholicConnectIds()
        {
            var result = _service.BuildUser(CfrSyncRows.DioceseUser(900, 5));

            Assert.Equal(CfrPayloadStatus.Ready, result.Status);
            var payload = result.Payload!;
            Assert.Equal("900", payload.ExternalUserId);
            Assert.Equal("2", payload.EntityType);
            Assert.Equal(5, payload.ProductOrgId);
            Assert.Equal("admin900@example.org", payload.Email);
            Assert.Equal("First", payload.FirstName);
            Assert.Equal("Last", payload.LastName);
            Assert.Equal(CfrSyncLimits.AdministratorRoleId, payload.RoleId);
            Assert.True(payload.IsActive);
            Assert.False(payload.IsLoginDisabled);
            Assert.Equal(CfrSyncRows.Password, payload.Password);
        }

        [Fact]
        public void BuildUser_ParishAdministrator_UsesTheParishEntityTypeAndTheParishId()
        {
            var payload = _service.BuildUser(CfrSyncRows.ParishUser(901, 40, 5)).Payload!;

            Assert.Equal("3", payload.EntityType);
            Assert.Equal(40, payload.ProductOrgId);
            Assert.Equal("901", payload.ExternalUserId);
        }

        [Fact]
        public void BuildUser_LockedInactiveAccount_IsSentWithTheFlags()
        {
            var row = CfrSyncRows.ParishUser(901, 40, 5);
            row.IsActive = false;
            row.IsLocked = true;

            var payload = _service.BuildUser(row).Payload!;

            Assert.False(payload.IsActive);
            Assert.True(payload.IsLoginDisabled);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void BuildUser_NoEmail_IsSkipped(string? email)
        {
            var row = CfrSyncRows.DioceseUser(900, 5);
            row.Email = email;

            var result = _service.BuildUser(row);

            Assert.Equal(CfrPayloadStatus.Skipped, result.Status);
            Assert.Null(result.Payload);
            Assert.Equal(ParishAcutisMessages.CfrSyncUserEmailMissing, result.Message);
        }

        [Fact]
        public void BuildUser_NoFirstName_IsSkipped()
        {
            var row = CfrSyncRows.DioceseUser(900, 5);
            row.FirstName = " ";

            Assert.Equal(ParishAcutisMessages.CfrSyncUserFirstNameMissing, _service.BuildUser(row).Message);
            Assert.Equal(CfrPayloadStatus.Skipped, _service.BuildUser(row).Status);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void BuildUser_NoLastName_IsSkipped(string? lastName)
        {
            var row = CfrSyncRows.DioceseUser(900, 5);
            row.LastName = lastName;

            var result = _service.BuildUser(row);

            Assert.Equal(CfrPayloadStatus.Skipped, result.Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncUserLastNameMissing, result.Message);
        }

        [Fact]
        public void BuildUser_PasswordCouldNotBeRead_IsSkippedSoCfrDoesNotMailAGeneratedPassword()
        {
            var row = CfrSyncRows.DioceseUser(900, 5);
            row.Password = null;

            var result = _service.BuildUser(row);

            Assert.Equal(CfrPayloadStatus.Skipped, result.Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncUserPasswordUnavailable, result.Message);
        }

        [Theory]
        [InlineData("not-an-email")]
        [InlineData("a b@example.org")]
        public void BuildUser_InvalidEmail_IsInvalid(string email)
        {
            var row = CfrSyncRows.DioceseUser(900, 5);
            row.Email = email;

            var result = _service.BuildUser(row);

            Assert.Equal(CfrPayloadStatus.Invalid, result.Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncEmailInvalid, result.Message);
        }

        [Fact]
        public void BuildUser_PasswordLongerThanCfrAccepts_IsInvalidAndTheMessageHoldsNoPassword()
        {
            var row = CfrSyncRows.DioceseUser(900, 5);
            row.Password = new string('p', CfrSyncLimits.CfrPasswordMaxLength + 1);

            var result = _service.BuildUser(row);

            Assert.Equal(CfrPayloadStatus.Invalid, result.Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncPasswordTooLong, result.Message);
            Assert.DoesNotContain(row.Password, result.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void Build_NullRow_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _service.BuildDiocese(null!));
            Assert.Throws<ArgumentNullException>(() => _service.BuildParish(null!));
            Assert.Throws<ArgumentNullException>(() => _service.BuildUser(null!));
        }
    }
}
