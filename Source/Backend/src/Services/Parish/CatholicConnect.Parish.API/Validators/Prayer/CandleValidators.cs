namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for CandleDTO: the private intention fits its column.
    /// </summary>
    public class CandleDTOValidator: AbstractValidator<CandleDTO>
    {
        /// <summary>
        /// Declares the rules of the candle form.
        /// </summary>
        public CandleDTOValidator()
        {
            RuleFor(input => input.Intention).MaximumLength(PrayerTodayLimits.CandleIntentionMaxLength).WithMessage(ParishMessages.CandleIntentionTooLong);
        }
    }
}
