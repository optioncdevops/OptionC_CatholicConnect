namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the family formation requests (Parish.FamilyFormationRequest, script 857), shared by the validators and the repository. The new family's own
    /// columns use FamilyLimits.
    /// </summary>
    public static class FamilyFormationLimits
    {
        /// <summary>The longest remarks of a request (nvarchar(500)).</summary>
        public const int RemarksMaxLength = 500;

        /// <summary>The longest note of a decision (nvarchar(500)).</summary>
        public const int NoteMaxLength = 500;

        /// <summary>The longest member reference of the partner lookup (Parish.Member.Code, nvarchar(20)).</summary>
        public const int MemberCodeMaxLength = 20;
    }
}
