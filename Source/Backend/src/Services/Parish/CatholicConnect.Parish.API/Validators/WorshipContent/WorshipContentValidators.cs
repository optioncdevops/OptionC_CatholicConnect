namespace CatholicConnect.Parish.API.Validators.WorshipContent
{
    /// <summary>
    /// FluentValidation validator for DailyReadingDTO: the title, the date, the book, the verse and the content required, every text within its column or the
    /// request bound (the legacy form's limits). Whether the title is free in the parish is a rule of the procedure.
    /// </summary>
    public class DailyReadingDTOValidator: AbstractValidator<DailyReadingDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public DailyReadingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.DailyReadingTitleRequired).MaximumLength(DailyReadingLimits.TitleMaxLength).WithMessage(ParishMessages.DailyReadingTitleTooLong);
            RuleFor(input => input.ReadingDate).NotNull().WithMessage(ParishMessages.DailyReadingDateRequired);
            RuleFor(input => input.BookName).NotEmpty().WithMessage(ParishMessages.DailyReadingBookRequired).MaximumLength(DailyReadingLimits.BookNameMaxLength).WithMessage(ParishMessages.DailyReadingBookTooLong);
            RuleFor(input => input.BibleVerse).NotEmpty().WithMessage(ParishMessages.DailyReadingVerseRequired).MaximumLength(DailyReadingLimits.BibleVerseMaxLength).WithMessage(ParishMessages.DailyReadingVerseTooLong);
            RuleFor(input => input.Reference).MaximumLength(DailyReadingLimits.ReferenceMaxLength).WithMessage(ParishMessages.DailyReadingReferenceTooLong);
            RuleFor(input => input.Content).NotEmpty().WithMessage(ParishMessages.DailyReadingContentRequired).MaximumLength(DailyReadingLimits.ContentMaxLength).WithMessage(ParishMessages.DailyReadingContentTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for DailyReadingUpdateDTO: the rules of the add form and the identifier.
    /// </summary>
    public class DailyReadingUpdateDTOValidator: AbstractValidator<DailyReadingUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public DailyReadingUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DailyReadingDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.DailyReadingInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for DailyReadingQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class DailyReadingQueryDTOValidator: AbstractValidator<DailyReadingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public DailyReadingQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for SongDTO: the category (a positive id), the name required and within its column, the link required, an absolute http or
    /// https address within its column, the lyrics within the request bound. Whether the category is of the parish and the name is free are rules of the
    /// procedure.
    /// </summary>
    public class SongDTOValidator: AbstractValidator<SongDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public SongDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.SongCategoryRequired);
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.SongTitleRequired).MaximumLength(SongLimits.TitleMaxLength).WithMessage(ParishMessages.SongTitleTooLong);
            RuleFor(input => input.Link).NotEmpty().WithMessage(ParishMessages.SongLinkRequired).MaximumLength(SongLimits.LinkMaxLength).WithMessage(ParishMessages.SongLinkTooLong)
                .Must(link => Uri.TryCreate(link, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(ParishMessages.SongLinkInvalid);
            RuleFor(input => input.Lyrics).MaximumLength(SongLimits.LyricsMaxLength).WithMessage(ParishMessages.SongLyricsTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SongUpdateDTO: the rules of the add form and the identifier.
    /// </summary>
    public class SongUpdateDTOValidator: AbstractValidator<SongUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public SongUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SongDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.SongInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for SongQueryDTO: the shared paging, search and sort rules and the category (a positive id when given).
    /// </summary>
    public class SongQueryDTOValidator: AbstractValidator<SongQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public SongQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.SongCategoryInvalid).When(input => input.CategoryId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for SongCategoryDTO: the name required and within its column.
    /// </summary>
    public class SongCategoryDTOValidator: AbstractValidator<SongCategoryDTO>
    {
        /// <summary>
        /// Declares the rules of the inline category form.
        /// </summary>
        public SongCategoryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.SongCategoryNameRequired).MaximumLength(SongLimits.CategoryNameMaxLength).WithMessage(ParishMessages.SongCategoryNameTooLong);
        }
    }
}
