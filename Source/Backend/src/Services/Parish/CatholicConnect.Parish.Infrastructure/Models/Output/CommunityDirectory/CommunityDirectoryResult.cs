namespace CatholicConnect.Parish.Infrastructure.Models.Output.CommunityDirectory
{
    /// <summary>
    /// The counts of the Community Directory of one parish (Parish.usp_CommunityDirectory_Get action 1): live rows only.
    /// </summary>
    public class CommunityDirectorySummaryResult
    {
        /// <summary>
        /// Gets or sets the number of live families.
        /// </summary>
        public int FamilyCount { get; set; }

        /// <summary>
        /// Gets or sets the number of live, not archived members of those families.
        /// </summary>
        public int MemberCount { get; set; }

        /// <summary>
        /// Gets or sets the number of staff who are not archived.
        /// </summary>
        public int StaffCount { get; set; }

        /// <summary>
        /// Gets or sets the number of live associations.
        /// </summary>
        public int AssociationCount { get; set; }

        /// <summary>
        /// Gets or sets the number of live councils.
        /// </summary>
        public int CouncilCount { get; set; }

        /// <summary>
        /// Gets or sets the number of live communities.
        /// </summary>
        public int CommunityCount { get; set; }
    }

    /// <summary>
    /// One family of the Community Directory of a parish (Parish.usp_CommunityDirectory_Get action 2).
    /// </summary>
    public class CommunityDirectoryFamilyResult
    {
        /// <summary>
        /// Gets or sets the family identifier (Parish.Family.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the family code, or null.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the family name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the head of the family as "Last, First", or null when the family has no head.
        /// </summary>
        public string? HeadName { get; set; }

        /// <summary>
        /// Gets or sets the number of live, not archived members.
        /// </summary>
        public int MemberCount { get; set; }

        /// <summary>
        /// Gets or sets the home phone, or null.
        /// </summary>
        public string? HomePhone { get; set; }

        /// <summary>
        /// Gets or sets the family e-mail, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the city of the physical address, or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state name of the physical address, or null.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the family is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the street lines of the physical address when the household shares them, else null (script 866).
        /// </summary>
        public string? StreetAddress { get; set; }

        /// <summary>
        /// Gets or sets the first names of the children separated by ", " when the household shares them, else null (script 866).
        /// </summary>
        public string? ChildrenNames { get; set; }

        /// <summary>
        /// Gets or sets the active ministries of the household separated by ", " when the household shares them, else null (script 866).
        /// </summary>
        public string? MinistryNames { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the signed-in user belongs to this household (script 866).
        /// </summary>
        public bool IsMine { get; set; }

        /// <summary>
        /// Gets or sets the sign-in account a message can go to when the household allows messages and is not the signed-in user's own, else null (script 866).
        /// </summary>
        public int? MessageUserId { get; set; }
    }

    /// <summary>
    /// One staff member of the Community Directory of a parish (Parish.usp_CommunityDirectory_Get action 3): staff who are not archived.
    /// </summary>
    public class CommunityDirectoryStaffResult
    {
        /// <summary>
        /// Gets or sets the user identifier of the staff member (Parish.Staff.UserId).
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets the staff code, or null.
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// Gets or sets the name as "Last, First".
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name as "First Last" (the staff cards).
        /// </summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the primary role, or null.
        /// </summary>
        public string? RoleName { get; set; }

        /// <summary>
        /// Gets or sets the contact e-mail, else the sign-in e-mail, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the account is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the active sign-in account a message of the Communication Center can go to, or null when the person has none or is the signed-in
        /// user (script 865).
        /// </summary>
        public int? MessageUserId { get; set; }
    }

    /// <summary>
    /// One association, council or community of the Community Directory of a parish (Parish.usp_CommunityDirectory_Get action 4).
    /// </summary>
    public class CommunityDirectoryMinistryResult
    {
        /// <summary>
        /// Gets or sets the ministry identifier (Parish.MinistryKey.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the ministry kind: 1 association, 2 council, 4 community.
        /// </summary>
        public byte Kind { get; set; }

        /// <summary>
        /// Gets or sets the ministry name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description, or null.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the date the ministry was established, or null.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the ministry is active.
        /// </summary>
        public bool IsActive { get; set; }

        /// <summary>
        /// Gets or sets the active directors as "Last, First" separated by "; ", or null when there is none.
        /// </summary>
        public string? LeaderNames { get; set; }

        /// <summary>
        /// Gets or sets the number of active members.
        /// </summary>
        public int MemberCount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the signed-in user serves in the ministry (an active member row; script 880). "I'm Interested" is not offered then.
        /// </summary>
        public bool IsMine { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the signed-in user has already told the ministry of an interest (Parish.MinistryInterest; script 880).
        /// </summary>
        public bool InterestSent { get; set; }

        /// <summary>
        /// Gets or sets the sign-in account of the head to message (the first active director with an active sign-in other than the viewer), or null when
        /// there is none (script 881; the Message button of "Who To Contact For" and of the card).
        /// </summary>
        public int? LeaderUserId { get; set; }
    }

    /// <summary>
    /// The Parish tab of the Community Directory (Parish.usp_CommunityDirectory_Get action 5): the parish, its clergy and its recurring Mass times.
    /// </summary>
    public class CommunityDirectoryParishResult
    {
        /// <summary>
        /// Gets or sets the parish, or null when the parish is not found.
        /// </summary>
        public CommunityDirectoryParishInfoResult? Parish { get; set; }

        /// <summary>
        /// Gets or sets the parish priest first, then the clergy.
        /// </summary>
        public List<CommunityDirectoryPersonResult> Clergy { get; set; } = [];

        /// <summary>
        /// Gets or sets the recurring Mass times, one row per time.
        /// </summary>
        public List<CommunityDirectoryMassTimeResult> MassTimes { get; set; } = [];
    }

    /// <summary>
    /// The parish card of the Parish tab (dbo.Parish with its diocese, deanery and state names).
    /// </summary>
    public class CommunityDirectoryParishInfoResult
    {
        /// <summary>
        /// Gets or sets the parish identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the parish name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the patron, or null.
        /// </summary>
        public string? Patron { get; set; }

        /// <summary>
        /// Gets or sets the diocese name.
        /// </summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the deanery (vicariate) name, or null.
        /// </summary>
        public string? VicariateName { get; set; }

        /// <summary>
        /// Gets or sets the first address line, or null.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city, or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state name, or null.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets the zip code, or null.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the office phone (landline), or null.
        /// </summary>
        public string? Landline { get; set; }

        /// <summary>
        /// Gets or sets the mobile phone, or null.
        /// </summary>
        public string? Mobile { get; set; }

        /// <summary>
        /// Gets or sets the parish e-mail, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the website, or null.
        /// </summary>
        public string? Website { get; set; }
    }

    /// <summary>
    /// A person shown by name and role (a priest of the parish).
    /// </summary>
    public class CommunityDirectoryPersonResult
    {
        /// <summary>
        /// Gets or sets the identifier of the person row.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name as "First Last".
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role name, or null.
        /// </summary>
        public string? RoleName { get; set; }

        /// <summary>
        /// Gets or sets the active sign-in account a message of the Communication Center can go to, or null when the person has none or is the signed-in
        /// user (script 865).
        /// </summary>
        public int? MessageUserId { get; set; }
    }

    /// <summary>
    /// One recurring Mass time of the parish.
    /// </summary>
    public class CommunityDirectoryMassTimeResult
    {
        /// <summary>
        /// Gets or sets the time row identifier (Parish.MassScheduleTime.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the Mass type name (Daily Services, Weekly Services ...).
        /// </summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the days of the schedule separated by ", ", or null.
        /// </summary>
        public string? Days { get; set; }

        /// <summary>
        /// Gets or sets the start time.
        /// </summary>
        public TimeSpan StartsAt { get; set; }

        /// <summary>
        /// Gets or sets the place name.
        /// </summary>
        public string PlaceName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the language name.
        /// </summary>
        public string LanguageName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the note, or null.
        /// </summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// One active council of the Parish Council tab (action 6) with its active members.
    /// </summary>
    public class CommunityDirectoryCouncilResult
    {
        /// <summary>
        /// Gets or sets the council identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the council name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description, or null.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the date the council was established, or null.
        /// </summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the active members in role order.
        /// </summary>
        public List<CommunityDirectoryCouncilMemberResult> Members { get; set; } = [];
    }

    /// <summary>
    /// One active member of a council.
    /// </summary>
    public class CommunityDirectoryCouncilMemberResult
    {
        /// <summary>
        /// Gets or sets the member row identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the council the member belongs to.
        /// </summary>
        public int CouncilId { get; set; }

        /// <summary>
        /// Gets or sets the name as "First Last", or null when the person is not found.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets the management role name, or null.
        /// </summary>
        public string? RoleName { get; set; }

        /// <summary>
        /// Gets or sets the start of the term, or null.
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Gets or sets the end of the term, or null.
        /// </summary>
        public DateTime? DateTo { get; set; }

        /// <summary>
        /// Gets or sets the active sign-in account a message of the Communication Center can go to, or null when the person has none or is the signed-in
        /// user (script 865).
        /// </summary>
        public int? MessageUserId { get; set; }
    }

    /// <summary>
    /// One council meeting of the Parish Council tab (action 7).
    /// </summary>
    public class CommunityDirectoryMeetingResult
    {
        /// <summary>
        /// Gets or sets the meeting identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the council name.
        /// </summary>
        public string CouncilName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the meeting name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the venue, or null.
        /// </summary>
        public string? Venue { get; set; }

        /// <summary>
        /// Gets or sets the start (UTC).
        /// </summary>
        public DateTime StartsAt { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the meeting is still to come.
        /// </summary>
        public bool IsUpcoming { get; set; }
    }

    /// <summary>
    /// One school of the School tab (action 8) with its active staff.
    /// </summary>
    public class CommunityDirectorySchoolResult
    {
        /// <summary>
        /// Gets or sets the institution identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the school name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the institution type name.
        /// </summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the first address line, or null.
        /// </summary>
        public string? AddressLine1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line, or null.
        /// </summary>
        public string? AddressLine2 { get; set; }

        /// <summary>
        /// Gets or sets the city, or null.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the state name, or null.
        /// </summary>
        public string? StateName { get; set; }

        /// <summary>
        /// Gets or sets the zip code, or null.
        /// </summary>
        public string? ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the phone, or null.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the e-mail, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the website, or null.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Gets or sets the active staff, by role order and name.
        /// </summary>
        public List<CommunityDirectorySchoolStaffResult> Staff { get; set; } = [];
    }

    /// <summary>
    /// One active staff member of a school.
    /// </summary>
    public class CommunityDirectorySchoolStaffResult
    {
        /// <summary>
        /// Gets or sets the staff row identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the school the staff member works at.
        /// </summary>
        public int InstitutionId { get; set; }

        /// <summary>
        /// Gets or sets the name as "First Last".
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the job role name, or null.
        /// </summary>
        public string? RoleName { get; set; }

        /// <summary>
        /// Gets or sets the class or subject the school typed for the person ("Grade 2"), or null (script 864).
        /// </summary>
        public string? RoleNote { get; set; }

        /// <summary>
        /// Gets or sets whether the person belongs to the school leadership (job role President, Vice President or Dean; script 864).
        /// </summary>
        public bool IsLeader { get; set; }

        /// <summary>
        /// Gets or sets the e-mail, or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the phone, or null.
        /// </summary>
        public string? Phone { get; set; }

        /// <summary>
        /// Gets or sets the first names of the signed-in user's children whose Program matches this person's class, separated by ", ", or null (script 867).
        /// </summary>
        public string? ChildNames { get; set; }

        /// <summary>
        /// Gets or sets the active sign-in account a message of the Communication Center can go to, or null when the person has none or is the signed-in
        /// user (script 865).
        /// </summary>
        public int? MessageUserId { get; set; }
    }

    /// <summary>
    /// The directory listing choices of the signed-in user's household (Parish.usp_FamilyDirectoryListing_Manage action 1, script 866): the family and the seven
    /// switches, the defaults when the household never saved them.
    /// </summary>
    public class CommunityDirectoryListingResult: CommunityDirectoryListingDTO
    {
        /// <summary>
        /// Gets or sets the family identifier.
        /// </summary>
        public int FamilyId { get; set; }

        /// <summary>
        /// Gets or sets the family name.
        /// </summary>
        public string FamilyName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of a save of the directory listing (Parish.usp_FamilyDirectoryListing_Manage action 2).
    /// </summary>
    public class CommunityDirectoryListingSaveResult
    {
        /// <summary>
        /// Gets or sets 1 when saved, 0 when the signed-in user belongs to no family of the parish.
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// One hit of the search across the Community Directory (action 9).
    /// </summary>
    public class CommunityDirectorySearchResult
    {
        /// <summary>
        /// Gets or sets the kind of hit: family, staff, association, council or community.
        /// </summary>
        public string ResultType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the hit within its kind.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a supporting line (the head of the family, the role, the description), or null.
        /// </summary>
        public string? Detail { get; set; }
    }

    /// <summary>
    /// One "Who to contact for..." topic of the parish (Parish.usp_DirectoryContact_Manage action 4, script 868).
    /// </summary>
    public class DirectoryContactResult: DirectoryContactDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the row.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// One row of the "Who to contact for..." list (action 5): the topic, the name of its message person and whether the viewer may write to that person.
    /// </summary>
    public class DirectoryContactListResult: DirectoryContactResult
    {
        /// <summary>
        /// Gets or sets the name of the message person, or null when the topic has none.
        /// </summary>
        public string? MessageUserName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the message person still signs in and is not the signed-in user (the Message icon is shown).
        /// </summary>
        public bool CanMessage { get; set; }
    }

    /// <summary>
    /// A person a topic may write to (action 6): the parish priest, a member of the clergy or a staff member of the parish with an active sign-in.
    /// </summary>
    public class DirectoryContactOptionResult
    {
        /// <summary>
        /// Gets or sets the sign-in account (dbo.UserDetails.Id).
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the full name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role shown beside the name ("Parish Priest", the clergy or staff role), or null.
        /// </summary>
        public string? RoleName { get; set; }
    }

    /// <summary>
    /// The outcome row of an add, update or delete of a "Who to contact for..." topic (actions 1 to 3).
    /// </summary>
    public class DirectoryContactSaveResult
    {
        /// <summary>
        /// Gets or sets the procedure's result code (the new id, 1, 0, -1, -2 or -3; see StoredProcedure.DirectoryContactManage).
        /// </summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of an "I'm Interested" (Parish.usp_MinistryInterest_Manage action 1, script 880).
    /// </summary>
    public class MinistryInterestSaveResult
    {
        /// <summary>
        /// Gets or sets the procedure's result code (the new id, 0, -1 or -2; see StoredProcedure.MinistryInterestManage).
        /// </summary>
        public int Result { get; set; }
    }
}
