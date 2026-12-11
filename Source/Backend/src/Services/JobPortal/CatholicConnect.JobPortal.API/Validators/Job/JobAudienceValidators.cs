namespace CatholicConnect.JobPortal.API.Validators.Job
{
    /// <summary>
    /// FluentValidation validator for one AudiencePlaceDTO (phase JP2, PHASE.md section 2): a kind of 0 to 3 (AudienceKind), an id of 0 for Everyone and above 0
    /// for a diocese, deanery (vicariate) or parish. Whether the place exists, is live and (for a Parish Poster) is one of its own is the procedure's rule.
    /// </summary>
    public class AudiencePlaceDTOValidator: AbstractValidator<AudiencePlaceDTO>
    {
        /// <summary>
        /// Declares the rules of one place.
        /// </summary>
        public AudiencePlaceDTOValidator()
        {
            RuleFor(place => place.PlaceKind).InclusiveBetween((int)AudienceKind.Everyone, (int)AudienceKind.Parish).WithMessage(JobPortalMessages.AudienceInvalid);
            RuleFor(place => place.PlaceId).Equal(0).WithMessage(JobPortalMessages.AudienceInvalid).When(place => place.PlaceKind == (int)AudienceKind.Everyone);
            RuleFor(place => place.PlaceId).GreaterThan(0).WithMessage(JobPortalMessages.AudienceInvalid).When(place => place.PlaceKind is >= (int)AudienceKind.Diocese and <= (int)AudienceKind.Parish);
        }
    }

    /// <summary>
    /// FluentValidation validator for one AudienceGroupDTO (phase JP8 D8-15): a kind id of 1 to 255 (a tinyint of JobPortal.AudienceGroupKind) and a group id of 0
    /// or more (0 for a role kind). Whether the kind is active and the group exists, is live and may be chosen by the poster is the procedure's rule (-11).
    /// </summary>
    public class AudienceGroupDTOValidator: AbstractValidator<AudienceGroupDTO>
    {
        /// <summary>
        /// Declares the rules of one group.
        /// </summary>
        public AudienceGroupDTOValidator()
        {
            RuleFor(group => group.GroupKind).InclusiveBetween(1, byte.MaxValue).WithMessage(JobPortalMessages.AudienceGroupInvalid);
            RuleFor(group => group.GroupId).GreaterThanOrEqualTo(0).WithMessage(JobPortalMessages.AudienceGroupInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for JobAudienceDTO (Save of the Who Can See This Job step): a job id above 0 and a place list that is sent, holds at most
    /// AudienceLimits.PlacesMax places, each valid (AudiencePlaceDTOValidator) and each once, with Everyone only alone. An empty list is valid: the job then has no
    /// audience and cannot be published or reopened. The group list (phase JP8) must be sent (a missing list is never "no groups": a stale client must not clear a
    /// limit and widen the audience), holds at most AudienceLimits.GroupsMax groups, each valid (AudienceGroupDTOValidator) and each once; an empty list means no
    /// group limit. The version read by GetJobAudience must be sent (script 778). JobPortal.usp_JobAudience_Manage checks the same rules again.
    /// </summary>
    public class JobAudienceDTOValidator: AbstractValidator<JobAudienceDTO>
    {
        /// <summary>
        /// Declares the rules of the audience.
        /// </summary>
        public JobAudienceDTOValidator()
        {
            RuleFor(input => input.JobId).GreaterThan(0).WithMessage(JobPortalMessages.JobIdRequired);
            RuleFor(input => input.Places).NotNull().WithMessage(JobPortalMessages.AudienceRequired);
            RuleFor(input => input.Places).Must(places => places!.Count <= AudienceLimits.PlacesMax).WithMessage(JobPortalMessages.AudienceTooManyPlaces).When(input => input.Places is not null);
            RuleForEach(input => input.Places).NotNull().WithMessage(JobPortalMessages.AudienceInvalid).SetValidator(new AudiencePlaceDTOValidator());
            RuleFor(input => input.Places).Must(places => places!.Count == 1 || !places.Exists(place => place?.PlaceKind == (int)AudienceKind.Everyone)).WithMessage(JobPortalMessages.AudienceEveryoneExclusive).When(input => input.Places is not null);
            RuleFor(input => input.Places).Must(places => places!.Where(place => place is not null).DistinctBy(place => (place.PlaceKind, place.PlaceId)).Count() == places!.Count(place => place is not null)).WithMessage(JobPortalMessages.AudiencePlacesNotUnique).When(input => input.Places is not null);
            RuleFor(input => input.Version).NotNull().WithMessage(JobPortalMessages.AudienceVersionRequired);
            RuleFor(input => input.Groups).NotNull().WithMessage(JobPortalMessages.AudienceGroupsRequired);
            RuleFor(input => input.Groups).Must(groups => groups!.Count <= AudienceLimits.GroupsMax).WithMessage(JobPortalMessages.AudienceTooManyGroups).When(input => input.Groups is not null);
            RuleForEach(input => input.Groups).NotNull().WithMessage(JobPortalMessages.AudienceGroupInvalid).SetValidator(new AudienceGroupDTOValidator());
            RuleFor(input => input.Groups).Must(groups => groups!.Where(group => group is not null).DistinctBy(group => (group.GroupKind, group.GroupId)).Count() == groups!.Count(group => group is not null)).WithMessage(JobPortalMessages.AudienceGroupsNotUnique).When(input => input.Groups is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for AudiencePlaceQueryDTO (the place picker): the paging and search of PagedQueryDTOValidator, a kind of diocese, deanery
    /// (vicariate) or parish, a diocese filter above 0 when sent, and no sort other than by name.
    /// </summary>
    public class AudiencePlaceQueryDTOValidator: AbstractValidator<AudiencePlaceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the picker query.
        /// </summary>
        public AudiencePlaceQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => AudienceLimits.SortColumns.Contains(sortBy, StringComparer.OrdinalIgnoreCase)).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrWhiteSpace(input.SortBy));
            RuleFor(input => input.PlaceKind).InclusiveBetween((int)AudienceKind.Diocese, (int)AudienceKind.Parish).WithMessage(JobPortalMessages.PlaceKindInvalid);
            RuleFor(input => input.DioceseId).GreaterThan(0).WithMessage(JobPortalMessages.DioceseFilterInvalid).When(input => input.DioceseId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for AudienceGroupQueryDTO (the group picker, phase JP8 D8-15): the paging and search (up to 100 characters) of
    /// PagedQueryDTOValidator, a page size of at most AudienceLimits.GroupPageSizeMax (50), a kind id of 1 to 255, a diocese filter above 0 when sent, and no sort other than by name. Whether
    /// the kind has choices is the procedure's rule (-6, 422).
    /// </summary>
    public class AudienceGroupQueryDTOValidator: AbstractValidator<AudienceGroupQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the group picker query.
        /// </summary>
        public AudienceGroupQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => AudienceLimits.SortColumns.Contains(sortBy, StringComparer.OrdinalIgnoreCase)).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrWhiteSpace(input.SortBy));
            RuleFor(input => input.PageSize).LessThanOrEqualTo(AudienceLimits.GroupPageSizeMax).WithMessage(JobPortalMessages.GroupPageSizeInvalid);
            RuleFor(input => input.GroupKind).InclusiveBetween(1, byte.MaxValue).WithMessage(JobPortalMessages.GroupKindInvalid);
            RuleFor(input => input.DioceseId).GreaterThan(0).WithMessage(JobPortalMessages.DioceseFilterInvalid).When(input => input.DioceseId.HasValue);
        }
    }
}
