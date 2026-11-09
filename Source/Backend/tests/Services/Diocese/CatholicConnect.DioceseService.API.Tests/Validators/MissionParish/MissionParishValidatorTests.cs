namespace CatholicConnect.Diocese.API.Tests.Validators.MissionParish
{
    /// <summary>
    /// Tests for <see cref="MissionParishDTOValidator"/>, <see cref="MissionParishUpdateDTOValidator"/> and
    /// <see cref="MissionParishQueryDTOValidator"/>: the parish it belongs to, the identifier and the shared place rules.
    /// </summary>
    public class MissionParishValidatorTests
    {
        private static MissionParishDTO Valid()
        {
            return new MissionParishDTO
            {
                MainParishId = 4,
                Name = "St. Joseph Chapel",
                Patron = "St. Joseph",
                StartedOn = new DateTime(2001, 1, 1),
                EstablishedOn = new DateTime(2001, 3, 1),
                AddressLine1 = "2 Hill Road",
                City = "Springfield",
                StateId = 3,
                CountryId = 1,
                ZipCode = "12345-6789",
                Mobile = "+1 555 555 0102",
                Email = "chapel@example.org"
            };
        }

        [Fact]
        public void Add_CompleteForm_IsValid()
        {
            Assert.True(new MissionParishDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_WithoutMainParish_Fails()
        {
            var input = Valid();
            input.MainParishId = 0;

            Assert.Equal(DioceseMessages.MainParishRequired, Assert.Single(new MissionParishDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Add_EmptyForm_ListsThePlaceRules()
        {
            var messages = new MissionParishDTOValidator().Validate(new MissionParishDTO()).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DioceseMessages.NameRequired, messages);
            Assert.Contains(DioceseMessages.PatronRequired, messages);
            Assert.Contains(DioceseMessages.MainParishRequired, messages);
        }

        [Fact]
        public void Update_WithoutId_Fails()
        {
            var valid = Valid();
            var input = new MissionParishUpdateDTO
            {
                MainParishId = valid.MainParishId,
                Name = valid.Name,
                Patron = valid.Patron,
                StartedOn = valid.StartedOn,
                EstablishedOn = valid.EstablishedOn,
                AddressLine1 = valid.AddressLine1,
                City = valid.City,
                StateId = valid.StateId,
                CountryId = valid.CountryId,
                ZipCode = valid.ZipCode,
                Mobile = valid.Mobile,
                Email = valid.Email
            };

            Assert.Equal(DioceseMessages.MissionParishIdRequired, Assert.Single(new MissionParishUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Query_ZeroMainParish_Fails()
        {
            Assert.Contains(new MissionParishQueryDTOValidator().Validate(new MissionParishQueryDTO { MainParishId = 0 }).Errors, error => error.ErrorMessage == DioceseMessages.MainParishRequired);
        }
    }
}
