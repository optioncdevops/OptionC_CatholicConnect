namespace CatholicConnect.Parish.Infrastructure.Interfaces.MemberProfile
{
    /// <summary>
    /// Data access of My Profile for a member (script 860): the member linked to the signed-in account, the own mobile and e-mail, and the photos of the family.
    /// </summary>
    public interface IMemberProfileRepository
    {
        /// <summary>
        /// Reads the member linked to the signed-in account and the members of the family.
        /// </summary>
        /// <returns>The member and the family members, or null when the account is not linked to a live member of the parish.</returns>
        Task<MemberProfileResult?> GetOwnProfileAsync();

        /// <summary>
        /// Reads the stored photo file name of the signed-in member or of a member of the same family.
        /// </summary>
        /// <param name="memberId">The member, or null for the signed-in member.</param>
        /// <returns>The file name, or null when there is none or the member is not of the family.</returns>
        Task<string?> GetPhotoFileNameAsync(int? memberId);

        /// <summary>
        /// Saves the signed-in member's own mobile and e-mail.
        /// </summary>
        /// <param name="input">The mobile and e-mail.</param>
        /// <returns>The result row (a MemberProfileSaveStatus).</returns>
        Task<MemberProfileSaveResult> UpdateOwnContactAsync(MemberProfileContactDTO input);

        /// <summary>
        /// Sets or removes the signed-in member's own photo.
        /// </summary>
        /// <param name="photoFileName">The stored file name, or null to remove the photo.</param>
        /// <returns>The result row with the file name it replaced.</returns>
        Task<MemberProfileSaveResult> SetOwnPhotoAsync(string? photoFileName);
    }
}
