using CatholicConnect.Core;

namespace CatholicConnect.DPCommon.Application.Validators.ReligiousPerson
{
    /// <summary>
    /// FluentValidation validator for ReligiousPersonQueryDTO (the list of the religious men, religious women and seminarians): the shared paging, search and
    /// sort rules. The form validators of the religious person are shared by the Parish and Diocese portals (this validator is shared as well and lives here).
    /// </summary>
    public class ReligiousPersonQueryDTOValidator: AbstractValidator<ReligiousPersonQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ReligiousPersonQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
