namespace CatholicConnect.JobPortal.API.Tests.Validators.Preference
{
    /// <summary>
    /// Tests for the preference validators (PHASE.md D3-2 and D3-8): valid and empty preferences pass, and each rule refuses its own bad value with its catalog
    /// message; the place picker query keeps the JP2 rules.
    /// </summary>
    public class PreferenceValidatorsTests
    {
        /// <summary>Validates preferences changed by the test and returns the error messages.</summary>
        /// <param name="change">The change to valid preferences.</param>
        /// <returns>The error messages, without duplicates.</returns>
        private static List<string> ErrorsOf(Action<PreferencesDTO> change)
        {
            var input = new PreferencesDTO { EmploymentTypeIds = [1, 2], WorkplaceTypeIds = [1], Places = [Place(AudienceKind.Diocese, 21), Place(AudienceKind.Parish, 1001)], OpenToWork = true };
            change(input);
            return [.. new PreferencesDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage).Distinct()];
        }

        /// <summary>Builds one place.</summary>
        /// <param name="kind">The kind of place.</param>
        /// <param name="id">The place id.</param>
        /// <returns>The place.</returns>
        private static PreferencePlaceDTO Place(AudienceKind kind, int id)
        {
            return new PreferencePlaceDTO { Kind = (int)kind, Id = id };
        }

        /// <summary>Validates a picker query and returns the error messages.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The error messages, without duplicates.</returns>
        private static List<string> ErrorsOf(PreferencePlaceQueryDTO query)
        {
            return [.. new PreferencePlaceQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage).Distinct()];
        }

        [Fact]
        public void Validate_ValidAndEmpty_AreValid()
        {
            Assert.Empty(ErrorsOf(_ => { }));
            Assert.Empty(ErrorsOf(input =>
            {
                input.EmploymentTypeIds = [];
                input.WorkplaceTypeIds = [];
                input.Places = [];
                input.OpenToWork = false;
            }));
        }

        [Fact]
        public void Validate_AListMissing_IsRefused()
        {
            Assert.Contains(JobPortalMessages.PreferenceListsRequired, ErrorsOf(input => input.Places = null));
            Assert.Contains(JobPortalMessages.PreferenceListsRequired, ErrorsOf(input => input.EmploymentTypeIds = null));
            Assert.Contains(JobPortalMessages.PreferenceListsRequired, ErrorsOf(input => input.WorkplaceTypeIds = null));
        }

        [Fact]
        public void Validate_TypeIdsNotValid_AreRefused()
        {
            Assert.Contains(JobPortalMessages.PreferenceTypeInvalid, ErrorsOf(input => input.EmploymentTypeIds = [1, 1]));
            Assert.Contains(JobPortalMessages.PreferenceTypeInvalid, ErrorsOf(input => input.WorkplaceTypeIds = [0]));
            Assert.Contains(JobPortalMessages.PreferenceTypeInvalid, ErrorsOf(input => input.EmploymentTypeIds = [byte.MaxValue + 1]));
            Assert.Contains(JobPortalMessages.PreferenceTypeInvalid, ErrorsOf(input => input.WorkplaceTypeIds = [.. Enumerable.Range(1, PreferenceLimits.TypesMax + 1)]));
        }

        [Fact]
        public void Validate_SixPlaces_IsRefused()
        {
            Assert.Contains(JobPortalMessages.PreferencePlacesTooMany, ErrorsOf(input => input.Places = [.. Enumerable.Range(1, PreferenceLimits.PlacesMax + 1).Select(id => Place(AudienceKind.Parish, id))]));
        }

        [Fact]
        public void Validate_PlaceNotValidOrTwice_IsRefused()
        {
            Assert.Contains(JobPortalMessages.PreferenceChoiceInvalid, ErrorsOf(input => input.Places = [Place(AudienceKind.Everyone, 0)]));
            Assert.Contains(JobPortalMessages.PreferenceChoiceInvalid, ErrorsOf(input => input.Places = [Place(AudienceKind.Parish, 0)]));
            Assert.Contains(JobPortalMessages.PreferenceChoiceInvalid, ErrorsOf(input => input.Places = [Place(AudienceKind.Parish, 9), Place(AudienceKind.Parish, 9)]));
            Assert.Contains(JobPortalMessages.PreferenceChoiceInvalid, ErrorsOf(input => input.Places = [null!]));
            Assert.Empty(ErrorsOf(input => input.Places = [Place(AudienceKind.Diocese, 9), Place(AudienceKind.Parish, 9)]));
        }

        [Fact]
        public void Query_Valid_IsValid()
        {
            Assert.Empty(ErrorsOf(new PreferencePlaceQueryDTO { PlaceKind = (int)AudienceKind.Vicariate, DioceseId = 21, Search = "St", SortBy = "Name" }));
        }

        [Fact]
        public void Query_EachRule_RefusesItsValue()
        {
            Assert.Contains(JobPortalMessages.PlaceKindInvalid, ErrorsOf(new PreferencePlaceQueryDTO { PlaceKind = (int)AudienceKind.Everyone }));
            Assert.Contains(JobPortalMessages.DioceseFilterInvalid, ErrorsOf(new PreferencePlaceQueryDTO { PlaceKind = (int)AudienceKind.Parish, DioceseId = 0 }));
            Assert.Contains(ValidationMessages.SortByInvalid, ErrorsOf(new PreferencePlaceQueryDTO { PlaceKind = (int)AudienceKind.Parish, SortBy = "Id" }));
        }
    }
}
