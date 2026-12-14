namespace CatholicConnect.Parish.Application.Contracts.MemberProfile
{
    /// <summary>
    /// Business operations of My Profile for a member (script 885): the member linked to the signed-in account, the own mobile and e-mail, the own photo and the
    /// photos of the family's members.
    /// </summary>
    public interface IMemberProfileService
    {
        /// <summary>
        /// Returns the member linked to the signed-in account and the members of the family.
        /// </summary>
        /// <returns>ResultArgs containing the member profile.</returns>
        Task<ResultArgs> GetOwnProfileAsync();

        /// <summary>
        /// Returns the photo of the signed-in member or of a member of the same family as an image file.
        /// </summary>
        /// <param name="memberId">The member, or null for the signed-in member.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetPhotoAsync(int? memberId);

        /// <summary>
        /// Stores an uploaded photo for the signed-in member, replacing the previous one.
        /// </summary>
        /// <param name="input">The uploaded photo.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UploadPhotoAsync(ProfilePhotoDTO input);

        /// <summary>
        /// Saves the signed-in member's own mobile and e-mail.
        /// </summary>
        /// <param name="input">The mobile and e-mail.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateOwnContactAsync(MemberProfileContactDTO input);

        /// <summary>
        /// Removes the signed-in member's own photo and its file.
        /// </summary>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemovePhotoAsync();
    }
}
