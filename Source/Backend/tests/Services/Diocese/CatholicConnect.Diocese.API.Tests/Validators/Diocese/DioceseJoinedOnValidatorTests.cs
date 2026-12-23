namespace CatholicConnect.Diocese.API.Tests.Validators.Diocese
{
    /// <summary>
    /// Tests for the four joined on dates of <see cref="DioceseDTOValidator"/>: each is optional, never in the future and never before 1 January 1500.
    /// </summary>
    public class DioceseJoinedOnValidatorTests
    {
        private readonly DioceseDTOValidator _validator = new();

        private static DioceseDTO Valid()
        {
            return new DioceseDTO
            {
                Name = "Diocese",
                StartedOn = new DateTime(2001, 1, 1),
                EstablishedOn = new DateTime(2001, 6, 1),
                AddressLine1 = "1 Square",
                City = "City",
                StateId = 5,
                ZipCode = "95014",
                CountryId = 1,
                Email = "office@example.org",
                Mobile = "(555) 555-0101",
                BishopId = 3,
                BishopSecretaryId = 4,
                VicarGeneralId = 5,
                AdministratorId = 3
            };
        }

        /// <summary>Sets the joined on date of one of the four offices.</summary>
        /// <param name="input">The form.</param>
        /// <param name="role">The office.</param>
        /// <param name="date">The date, or null.</param>
        private static void Set(DioceseDTO input, DioceseLeadershipRole role, DateTime? date)
        {
            switch (role)
            {
                case DioceseLeadershipRole.Bishop:
                    input.BishopJoinedOn = date;
                    break;
                case DioceseLeadershipRole.BishopSecretary:
                    input.BishopSecretaryJoinedOn = date;
                    break;
                case DioceseLeadershipRole.VicarGeneral:
                    input.VicarGeneralJoinedOn = date;
                    break;
                case DioceseLeadershipRole.Administrator:
                    input.AdministratorJoinedOn = date;
                    break;
                default:
                    break;
            }
        }

        /// <summary>The joined on dates are optional.</summary>
        [Fact]
        public void Validate_NoJoinedOnDates_IsValid()
        {
            Assert.True(_validator.Validate(Valid()).IsValid);
        }

        /// <summary>A past date, and today, are accepted for every office.</summary>
        /// <param name="role">The office.</param>
        [Theory]
        [InlineData(DioceseLeadershipRole.Bishop)]
        [InlineData(DioceseLeadershipRole.BishopSecretary)]
        [InlineData(DioceseLeadershipRole.VicarGeneral)]
        [InlineData(DioceseLeadershipRole.Administrator)]
        public void Validate_PastJoinedOnDate_IsValid(DioceseLeadershipRole role)
        {
            var input = Valid();
            Set(input, role, new DateTime(2015, 3, 4));
            Assert.True(_validator.Validate(input).IsValid);

            Set(input, role, DateTime.UtcNow.Date);
            Assert.True(_validator.Validate(input).IsValid);
        }

        /// <summary>The first day of 1500 is accepted.</summary>
        [Fact]
        public void Validate_JoinedOnOnTheFirstDayOfTheEarliestYear_IsValid()
        {
            var input = Valid();
            input.BishopJoinedOn = new DateTime(DateLimits.EarliestYear, 1, 1);

            Assert.True(_validator.Validate(input).IsValid);
        }

        /// <summary>A date in the future is refused for every office.</summary>
        /// <param name="role">The office.</param>
        [Theory]
        [InlineData(DioceseLeadershipRole.Bishop)]
        [InlineData(DioceseLeadershipRole.BishopSecretary)]
        [InlineData(DioceseLeadershipRole.VicarGeneral)]
        [InlineData(DioceseLeadershipRole.Administrator)]
        public void Validate_FutureJoinedOnDate_Fails(DioceseLeadershipRole role)
        {
            var input = Valid();
            Set(input, role, DateTime.UtcNow.Date.AddDays(3));

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.LeadershipJoinedOnInFuture);
        }

        /// <summary>A date before 1 January 1500 is refused for every office.</summary>
        /// <param name="role">The office.</param>
        [Theory]
        [InlineData(DioceseLeadershipRole.Bishop)]
        [InlineData(DioceseLeadershipRole.BishopSecretary)]
        [InlineData(DioceseLeadershipRole.VicarGeneral)]
        [InlineData(DioceseLeadershipRole.Administrator)]
        public void Validate_JoinedOnBeforeTheEarliestYear_Fails(DioceseLeadershipRole role)
        {
            var input = Valid();
            Set(input, role, new DateTime(1499, 12, 31));

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.LeadershipJoinedOnTooEarly);
        }
    }
}
