namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for VideoProgressDTOValidator: the video is named and the status is 1 or 2.
    /// </summary>
    public class VideoValidatorTests
    {
        /// <summary>Status 1 and 2 pass; 0 and 3 give the status message; a missing video gives its message.</summary>
        [Fact]
        public void Progress_NeedsAVideoAndAStatusOfOneOrTwo()
        {
            var validator = new VideoProgressDTOValidator();

            Assert.True(validator.Validate(new VideoProgressDTO { Id = 1, Status = 1 }).IsValid);
            Assert.True(validator.Validate(new VideoProgressDTO { Id = 1, Status = 2 }).IsValid);
            Assert.Equal([ParishMessages.VideoStatusInvalid], validator.Validate(new VideoProgressDTO { Id = 1, Status = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.VideoStatusInvalid], validator.Validate(new VideoProgressDTO { Id = 1, Status = 3 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.VideoNotFound], validator.Validate(new VideoProgressDTO { Id = 0, Status = 1 }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
