namespace CatholicConnect.Parish.API.Validators.DocumentCenter
{
    /// <summary>
    /// FluentValidation validator for CenterDocumentQueryDTO: the shared paging, search and sort rules, the sort whitelist (relevant, newest, title), a given
    /// category or language positive and a given file type one of pdf, word, excel or image.
    /// </summary>
    public class CenterDocumentQueryDTOValidator: AbstractValidator<CenterDocumentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Documents Center list query.
        /// </summary>
        public CenterDocumentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is DocumentLimits.CenterSortByRelevant or DocumentLimits.CenterSortByNewest or DocumentLimits.CenterSortByTitle)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.DocumentCategoryInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.LanguageId).GreaterThan(0).WithMessage(ParishMessages.DocumentLanguageInvalid).When(input => input.LanguageId is not null);
            RuleFor(input => input.FileType).Must(fileType => fileType is DocumentLimits.FileTypePdf or DocumentLimits.FileTypeWord or DocumentLimits.FileTypeExcel or DocumentLimits.FileTypeImage)
                .WithMessage(ParishMessages.DocumentFileTypeFilterInvalid).When(input => !string.IsNullOrEmpty(input.FileType));
        }
    }

    /// <summary>
    /// FluentValidation validator for CenterDocumentSaveDTO: a positive document.
    /// </summary>
    public class CenterDocumentSaveDTOValidator: AbstractValidator<CenterDocumentSaveDTO>
    {
        /// <summary>
        /// Declares the rules of the save (star) request.
        /// </summary>
        public CenterDocumentSaveDTOValidator()
        {
            RuleFor(input => input.DocumentId).GreaterThan(0).WithMessage(ParishMessages.DocumentInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MyDownloadQueryDTO: the shared paging, search and sort rules and the sort whitelist (newest, title).
    /// </summary>
    public class MyDownloadQueryDTOValidator: AbstractValidator<MyDownloadQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the My Downloads query.
        /// </summary>
        public MyDownloadQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is DocumentLimits.CenterSortByNewest or DocumentLimits.CenterSortByTitle)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for CenterFormSubmitDTO (phase DC3): a positive document, at most 80 answers, each for a positive field and each field once.
    /// Each answer is checked against its field by the service (422 naming the field label).
    /// </summary>
    public class CenterFormSubmitDTOValidator: AbstractValidator<CenterFormSubmitDTO>
    {
        /// <summary>
        /// Declares the rules of the form submission.
        /// </summary>
        public CenterFormSubmitDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DocumentId).GreaterThan(0).WithMessage(ParishMessages.DocumentInvalid);
            RuleFor(input => input.Answers).NotNull().WithMessage(ParishMessages.DocumentFormAnswerFieldRequired)
                .Must(answers => answers.Count <= DocumentFormLimits.MaxAnswers).WithMessage(ParishMessages.DocumentFormAnswersTooMany)
                .Must(answers => answers.TrueForAll(answer => answer is not null && answer.FieldId > 0)).WithMessage(ParishMessages.DocumentFormAnswerFieldRequired)
                .Must(answers => answers.Select(answer => answer.FieldId).Distinct().Count() == answers.Count).WithMessage(ParishMessages.DocumentFormAnswerDuplicate);
        }
    }

    /// <summary>
    /// FluentValidation validator for MyFormSubmissionQueryDTO (phase DC3): the shared paging, search and sort rules and the sort whitelist (newest, title).
    /// </summary>
    public class MyFormSubmissionQueryDTOValidator: AbstractValidator<MyFormSubmissionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the My Submissions query.
        /// </summary>
        public MyFormSubmissionQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is DocumentFormLimits.MySortByNewest or DocumentFormLimits.MySortByTitle)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
