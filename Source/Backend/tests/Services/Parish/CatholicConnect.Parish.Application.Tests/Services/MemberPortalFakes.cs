namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IFamilyProfileRepository: answers with the value a test sets and counts the calls.
    /// </summary>
    public sealed class FakeFamilyProfileRepository: IFamilyProfileRepository
    {
        /// <summary>Gets or sets the profile answered by GetOwnFamilyAsync (null: the account is not linked to a member).</summary>
        public FamilyProfileResult? Profile { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and returns the configured profile.</summary>
        /// <returns>The configured profile.</returns>
        public Task<FamilyProfileResult?> GetOwnFamilyAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Profile);
        }
    }

    /// <summary>
    /// Hand-written fake of ISacramentalRecordRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeSacramentalRecordRepository: ISacramentalRecordRepository
    {
        /// <summary>Gets or sets the members answered by GetViewableMembersAsync.</summary>
        public List<SacramentalRecordMemberResult> Members { get; set; } = [new SacramentalRecordMemberResult { Id = 4, FullName = "Smith, Ann", RelationshipName = "Mother", IsSelf = true }];

        /// <summary>Gets or sets the entries answered by GetRecordsAsync.</summary>
        public List<SacramentalRecordResult> Records { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query received.</summary>
        public SacramentalRecordQueryDTO? ReceivedQuery { get; private set; }

        /// <summary>Counts the call and returns the configured members.</summary>
        /// <returns>The configured members.</returns>
        public Task<List<SacramentalRecordMemberResult>> GetViewableMembersAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Members);
        }

        /// <summary>Records the query and returns the configured entries.</summary>
        /// <param name="query">The member filter.</param>
        /// <returns>The configured entries.</returns>
        public Task<List<SacramentalRecordResult>> GetRecordsAsync(SacramentalRecordQueryDTO query)
        {
            Calls++;
            ReceivedQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Records);
        }
    }
}
