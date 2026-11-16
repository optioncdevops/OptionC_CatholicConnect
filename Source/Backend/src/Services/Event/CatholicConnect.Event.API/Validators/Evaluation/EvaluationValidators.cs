namespace CatholicConnect.Event.API.Validators.Evaluation
{
    /// <summary>
    /// FluentValidation validator for EvaluationQueryDTO (the Event Evaluations list): the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class EvaluationQueryDTOValidator: AbstractValidator<EvaluationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public EvaluationQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for EvaluationAnswersDTO (decision P9-10): the evaluation form that was shown and valid answers (SurveyAnswersDTOValidator). A required
    /// question left unanswered is a business rule of the procedure.
    /// </summary>
    public class EvaluationAnswersDTOValidator: AbstractValidator<EvaluationAnswersDTO>
    {
        /// <summary>
        /// Declares the rules of the evaluation form.
        /// </summary>
        public EvaluationAnswersDTOValidator()
        {
            Include(new SurveyAnswersDTOValidator());
            RuleFor(input => input.SurveyId).GreaterThan(0).WithMessage(EventMessages.SurveyIdRequired);
        }
    }
}
