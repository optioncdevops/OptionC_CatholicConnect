namespace CatholicConnect.JobPortal.API.Validators.Preference
{
    /// <summary>
    /// FluentValidation validator for one PreferencePlaceDTO (PHASE.md D3-8): a kind of diocese, deanery (vicariate) or parish (AudienceKind 1 to 3) and an id above 0.
    /// Whether the place exists and is live is the procedure's rule.
    /// </summary>
    public class PreferencePlaceDTOValidator: AbstractValidator<PreferencePlaceDTO>
    {
        /// <summary>
        /// Declares the rules of one place.
        /// </summary>
        public PreferencePlaceDTOValidator()
        {
            RuleFor(place => place.Kind).InclusiveBetween((int)AudienceKind.Diocese, (int)AudienceKind.Parish).WithMessage(JobPortalMessages.PreferenceChoiceInvalid);
            RuleFor(place => place.Id).GreaterThan(0).WithMessage(JobPortalMessages.PreferenceChoiceInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PreferencesDTO (Save of Job Preferences, D3-2 and D3-8): the three lists sent (empty allowed), at most
    /// PreferenceLimits.TypesMax employment and workplace type ids of 1 to 255 each once, at most PreferenceLimits.PlacesMax places, each valid
    /// (PreferencePlaceDTOValidator) and each once. Open to Work for a minor and a place that is not live are refused by usp_Preference_Manage ActionId 2 (422).
    /// </summary>
    public class PreferencesDTOValidator: AbstractValidator<PreferencesDTO>
    {
        /// <summary>
        /// Declares the rules of the preferences.
        /// </summary>
        public PreferencesDTOValidator()
        {
            RuleFor(input => input).Must(input => input.EmploymentTypeIds is not null && input.WorkplaceTypeIds is not null && input.Places is not null).WithMessage(JobPortalMessages.PreferenceListsRequired).OverridePropertyName(nameof(PreferencesDTO.Places));
            RuleFor(input => input.EmploymentTypeIds).Must(ids => ids!.Count <= PreferenceLimits.TypesMax && ids.TrueForAll(id => id is >= (int)DefaultNumber.One and <= byte.MaxValue) && ids.Distinct().Count() == ids.Count).WithMessage(JobPortalMessages.PreferenceTypeInvalid).When(input => input.EmploymentTypeIds is not null);
            RuleFor(input => input.WorkplaceTypeIds).Must(ids => ids!.Count <= PreferenceLimits.TypesMax && ids.TrueForAll(id => id is >= (int)DefaultNumber.One and <= byte.MaxValue) && ids.Distinct().Count() == ids.Count).WithMessage(JobPortalMessages.PreferenceTypeInvalid).When(input => input.WorkplaceTypeIds is not null);
            RuleFor(input => input.Places).Must(places => places!.Count <= PreferenceLimits.PlacesMax).WithMessage(JobPortalMessages.PreferencePlacesTooMany).When(input => input.Places is not null);
            RuleForEach(input => input.Places).NotNull().WithMessage(JobPortalMessages.PreferenceChoiceInvalid).SetValidator(new PreferencePlaceDTOValidator());
            RuleFor(input => input.Places).Must(places => places!.Where(place => place is not null).DistinctBy(place => (place!.Kind, place.Id)).Count() == places!.Count(place => place is not null)).WithMessage(JobPortalMessages.PreferenceChoiceInvalid).When(input => input.Places is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for PreferencePlaceQueryDTO (the place picker of Job Preferences): the paging and search of PagedQueryDTOValidator, a kind of
    /// diocese, deanery (vicariate) or parish, a diocese filter above 0 when sent, and no sort other than by name.
    /// </summary>
    public class PreferencePlaceQueryDTOValidator: AbstractValidator<PreferencePlaceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the picker query.
        /// </summary>
        public PreferencePlaceQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => PreferenceLimits.SortColumns.Contains(sortBy, StringComparer.OrdinalIgnoreCase)).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrWhiteSpace(input.SortBy));
            RuleFor(input => input.PlaceKind).InclusiveBetween((int)AudienceKind.Diocese, (int)AudienceKind.Parish).WithMessage(JobPortalMessages.PlaceKindInvalid);
            RuleFor(input => input.DioceseId).GreaterThan(0).WithMessage(JobPortalMessages.DioceseFilterInvalid).When(input => input.DioceseId.HasValue);
        }
    }
}
