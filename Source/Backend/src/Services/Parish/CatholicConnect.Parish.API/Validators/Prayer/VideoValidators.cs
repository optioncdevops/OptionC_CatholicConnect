namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for VideoProgressDTO: a video is named and the status is 1 (watched) or 2 (continue watching).
    /// </summary>
    public class VideoProgressDTOValidator: AbstractValidator<VideoProgressDTO>
    {
        /// <summary>
        /// Declares the rules of the video progress.
        /// </summary>
        public VideoProgressDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.VideoNotFound);
            RuleFor(input => input.Status).InclusiveBetween(1, 2).WithMessage(ParishMessages.VideoStatusInvalid);
        }
    }
}
