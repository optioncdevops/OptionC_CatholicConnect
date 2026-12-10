namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the family transfer requests (Parish.FamilyTransferRequest, script 855), shared by the validators and the repository.
    /// </summary>
    public static class FamilyTransferLimits
    {
        /// <summary>The longest reason of a request (nvarchar(500)).</summary>
        public const int ReasonMaxLength = 500;

        /// <summary>The longest remarks of a request (nvarchar(500)).</summary>
        public const int RemarksMaxLength = 500;

        /// <summary>The longest note of a decision (nvarchar(500)).</summary>
        public const int NoteMaxLength = 500;
    }
}
