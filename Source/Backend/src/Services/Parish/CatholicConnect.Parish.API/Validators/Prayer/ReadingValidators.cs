namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for ReadingQueryDTO: the date is optional, and when given it is a real calendar date written yyyy-MM-dd.
    /// </summary>
    public class ReadingQueryDTOValidator: AbstractValidator<ReadingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the readings query.
        /// </summary>
        public ReadingQueryDTOValidator()
        {
            RuleFor(input => input.Date).Must(date => string.IsNullOrEmpty(date) || DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)).WithMessage(ParishMessages.ReadingDateInvalid);
        }
    }
}
