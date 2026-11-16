namespace CatholicConnect.Parish.API.Validators.StaffNote
{
    /// <summary>
    /// FluentValidation validator for StaffNoteDTO (add): the staff member, the date, the title length and the text. Whether the staff member belongs to the parish and
    /// the note is a duplicate are business rules of the procedure.
    /// </summary>
    public class StaffNoteDTOValidator: AbstractValidator<StaffNoteDTO>
    {
        /// <summary>
        /// Declares the rules of the add dialog.
        /// </summary>
        public StaffNoteDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.StaffId).GreaterThan(0).WithMessage(ParishMessages.StaffInvalid);
            RuleFor(input => input.NoteDate).NotNull().WithMessage(ParishMessages.NoteDateRequired);
            RuleFor(input => input.Title).MaximumLength(StaffNoteLimits.TitleMaxLength).WithMessage(ParishMessages.NoteTitleTooLong);
            RuleFor(input => input.Notes).NotEmpty().WithMessage(ParishMessages.NoteRequired).MaximumLength(StaffNoteLimits.NotesMaxLength).WithMessage(ParishMessages.NoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffNoteUpdateDTO (update): the add rules plus the identifier.
    /// </summary>
    public class StaffNoteUpdateDTOValidator: AbstractValidator<StaffNoteUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit dialog.
        /// </summary>
        public StaffNoteUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StaffNoteDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid);
        }
    }
}
