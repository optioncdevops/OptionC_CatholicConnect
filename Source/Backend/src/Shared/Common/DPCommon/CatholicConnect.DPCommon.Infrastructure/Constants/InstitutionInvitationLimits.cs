namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the invitation of an institution's Admin to the Institution portal (Institutions phase IN2, Institution.usp_Invitation_Manage, script 724). The values equal the
    /// parameter sizes of the procedure and the token rules of the Institution service (its PasswordResetLimits), so an invitation link works on the same Set Password page.
    /// </summary>
    public static class InstitutionInvitationLimits
    {
        /// <summary>The number of random bytes of an invitation token (HashEncryption.CreateToken makes 2 hexadecimal characters per byte).</summary>
        public const int TokenByteLength = 32;

        /// <summary>The length of the stored hash: the SHA-256 of the token as lower-case hexadecimal (Institution.PasswordReset.TokenHash char(64)).</summary>
        public const int TokenHashLength = 64;

        /// <summary>The minutes an invitation link stays valid (7 days): the Admin may open the mail days later.</summary>
        public const int ExpiryMinutes = 10080;

        /// <summary>The days an invitation link stays valid, as the mail says it (ExpiryMinutes / 1440).</summary>
        public const int ExpiryDays = 7;

        /// <summary>The length of the random password a new account starts with; nobody knows it, the invitation link sets the real one.</summary>
        public const int InvitePasswordLength = 20;

        /// <summary>The longest password parameter of the procedure (nvarchar(40), the password rule of every portal).</summary>
        public const int PasswordMaxLength = 40;
    }
}
