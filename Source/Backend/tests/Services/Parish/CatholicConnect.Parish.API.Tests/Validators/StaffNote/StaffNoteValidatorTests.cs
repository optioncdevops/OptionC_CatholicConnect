namespace CatholicConnect.Parish.API.Tests.Validators.StaffNote
{
    /// <summary>
    /// Tests for <see cref="StaffNoteDTOValidator"/> and <see cref="StaffNoteUpdateDTOValidator"/>: a valid dialog passes and each failing rule gives its
    /// catalog message.
    /// </summary>
    public class StaffNoteValidatorTests
    {
        private static StaffNoteDTO Note()
        {
            return new StaffNoteDTO { StaffId = 5, NoteDate = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc), Title = "Visit", Notes = "Visited The Family." };
        }

        private static string[] Messages(StaffNoteDTO input)
        {
            return [.. new StaffNoteDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Note_ValidDialog_IsValid()
        {
            Assert.Empty(Messages(Note()));
        }

        [Fact]
        public void Note_EmptyDialog_ReportsEachRequiredField()
        {
            Assert.Equal([ParishMessages.StaffInvalid, ParishMessages.NoteDateRequired, ParishMessages.NoteRequired], Messages(new StaffNoteDTO()));
        }

        [Fact]
        public void Note_TitleAndTextTooLong_FailWithTooLong()
        {
            var input = Note();
            input.Title = new string('t', StaffNoteLimits.TitleMaxLength + 1);
            input.Notes = new string('n', StaffNoteLimits.NotesMaxLength + 1);

            Assert.Equal([ParishMessages.NoteTitleTooLong, ParishMessages.NoteTooLong], Messages(input));
        }

        [Fact]
        public void Update_IdMissing_FailsWithSelectionInvalid()
        {
            var input = new StaffNoteUpdateDTO { StaffId = 5, NoteDate = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc), Notes = "Visited The Family." };

            Assert.Equal([ParishMessages.ParishSelectionInvalid], [.. new StaffNoteUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)]);
        }
    }
}
