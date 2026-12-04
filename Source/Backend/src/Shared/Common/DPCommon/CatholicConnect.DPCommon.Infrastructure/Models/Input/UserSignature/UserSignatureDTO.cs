namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.UserSignature
{
    /// <summary>
    /// Input DTO of the signed-in user's own signature upload (PNG or JPEG, at most 1 MB). Bound from the multipart form of ProfileController.UploadMySignature
    /// of the Diocese and Parish APIs.
    /// </summary>
    public class UserSignatureImageDTO
    {
        /// <summary>
        /// Gets or sets the uploaded signature image.
        /// </summary>
        public IFormFile? Image { get; set; }
    }

    /// <summary>
    /// Input DTO of the signature upload of another account (the Diocese and Parish Staff forms): the account and the image. Bound from the multipart form of
    /// StaffController.SaveStaffSignature.
    /// </summary>
    public class UserSignatureDTO: UserSignatureImageDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the account (dbo.UserDetails.Id) the signature belongs to.
        /// </summary>
        public int Id { get; set; }
    }
}
