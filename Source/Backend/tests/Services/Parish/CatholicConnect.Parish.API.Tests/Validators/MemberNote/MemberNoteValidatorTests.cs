namespace CatholicConnect.Parish.API.Tests.Validators.MemberNote
{
    /// <summary>
    /// Tests for <see cref="MemberNoteDTOValidator"/> and <see cref="MemberNoteUpdateDTOValidator"/>: a valid dialog passes and each failing rule gives its
    /// catalog message.
    /// </summary>
    public class MemberNoteValidatorTests
    {
        private static MemberNoteDTO Note()
        {
            return new MemberNoteDTO { MemberId = 5, NoteDate = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc), Title = "Visit", Notes = "Visited The Family." };
        }

        private static string[] Messages(MemberNoteDTO input)
        {
            return [.. new MemberNoteDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Note_ValidDialog_IsValid()
        {
            Assert.Empty(Messages(Note()));
        }

        [Fact]
        public void Note_EmptyDialog_ReportsEachRequiredField()
        {
            Assert.Equal([ParishMessages.MemberInvalid, ParishMessages.NoteDateRequired, ParishMessages.NoteRequired], Messages(new MemberNoteDTO()));
        }

        [Fact]
        public void Note_TitleAndTextTooLong_FailWithTooLong()
        {
            var input = Note();
            input.Title = new string('t', MemberNoteLimits.TitleMaxLength + 1);
            input.Notes = new string('n', MemberNoteLimits.NotesMaxLength + 1);

            Assert.Equal([ParishMessages.NoteTitleTooLong, ParishMessages.NoteTooLong], Messages(input));
        }

        [Fact]
        public void Update_IdMissing_FailsWithSelectionInvalid()
        {
            var input = new MemberNoteUpdateDTO { MemberId = 5, NoteDate = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc), Notes = "Visited The Family." };

            Assert.Equal([ParishMessages.ParishSelectionInvalid], [.. new MemberNoteUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)]);
        }
    }
}
