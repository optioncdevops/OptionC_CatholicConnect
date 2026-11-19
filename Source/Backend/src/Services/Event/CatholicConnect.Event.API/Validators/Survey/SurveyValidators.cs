namespace CatholicConnect.Event.API.Validators.Survey
{
    /// <summary>
    /// FluentValidation validator for SurveyOptionDTO: the option text is required and at most 100 characters. Whether an option belongs to its question and to the survey
    /// is a business rule of the procedure.
    /// </summary>
    public class SurveyOptionDTOValidator: AbstractValidator<SurveyOptionDTO>
    {
        /// <summary>
        /// Declares the rules of an option.
        /// </summary>
        public SurveyOptionDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Text).NotEmpty().WithMessage(EventMessages.SurveyOptionTextRequired).Must(text => text.Trim().Length <= SurveyLimits.OptionTextMaxLength).WithMessage(EventMessages.SurveyOptionTextRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyQuestionDTO: the text (1 to 200), the type (Text, Single Choice or Multiple Choice), no option for a text question, 2 to 20
    /// options for a choice question, each option once in any letter case.
    /// </summary>
    public class SurveyQuestionDTOValidator: AbstractValidator<SurveyQuestionDTO>
    {
        /// <summary>
        /// Declares the rules of a question.
        /// </summary>
        public SurveyQuestionDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Text).NotEmpty().WithMessage(EventMessages.SurveyQuestionTextRequired).Must(text => text.Trim().Length <= SurveyLimits.QuestionTextMaxLength).WithMessage(EventMessages.SurveyQuestionTextRequired);
            RuleFor(input => input.QuestionType).InclusiveBetween(SurveyLimits.QuestionText, SurveyLimits.QuestionMultipleChoice).WithMessage(EventMessages.SurveyQuestionTypeInvalid);
            RuleFor(input => input.Options).Must((question, options) => options is not null && (question.QuestionType != SurveyLimits.QuestionText || options.Count == 0)).WithMessage(EventMessages.SurveyTextQuestionOptions).Must((question, options) => question.QuestionType == SurveyLimits.QuestionText || options.Count is >= SurveyLimits.OptionsMin and <= SurveyLimits.OptionsMax).WithMessage(EventMessages.SurveyOptionsInvalid).Must((question, options) => options.Select(option => option.Text?.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == options.Count).WithMessage(EventMessages.SurveyOptionExists).When(input => input.QuestionType is >= SurveyLimits.QuestionText and <= SurveyLimits.QuestionMultipleChoice);
            RuleForEach(input => input.Options).SetValidator(new SurveyOptionDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyDTO (add and update, decisions P9-3 and P9-4): the title (1 to 100), the audience (Participants or Staff Evaluation), the status and
    /// 1 to 50 valid questions. Whether the event is of the parish, the title is unique and the structure may change are business rules of the procedure.
    /// </summary>
    public class SurveyDTOValidator: AbstractValidator<SurveyDTO>
    {
        /// <summary>
        /// Declares the rules of the survey builder.
        /// </summary>
        public SurveyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(EventMessages.SurveyTitleRequired).Must(title => title.Trim().Length <= SurveyLimits.TitleMaxLength).WithMessage(EventMessages.SurveyTitleRequired);
            RuleFor(input => input.Audience).Must(audience => audience is SurveyLimits.AudienceParticipants or SurveyLimits.AudienceStaff).WithMessage(EventMessages.SurveyAudienceInvalid);
            RuleFor(input => input.Status).InclusiveBetween(SurveyLimits.StatusDraft, SurveyLimits.StatusClosed).WithMessage(EventMessages.SurveyStatusInvalid);
            RuleFor(input => input.Questions).Must(questions => questions is not null && questions.Count is >= SurveyLimits.QuestionsMin and <= SurveyLimits.QuestionsMax).WithMessage(EventMessages.SurveyQuestionsRequired);
            RuleForEach(input => input.Questions).SetValidator(new SurveyQuestionDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyStatusDTO: a survey and a status of Draft, Published or Closed.
    /// </summary>
    public class SurveyStatusDTOValidator: AbstractValidator<SurveyStatusDTO>
    {
        /// <summary>
        /// Declares the rules of the status change.
        /// </summary>
        public SurveyStatusDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(EventMessages.SurveyIdRequired);
            RuleFor(input => input.Status).InclusiveBetween(SurveyLimits.StatusDraft, SurveyLimits.StatusClosed).WithMessage(EventMessages.SurveyStatusInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyImageDTO (the survey cover image upload, decision P9-6): a file is sent, at most 1 MB, a declared name of at most 100 characters,
    /// and a PNG or JPEG image by both its extension and its first bytes (the content type the client sends is never trusted).
    /// </summary>
    public class SurveyImageDTOValidator: AbstractValidator<SurveyImageDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public SurveyImageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.File).NotNull().WithMessage(EventMessages.SurveyImageRequired).Must(file => file is not null && file.Length <= SurveyLimits.ImageMaxBytes).WithMessage(EventMessages.SurveyImageTooLarge).Must(file => file is not null && file.FileName.Length <= EventLimits.FileNameMaxLength).WithMessage(EventMessages.SurveyImageNameTooLong).Must(file =>
            {
                if (file is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(file.FileName);
                Span<byte> header = stackalloc byte[EventLimits.ImageSignatureLength];
                using var stream = file.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(EventLimits.PngSignature) && string.Equals(extension, EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(EventLimits.JpegSignature) && (string.Equals(extension, EventLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, EventLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(EventMessages.SurveyImageInvalidType);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyShareDTO (decision P9-9): 1 to 200 attendees, each once, a subject (1 to 150) and a message (1 to 2000). Whether the attendees
    /// belong to the event and have an e-mail address is a business rule of the procedure.
    /// </summary>
    public class SurveyShareDTOValidator: AbstractValidator<SurveyShareDTO>
    {
        /// <summary>
        /// Declares the rules of the share dialog.
        /// </summary>
        public SurveyShareDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AttendeeIds).Must(ids => ids is not null && ids.Count is >= SurveyLimits.ShareAttendeesMin and <= SurveyLimits.ShareAttendeesMax && ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(EventMessages.SurveyShareAttendeesInvalid);
            RuleFor(input => input.Subject).NotEmpty().WithMessage(EventMessages.SurveyShareSubjectRequired).Must(subject => subject.Trim().Length <= SurveyLimits.SubjectMaxLength).WithMessage(EventMessages.SurveyShareSubjectRequired);
            RuleFor(input => input.Message).NotEmpty().WithMessage(EventMessages.SurveyShareMessageRequired).Must(message => message.Trim().Length <= SurveyLimits.MessageMaxLength).WithMessage(EventMessages.SurveyShareMessageRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyAnswerDTO: a question, at most 20 chosen options and a text of at most 1000 characters. Whether the answer fits the question is a
    /// business rule of the procedure.
    /// </summary>
    public class SurveyAnswerDTOValidator: AbstractValidator<SurveyAnswerDTO>
    {
        /// <summary>
        /// Declares the rules of one answer.
        /// </summary>
        public SurveyAnswerDTOValidator()
        {
            RuleFor(input => input.QuestionId).GreaterThan(0).WithMessage(EventMessages.SurveyAnswersInvalid);
            RuleFor(input => input.OptionIds).Must(ids => ids is not null && ids.Count <= SurveyLimits.OptionsMax && ids.All(id => id > 0)).WithMessage(EventMessages.SurveyAnswersInvalid);
            RuleFor(input => input.AnswerText).Must(text => text is null || text.Trim().Length <= SurveyLimits.AnswerTextMaxLength).WithMessage(EventMessages.SurveyAnswerTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyAnswersDTO (a participant survey): at most 50 answers, each a valid SurveyAnswerDTO. A required question left unanswered is a
    /// business rule of the procedure.
    /// </summary>
    public class SurveyAnswersDTOValidator: AbstractValidator<SurveyAnswersDTO>
    {
        /// <summary>
        /// Declares the rules of the answers.
        /// </summary>
        public SurveyAnswersDTOValidator()
        {
            RuleFor(input => input.Answers).Must(answers => answers is not null && answers.Count <= SurveyLimits.AnswersMax).WithMessage(EventMessages.SurveyAnswersInvalid);
            RuleForEach(input => input.Answers).SetValidator(new SurveyAnswerDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyQueryDTO (the survey list): the shared paging, search and sort rules (PagedQueryDTOValidator), the tab and the audience.
    /// </summary>
    public class SurveyQueryDTOValidator: AbstractValidator<SurveyQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public SurveyQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.EventScope).InclusiveBetween(SurveyLimits.ScopeEvent, SurveyLimits.ScopeDefault).WithMessage(EventMessages.SurveyScopeInvalid);
            RuleFor(input => input.Audience).Must(audience => audience is SurveyLimits.AudienceParticipants or SurveyLimits.AudienceStaff).WithMessage(EventMessages.SurveyAudienceInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyTextAnswerQueryDTO: the shared paging rules, a survey and a question.
    /// </summary>
    public class SurveyTextAnswerQueryDTOValidator: AbstractValidator<SurveyTextAnswerQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the text answers query.
        /// </summary>
        public SurveyTextAnswerQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(EventMessages.SurveyIdRequired);
            RuleFor(input => input.QuestionId).GreaterThan(0).WithMessage(EventMessages.SurveyQuestionRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyRespondentQueryDTO: the shared paging rules and a survey.
    /// </summary>
    public class SurveyRespondentQueryDTOValidator: AbstractValidator<SurveyRespondentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the respondents query.
        /// </summary>
        public SurveyRespondentQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(EventMessages.SurveyIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyPendingQueryDTO: the shared paging rules and a survey.
    /// </summary>
    public class SurveyPendingQueryDTOValidator: AbstractValidator<SurveyPendingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the not-answered query.
        /// </summary>
        public SurveyPendingQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(EventMessages.SurveyIdRequired);
        }
    }
}
