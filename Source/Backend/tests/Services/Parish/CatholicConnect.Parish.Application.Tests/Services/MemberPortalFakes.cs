namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IFamilyProfileRepository: answers with the value a test sets and counts the calls.
    /// </summary>
    public sealed class FakeFamilyProfileRepository: IFamilyProfileRepository
    {
        /// <summary>Gets or sets the profile answered by GetOwnFamilyAsync (null: the account is not linked to a member).</summary>
        public FamilyProfileResult? Profile { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by UpdateOwnFamilyAsync.</summary>
        public FamilyProfileSaveResult UpdateOutcome { get; set; } = new() { Result = (int)FamilyProfileSaveStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the form received by the last UpdateOwnFamilyAsync call.</summary>
        public FamilyProfileUpdateDTO? ReceivedUpdate { get; private set; }

        /// <summary>Counts the call and returns the configured profile.</summary>
        /// <returns>The configured profile.</returns>
        public Task<FamilyProfileResult?> GetOwnFamilyAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Profile);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The home phone, e-mail and addresses.</param>
        /// <returns>The configured outcome.</returns>
        public Task<FamilyProfileSaveResult> UpdateOwnFamilyAsync(FamilyProfileUpdateDTO input)
        {
            Calls++;
            ReceivedUpdate = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(UpdateOutcome);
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

        /// <summary>Gets or sets the status rows answered by GetSacramentStatusAsync.</summary>
        public List<SacramentStatusResult> Status { get; set; } = [new SacramentStatusResult { Id = 4, FullName = "Smith, Ann", RelationshipName = "Mother", IsSelf = true, HasBaptism = true, HasEucharist = true }];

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

        /// <summary>Counts the call and returns the configured status rows.</summary>
        /// <returns>The configured status rows.</returns>
        public Task<List<SacramentStatusResult>> GetSacramentStatusAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }
    }

    /// <summary>
    /// Hand-written fake of IMemberProfileRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeMemberProfileRepository: IMemberProfileRepository
    {
        /// <summary>Gets or sets the profile answered by GetOwnProfileAsync (null: the account is not linked to a member).</summary>
        public MemberProfileResult? Profile { get; set; } = new() { Member = new MemberProfileMemberResult { Id = 4, FirstName = "Ann", LastName = "Smith" } };

        /// <summary>Gets or sets the file name answered by GetPhotoFileNameAsync.</summary>
        public string? PhotoFileName { get; set; }

        /// <summary>Gets or sets the outcome answered by UpdateOwnContactAsync.</summary>
        public MemberProfileSaveResult ContactOutcome { get; set; } = new() { Result = (int)MemberProfileSaveStatus.Done };

        /// <summary>Gets or sets the outcome answered by SetOwnPhotoAsync.</summary>
        public MemberProfileSaveResult PhotoOutcome { get; set; } = new() { Result = (int)MemberProfileSaveStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the member identifier received by the last GetPhotoFileNameAsync call.</summary>
        public int? ReceivedMemberId { get; private set; }

        /// <summary>Gets the contact received by the last UpdateOwnContactAsync call.</summary>
        public MemberProfileContactDTO? ReceivedContact { get; private set; }

        /// <summary>Gets the stored name received by the last SetOwnPhotoAsync call (null: the photo is removed).</summary>
        public string? ReceivedPhotoFileName { get; private set; }

        /// <summary>Counts the call and returns the configured profile.</summary>
        /// <returns>The configured profile.</returns>
        public Task<MemberProfileResult?> GetOwnProfileAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Profile);
        }

        /// <summary>Records the member identifier and returns the configured file name.</summary>
        /// <param name="memberId">The member of the family, or null for the own photo.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetPhotoFileNameAsync(int? memberId)
        {
            Calls++;
            ReceivedMemberId = memberId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoFileName);
        }

        /// <summary>Records the contact and returns the configured outcome.</summary>
        /// <param name="input">The mobile and e-mail.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberProfileSaveResult> UpdateOwnContactAsync(MemberProfileContactDTO input)
        {
            Calls++;
            ReceivedContact = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ContactOutcome);
        }

        /// <summary>Records the stored name and returns the configured photo outcome.</summary>
        /// <param name="photoFileName">The stored name, or null to remove the photo.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MemberProfileSaveResult> SetOwnPhotoAsync(string? photoFileName)
        {
            Calls++;
            ReceivedPhotoFileName = photoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoOutcome);
        }
    }

}
