namespace CatholicConnect.Parish.API.Validators.WorshipPlanner
{
    /// <summary>
    /// FluentValidation validator for WorshipServiceBaseDTO: the title, the date, the start, the end (after the start) and the place required, every text within
    /// its column or the request bound. Whether the title is free and the start not taken in the parish are rules of the procedure.
    /// </summary>
    public class WorshipServiceBaseDTOValidator: AbstractValidator<WorshipServiceBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the service forms.
        /// </summary>
        public WorshipServiceBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.WorshipServiceTitleRequired).MaximumLength(WorshipPlannerLimits.ServiceTitleMaxLength).WithMessage(ParishMessages.WorshipServiceTitleTooLong);
            RuleFor(input => input.ServiceDate).NotNull().WithMessage(ParishMessages.WorshipServiceDateRequired);
            RuleFor(input => input.StartsAt).NotNull().WithMessage(ParishMessages.WorshipServiceStartRequired);
            RuleFor(input => input.EndsAt).NotNull().WithMessage(ParishMessages.WorshipServiceEndRequired)
                .Must((input, endsAt) => input.StartsAt is null || endsAt > input.StartsAt).WithMessage(ParishMessages.WorshipEndTimeInvalid);
            RuleFor(input => input.Place).NotEmpty().WithMessage(ParishMessages.WorshipServicePlaceRequired).MaximumLength(WorshipPlannerLimits.PlaceMaxLength).WithMessage(ParishMessages.WorshipServicePlaceTooLong);
            RuleFor(input => input.ScheduleMemo).MaximumLength(WorshipPlannerLimits.ScheduleMemoMaxLength).WithMessage(ParishMessages.WorshipServiceMemoTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipServiceDTO (add): the shared rules.
    /// </summary>
    public class WorshipServiceDTOValidator: AbstractValidator<WorshipServiceDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public WorshipServiceDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new WorshipServiceBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipServiceUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class WorshipServiceUpdateDTOValidator: AbstractValidator<WorshipServiceUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public WorshipServiceUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new WorshipServiceBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.WorshipServiceInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipServiceCloneDTO (clone): the shared rules of the new service and the source. Whether the source is a live service
    /// of the parish is a rule of the procedure.
    /// </summary>
    public class WorshipServiceCloneDTOValidator: AbstractValidator<WorshipServiceCloneDTO>
    {
        /// <summary>
        /// Declares the rules of the clone form.
        /// </summary>
        public WorshipServiceCloneDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new WorshipServiceBaseDTOValidator());
            RuleFor(input => input.SourceId).GreaterThan(0).WithMessage(ParishMessages.WorshipServiceInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipServiceQueryDTO: the shared paging, search and sort rules, and the sort column one of serviceDate or title.
    /// </summary>
    public class WorshipServiceQueryDTOValidator: AbstractValidator<WorshipServiceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the services list query.
        /// </summary>
        public WorshipServiceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is WorshipPlannerLimits.SortByServiceDate or WorshipPlannerLimits.SortByTitle).WithMessage(ValidationMessages.SortByInvalid)
                .When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipTemplateQueryDTO: the shared paging, search and sort rules, and the sort column one of templatedAt or title.
    /// </summary>
    public class WorshipTemplateQueryDTOValidator: AbstractValidator<WorshipTemplateQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the templates list query.
        /// </summary>
        public WorshipTemplateQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is WorshipPlannerLimits.SortByTemplatedAt or WorshipPlannerLimits.SortByTitle).WithMessage(ValidationMessages.SortByInvalid)
                .When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for OfficeTimingDTO: a week day (1 Monday to 7 Sunday), the opening and the closing time, the closing after the opening.
    /// </summary>
    public class OfficeTimingDTOValidator: AbstractValidator<OfficeTimingDTO>
    {
        /// <summary>
        /// Declares the rules of one office period.
        /// </summary>
        public OfficeTimingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DayId).InclusiveBetween(WorshipPlannerLimits.FirstWeekDay, WorshipPlannerLimits.LastWeekDay).WithMessage(ParishMessages.OfficeTimingDayInvalid);
            RuleFor(input => input.OpensAt).NotNull().WithMessage(ParishMessages.OfficeTimingOpensRequired);
            RuleFor(input => input.ClosesAt).NotNull().WithMessage(ParishMessages.OfficeTimingClosesRequired)
                .Must((input, closesAt) => closesAt > input.OpensAt).WithMessage(ParishMessages.OfficeTimingClosesInvalid).When(input => input.OpensAt is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipSettingDTO: every time is optional; when both times of a pair are given, the end is after the start. The office
    /// periods (script 887): a list (empty when the office keeps no hours), at most 21, each valid (OfficeTimingDTOValidator), no two of the same day overlapping.
    /// </summary>
    public class WorshipSettingDTOValidator: AbstractValidator<WorshipSettingDTO>
    {
        /// <summary>
        /// Declares the rules of the settings form.
        /// </summary>
        public WorshipSettingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.WeekdayMassEndsAt).Must((input, endsAt) => endsAt > input.WeekdayMassStartsAt).WithMessage(ParishMessages.WorshipEndTimeInvalid)
                .When(input => input.WeekdayMassStartsAt is not null && input.WeekdayMassEndsAt is not null);
            RuleFor(input => input.WeekdayRehearsalEndsAt).Must((input, endsAt) => endsAt > input.WeekdayRehearsalStartsAt).WithMessage(ParishMessages.WorshipEndTimeInvalid)
                .When(input => input.WeekdayRehearsalStartsAt is not null && input.WeekdayRehearsalEndsAt is not null);
            RuleFor(input => input.SundayMassEndsAt).Must((input, endsAt) => endsAt > input.SundayMassStartsAt).WithMessage(ParishMessages.WorshipEndTimeInvalid)
                .When(input => input.SundayMassStartsAt is not null && input.SundayMassEndsAt is not null);
            RuleFor(input => input.SundayRehearsalEndsAt).Must((input, endsAt) => endsAt > input.SundayRehearsalStartsAt).WithMessage(ParishMessages.WorshipEndTimeInvalid)
                .When(input => input.SundayRehearsalStartsAt is not null && input.SundayRehearsalEndsAt is not null);
            RuleFor(input => input.SpecialMassEndsAt).Must((input, endsAt) => endsAt > input.SpecialMassStartsAt).WithMessage(ParishMessages.WorshipEndTimeInvalid)
                .When(input => input.SpecialMassStartsAt is not null && input.SpecialMassEndsAt is not null);
            RuleFor(input => input.SpecialRehearsalEndsAt).Must((input, endsAt) => endsAt > input.SpecialRehearsalStartsAt).WithMessage(ParishMessages.WorshipEndTimeInvalid)
                .When(input => input.SpecialRehearsalStartsAt is not null && input.SpecialRehearsalEndsAt is not null);
            RuleFor(input => input.OfficeTimings).NotNull().WithMessage(ParishMessages.OfficeTimingsRequired)
                .Must(timings => timings.Count <= WorshipPlannerLimits.OfficeTimingsMax).WithMessage(ParishMessages.OfficeTimingsTooMany);
            RuleForEach(input => input.OfficeTimings).SetValidator(new OfficeTimingDTOValidator());
            RuleFor(input => input.OfficeTimings)
                .Must(timings => !timings.Any(a => timings.Any(b => !ReferenceEquals(a, b) && a.DayId == b.DayId && b.OpensAt < a.ClosesAt && a.OpensAt < b.ClosesAt)))
                .WithMessage(ParishMessages.OfficeTimingOverlap).When(input => input.OfficeTimings is not null && input.OfficeTimings.Count <= WorshipPlannerLimits.OfficeTimingsMax);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipServiceItemBaseDTO: the title, the duration and led by required and within their columns, the order number 1 to
    /// 999, a team, a status 1 to 4, at most twenty distinct positive songs. Whether the team is of the service, the songs are of the parish and the order
    /// number is free are rules of the procedure.
    /// </summary>
    public class WorshipServiceItemBaseDTOValidator: AbstractValidator<WorshipServiceItemBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the schedule item forms.
        /// </summary>
        public WorshipServiceItemBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.WorshipItemTitleRequired).MaximumLength(WorshipPlannerLimits.TitleMaxLength).WithMessage(ParishMessages.WorshipItemTitleTooLong);
            RuleFor(input => input.Duration).NotEmpty().WithMessage(ParishMessages.WorshipItemDurationRequired).MaximumLength(WorshipPlannerLimits.DurationMaxLength).WithMessage(ParishMessages.WorshipItemDurationTooLong);
            RuleFor(input => input.OrderNo).InclusiveBetween(WorshipPlannerLimits.OrderNoMin, WorshipPlannerLimits.OrderNoMax).WithMessage(ParishMessages.WorshipItemOrderInvalid);
            RuleFor(input => input.TeamId).GreaterThan(0).WithMessage(ParishMessages.WorshipItemTeamRequired);
            RuleFor(input => input.LedBy).NotEmpty().WithMessage(ParishMessages.WorshipItemLedByRequired).MaximumLength(WorshipPlannerLimits.LedByMaxLength).WithMessage(ParishMessages.WorshipItemLedByTooLong);
            RuleFor(input => input.StatusId).InclusiveBetween(WorshipPlannerLimits.FirstStatus, WorshipPlannerLimits.LastStatus).WithMessage(ParishMessages.WorshipStatusRequired);
            RuleFor(input => input.SongIds).NotNull().WithMessage(ParishMessages.WorshipItemSongInvalid)
                .Must(songIds => songIds.Count <= WorshipPlannerLimits.SongsMax).WithMessage(ParishMessages.WorshipItemSongsTooMany)
                .Must(songIds => songIds.Distinct().Count() == songIds.Count).WithMessage(ParishMessages.WorshipItemSongDuplicate);
            RuleForEach(input => input.SongIds).GreaterThan(0).WithMessage(ParishMessages.WorshipItemSongInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipServiceItemDTO (add): the shared rules and the service.
    /// </summary>
    public class WorshipServiceItemDTOValidator: AbstractValidator<WorshipServiceItemDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public WorshipServiceItemDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new WorshipServiceItemBaseDTOValidator());
            RuleFor(input => input.ServiceId).GreaterThan(0).WithMessage(ParishMessages.WorshipServiceInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipServiceItemUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class WorshipServiceItemUpdateDTOValidator: AbstractValidator<WorshipServiceItemUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public WorshipServiceItemUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new WorshipServiceItemBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.WorshipItemInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for RehearsalBaseDTO: a schedule item, the title (within its column) and the date required, a status 1 to 4, the end after the
    /// start when both are given, the description within its column. Whether the item is of the service is a rule of the procedure.
    /// </summary>
    public class RehearsalBaseDTOValidator: AbstractValidator<RehearsalBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the rehearsal forms.
        /// </summary>
        public RehearsalBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.RehearsalItemRequired);
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.RehearsalTitleRequired).MaximumLength(WorshipPlannerLimits.TitleMaxLength).WithMessage(ParishMessages.RehearsalTitleTooLong);
            RuleFor(input => input.RehearsalDate).NotNull().WithMessage(ParishMessages.RehearsalDateRequired);
            RuleFor(input => input.StatusId).InclusiveBetween(WorshipPlannerLimits.FirstStatus, WorshipPlannerLimits.LastStatus).WithMessage(ParishMessages.WorshipStatusRequired);
            RuleFor(input => input.EndsAt).Must((input, endsAt) => endsAt > input.StartsAt).WithMessage(ParishMessages.WorshipEndTimeInvalid)
                .When(input => input.StartsAt is not null && input.EndsAt is not null);
            RuleFor(input => input.Description).MaximumLength(WorshipPlannerLimits.DescriptionMaxLength).WithMessage(ParishMessages.RehearsalDescriptionTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for RehearsalDTO (add): the shared rules and the service.
    /// </summary>
    public class RehearsalDTOValidator: AbstractValidator<RehearsalDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public RehearsalDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new RehearsalBaseDTOValidator());
            RuleFor(input => input.ServiceId).GreaterThan(0).WithMessage(ParishMessages.WorshipServiceInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for RehearsalUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class RehearsalUpdateDTOValidator: AbstractValidator<RehearsalUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public RehearsalUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new RehearsalBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.RehearsalInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipTeamMemberDTO: a user and a worship role. Whether the user is an active user and the role a worship role of the
    /// parish are rules of the procedure.
    /// </summary>
    public class WorshipTeamMemberDTOValidator: AbstractValidator<WorshipTeamMemberDTO>
    {
        /// <summary>
        /// Declares the rules of one member row.
        /// </summary>
        public WorshipTeamMemberDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.UserId).GreaterThan(0).WithMessage(ParishMessages.WorshipTeamMemberRequired);
            RuleFor(input => input.RoleId).GreaterThan(0).WithMessage(ParishMessages.WorshipTeamMemberRoleRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipTeamBaseDTO: the name required and within its column, the description within its column, at most a hundred valid
    /// members with each user once, a positive service when one is given. Whether the name is free in the scope is a rule of the procedure.
    /// </summary>
    public class WorshipTeamBaseDTOValidator: AbstractValidator<WorshipTeamBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the team forms.
        /// </summary>
        public WorshipTeamBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.WorshipTeamNameRequired).MaximumLength(WorshipPlannerLimits.TeamNameMaxLength).WithMessage(ParishMessages.WorshipTeamNameTooLong);
            RuleFor(input => input.Description).MaximumLength(WorshipPlannerLimits.DescriptionMaxLength).WithMessage(ParishMessages.WorshipTeamDescriptionTooLong);
            RuleFor(input => input.Members).NotNull().WithMessage(ParishMessages.WorshipTeamMemberRequired)
                .Must(members => members.Count <= WorshipPlannerLimits.MembersMax).WithMessage(ParishMessages.WorshipTeamMembersTooMany)
                .Must(members => members.Select(member => member.UserId).Distinct().Count() == members.Count).WithMessage(ParishMessages.WorshipTeamMemberDuplicate);
            RuleForEach(input => input.Members).SetValidator(new WorshipTeamMemberDTOValidator());
            RuleFor(input => input.ServiceId).GreaterThan(0).WithMessage(ParishMessages.WorshipServiceInvalid).When(input => input.ServiceId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipTeamDTO (add): the shared rules.
    /// </summary>
    public class WorshipTeamDTOValidator: AbstractValidator<WorshipTeamDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public WorshipTeamDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new WorshipTeamBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipTeamUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class WorshipTeamUpdateDTOValidator: AbstractValidator<WorshipTeamUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public WorshipTeamUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new WorshipTeamBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.WorshipTeamInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorshipRoleDTO: a non-negative id, the name required and within its column. Whether the name is free in the parish is a
    /// rule of the procedure.
    /// </summary>
    public class WorshipRoleDTOValidator: AbstractValidator<WorshipRoleDTO>
    {
        /// <summary>
        /// Declares the rules of the role dialog.
        /// </summary>
        public WorshipRoleDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.WorshipRoleInvalid);
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.WorshipRoleNameRequired).MaximumLength(WorshipPlannerLimits.RoleNameMaxLength).WithMessage(ParishMessages.WorshipRoleNameTooLong);
        }
    }
}
