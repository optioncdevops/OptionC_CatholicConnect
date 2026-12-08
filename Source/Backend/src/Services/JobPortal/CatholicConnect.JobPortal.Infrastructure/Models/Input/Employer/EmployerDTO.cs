namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Employer
{
    /// <summary>
    /// Input DTO of the employer profile of the poster's unit (EmployerController.SaveEmployer). The unit is the token account's, never a value of the request.
    /// </summary>
    public class EmployerDTO
    {
        /// <summary>
        /// Gets or sets the about text (rich text, optional; sanitised by the service).
        /// </summary>
        public string? About { get; set; }

        /// <summary>
        /// Gets or sets the website (an https address, optional).
        /// </summary>
        public string? Website { get; set; }
    }

    /// <summary>
    /// Input DTO of the logo of the poster's unit (EmployerController.SaveEmployerLogo, multipart): JPEG, PNG or WebP up to 2 MB (JP-D21).
    /// </summary>
    public class EmployerLogoDTO
    {
        /// <summary>
        /// Gets or sets the uploaded image.
        /// </summary>
        public IFormFile? File { get; set; }
    }
}
