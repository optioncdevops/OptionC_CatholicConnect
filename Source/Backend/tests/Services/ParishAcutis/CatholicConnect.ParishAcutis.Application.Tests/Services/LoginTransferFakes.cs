namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of <see cref="ILoginTransferRepository"/>: it answers the configured transfer result and records the portal and the target id it was asked for.
    /// </summary>
    public sealed class FakeLoginTransferRepository: ILoginTransferRepository
    {
        /// <summary>Gets or sets the answer of CreateAsync (null stands for "nothing came back").</summary>
        public LoginTransferResult? Transfer { get; set; } = new() { TransferId = Guid.Parse("11111111-2222-3333-4444-555555555555"), StatusCode = (int)LoginTransferStatus.Created };

        /// <summary>Gets or sets a value indicating whether CreateAsync throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the portal of the last call.</summary>
        public LoginTransferPortal? LastPortal { get; private set; }

        /// <summary>Gets the target id of the last call.</summary>
        public int? LastTargetId { get; private set; }

        /// <summary>Gets the user id of the last CreateForUserAsync call.</summary>
        public int? LastUserId { get; private set; }

        /// <summary>Records a call.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="targetId">The id of the diocese or parish.</param>
        /// <returns>The configured transfer result.</returns>
        public Task<LoginTransferResult?> CreateAsync(LoginTransferPortal portal, int targetId)
        {
            Calls++;
            LastPortal = portal;
            LastTargetId = targetId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Transfer);
        }

        /// <summary>Records a call for a chosen user.</summary>
        /// <param name="portal">The portal.</param>
        /// <param name="targetId">The id of the diocese or parish.</param>
        /// <param name="userId">The id of the user to sign in as.</param>
        /// <returns>The configured transfer result.</returns>
        public Task<LoginTransferResult?> CreateForUserAsync(LoginTransferPortal portal, int targetId, int userId)
        {
            Calls++;
            LastPortal = portal;
            LastTargetId = targetId;
            LastUserId = userId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Transfer);
        }
    }
}
