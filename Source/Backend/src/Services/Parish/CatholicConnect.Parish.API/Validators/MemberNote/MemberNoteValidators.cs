namespace CatholicConnect.Parish.API.Validators.MemberNote
{
    /// <summary>
    /// FluentValidation validator for MemberNoteDTO (add): the member, the date, the title length and the text. Whether the member belongs to the parish and
    /// the note is a duplicate are business rules of the procedure.
    /// </summary>
    public class MemberNoteDTOValidator: AbstractValidator<MemberNoteDTO>
    {
        /// <summary>
        /// Declares the rules of the add dialog.
        /// </summary>
        public MemberNoteDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(ParishMessages.MemberInvalid);
            RuleFor(input => input.NoteDate).NotNull().WithMessage(ParishMessages.NoteDateRequired);
            RuleFor(input => input.Title).MaximumLength(MemberNoteLimits.TitleMaxLength).WithMessage(ParishMessages.NoteTitleTooLong);
            RuleFor(input => input.Notes).NotEmpty().WithMessage(ParishMessages.NoteRequired).MaximumLength(MemberNoteLimits.NotesMaxLength).WithMessage(ParishMessages.NoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MemberNoteUpdateDTO (update): the add rules plus the identifier.
    /// </summary>
    public class MemberNoteUpdateDTOValidator: AbstractValidator<MemberNoteUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit dialog.
        /// </summary>
        public MemberNoteUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MemberNoteDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid);
        }
    }
}
