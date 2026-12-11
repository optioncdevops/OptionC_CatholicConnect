namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Talent
{
    /// <summary>
    /// Query of TalentController.SearchTalent (phase JP7, PHASE.md D7-4): the paging of PagedQueryDTO (page size at most InvitationLimits.PageSizeMax), the keywords
    /// (Search: a contained part of the first name, last name or headline), SortBy "1" best match, "2" recently updated, "3" name, and the filters. The id lists
    /// arrive as repeated query names (skillIds=1&amp;skillIds=2). A filter left out is not applied.
    /// </summary>
    public class TalentQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the kind of the place filter (1 diocese, 2 deanery, 3 parish), or null; given together with PlaceId.
        /// </summary>
        public int? PlaceKind { get; set; }

        /// <summary>
        /// Gets or sets the id of the place filter, or null; given together with PlaceKind.
        /// </summary>
        public int? PlaceId { get; set; }

        /// <summary>
        /// Gets or sets the skill ids (at most InvitationLimits.SearchSkillsMax), or null.
        /// </summary>
        public List<int>? SkillIds { get; set; }

        /// <summary>
        /// Gets or sets the wanted employment type ids (at most InvitationLimits.SearchEmploymentTypesMax), or null.
        /// </summary>
        public List<int>? EmploymentTypeIds { get; set; }

        /// <summary>
        /// Gets or sets the wanted workplace type ids (at most InvitationLimits.SearchWorkplaceTypesMax), or null.
        /// </summary>
        public List<int>? WorkplaceTypeIds { get; set; }

        /// <summary>
        /// Writes the skill ids as the JSON array the procedure reads, or null when none was chosen.
        /// </summary>
        /// <returns>The JSON array, or null.</returns>
        public string? SkillsJson()
        {
            return SkillIds is null || SkillIds.Count == 0 ? null : JsonSerializer.Serialize(SkillIds.Distinct());
        }

        /// <summary>
        /// Writes the employment type ids as the JSON array the procedure reads, or null when none was chosen.
        /// </summary>
        /// <returns>The JSON array, or null.</returns>
        public string? EmploymentTypesJson()
        {
            return EmploymentTypeIds is null || EmploymentTypeIds.Count == 0 ? null : JsonSerializer.Serialize(EmploymentTypeIds.Distinct());
        }

        /// <summary>
        /// Writes the workplace type ids as the JSON array the procedure reads, or null when none was chosen.
        /// </summary>
        /// <returns>The JSON array, or null.</returns>
        public string? WorkplaceTypesJson()
        {
            return WorkplaceTypeIds is null || WorkplaceTypeIds.Count == 0 ? null : JsonSerializer.Serialize(WorkplaceTypeIds.Distinct());
        }
    }

    /// <summary>
    /// Query of TalentController.GetInviteJobs (PHASE.md T3): the person (SeekerId), a contained part of the job title (Search) and the paging (page size at most
    /// InvitationLimits.PageSizeMax). The jobs are always title A to Z.
    /// </summary>
    public class TalentInviteJobQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the person's account id (the id of a Talent Search row).
        /// </summary>
        public int SeekerId { get; set; }
    }

    /// <summary>
    /// Query of TalentController.GetSentInvitations (PHASE.md D7-12): the job (optional), the shown status (1 Pending, 2 Applied, 3 Not Interested, 4 Withdrawn,
    /// 5 Closed; none = all), a contained part of the person's name (Search), SortBy "1" newest, "2" oldest, "3" name, and the paging.
    /// </summary>
    public class TalentSentInvitationQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the job id, or null for every job of the unit.
        /// </summary>
        public int? JobId { get; set; }

        /// <summary>
        /// Gets or sets the shown status, or null for all.
        /// </summary>
        public int? Status { get; set; }
    }
}
