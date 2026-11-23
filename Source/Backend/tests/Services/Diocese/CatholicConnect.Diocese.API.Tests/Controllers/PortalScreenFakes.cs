namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of the RC7 portal screen services (<see cref="IPortalHouseService"/>, <see cref="IPortalMemberService"/>, <see cref="IPortalFormationService"/>, <see cref="IPortalAssignmentService"/>, <see cref="IPortalAbsenceService"/>, <see cref="IPortalWorkService"/>, <see cref="IPortalParishService"/>): every method records
    /// its call and its argument and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakePortalScreenService: RecordingFake, IPortalHouseService, IPortalMemberService, IPortalFormationService, IPortalAssignmentService, IPortalAbsenceService, IPortalWorkService, IPortalParishService
    {
        /// <summary>Records a call of GetHouseOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHouseOptionsAsync(PortalHouseOptionQueryDTO query)
        {
            return Record(nameof(GetHouseOptionsAsync), query);
        }

        /// <summary>Records a call of GetHouseListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHouseListAsync(PortalHouseQueryDTO query)
        {
            return Record(nameof(GetHouseListAsync), query);
        }

        /// <summary>Records a call of GetHouseByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetHouseByIdAsync(int id)
        {
            return Record(nameof(GetHouseByIdAsync), id);
        }

        /// <summary>Records a call of AddHouseAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddHouseAsync(CongregationHouseDTO input)
        {
            return Record(nameof(AddHouseAsync), input);
        }

        /// <summary>Records a call of UpdateHouseAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateHouseAsync(CongregationHouseUpdateDTO input)
        {
            return Record(nameof(UpdateHouseAsync), input);
        }

        /// <summary>Records a call of DeleteHouseAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteHouseAsync(int id)
        {
            return Record(nameof(DeleteHouseAsync), id);
        }

        /// <summary>Records a call of GetMemberListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberListAsync(PortalMemberQueryDTO query)
        {
            return Record(nameof(GetMemberListAsync), query);
        }

        /// <summary>Records a call of GetMemberByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberByIdAsync(int id)
        {
            return Record(nameof(GetMemberByIdAsync), id);
        }

        /// <summary>Records a call of GetTransferHistoryAsync.</summary>
        /// <param name="memberId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTransferHistoryAsync(int memberId)
        {
            return Record(nameof(GetTransferHistoryAsync), memberId);
        }

        /// <summary>Records a call of AddMemberAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddMemberAsync(PortalMemberDTO input)
        {
            return Record(nameof(AddMemberAsync), input);
        }

        /// <summary>Records a call of UpdateMemberAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateMemberAsync(PortalMemberUpdateDTO input)
        {
            return Record(nameof(UpdateMemberAsync), input);
        }

        /// <summary>Records a call of TransferMemberAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> TransferMemberAsync(PortalMemberTransferDTO input)
        {
            return Record(nameof(TransferMemberAsync), input);
        }

        /// <summary>Records a call of DeleteMemberAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMemberAsync(int id)
        {
            return Record(nameof(DeleteMemberAsync), id);
        }

        /// <summary>Records a call of GetFormationListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFormationListAsync(PortalFormationQueryDTO query)
        {
            return Record(nameof(GetFormationListAsync), query);
        }

        /// <summary>Records a call of GetMemberFormationAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMemberFormationAsync(int id)
        {
            return Record(nameof(GetMemberFormationAsync), id);
        }

        /// <summary>Records a call of GetStageOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStageOptionsAsync()
        {
            return Record(nameof(GetStageOptionsAsync));
        }

        /// <summary>Records a call of SaveMemberFormationAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveMemberFormationAsync(PortalFormationRowDTO input)
        {
            return Record(nameof(SaveMemberFormationAsync), input);
        }

        /// <summary>Records a call of DeleteMemberFormationAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMemberFormationAsync(int id)
        {
            return Record(nameof(DeleteMemberFormationAsync), id);
        }

        /// <summary>Records a call of GetAssignmentListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAssignmentListAsync(PortalAssignmentQueryDTO query)
        {
            return Record(nameof(GetAssignmentListAsync), query);
        }

        /// <summary>Records a call of GetAssignmentByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAssignmentByIdAsync(int id)
        {
            return Record(nameof(GetAssignmentByIdAsync), id);
        }

        /// <summary>Records a call of GetTargetOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTargetOptionsAsync(CongregationAssignmentTargetQueryDTO query)
        {
            return Record(nameof(GetTargetOptionsAsync), query);
        }

        /// <summary>Records a call of AddAssignmentAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAssignmentAsync(CongregationAssignmentDTO input)
        {
            return Record(nameof(AddAssignmentAsync), input);
        }

        /// <summary>Records a call of UpdateAssignmentAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAssignmentAsync(CongregationAssignmentUpdateDTO input)
        {
            return Record(nameof(UpdateAssignmentAsync), input);
        }

        /// <summary>Records a call of EndAssignmentAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> EndAssignmentAsync(CongregationAssignmentEndDTO input)
        {
            return Record(nameof(EndAssignmentAsync), input);
        }

        /// <summary>Records a call of DeleteAssignmentAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAssignmentAsync(int id)
        {
            return Record(nameof(DeleteAssignmentAsync), id);
        }

        /// <summary>Records a call of GetAbsenceListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAbsenceListAsync(PortalAbsenceQueryDTO query)
        {
            return Record(nameof(GetAbsenceListAsync), query);
        }

        /// <summary>Records a call of GetAbsenceByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAbsenceByIdAsync(int id)
        {
            return Record(nameof(GetAbsenceByIdAsync), id);
        }

        /// <summary>Records a call of GetAbsenceOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAbsenceOptionsAsync(PortalAbsenceOptionQueryDTO query)
        {
            return Record(nameof(GetAbsenceOptionsAsync), query);
        }

        /// <summary>Records a call of AddAbsenceAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAbsenceAsync(CongregationAbsenceDTO input)
        {
            return Record(nameof(AddAbsenceAsync), input);
        }

        /// <summary>Records a call of UpdateAbsenceAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAbsenceAsync(CongregationAbsenceUpdateDTO input)
        {
            return Record(nameof(UpdateAbsenceAsync), input);
        }

        /// <summary>Records a call of RecordReturnAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RecordReturnAsync(CongregationAbsenceReturnDTO input)
        {
            return Record(nameof(RecordReturnAsync), input);
        }

        /// <summary>Records a call of DeleteAbsenceAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAbsenceAsync(int id)
        {
            return Record(nameof(DeleteAbsenceAsync), id);
        }

        /// <summary>Records a call of GetWorkListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetWorkListAsync(PortalWorkQueryDTO query)
        {
            return Record(nameof(GetWorkListAsync), query);
        }

        /// <summary>Records a call of GetWorkByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetWorkByIdAsync(int id)
        {
            return Record(nameof(GetWorkByIdAsync), id);
        }

        /// <summary>Records a call of GetWorkOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetWorkOptionsAsync(PortalWorkOptionQueryDTO query)
        {
            return Record(nameof(GetWorkOptionsAsync), query);
        }

        /// <summary>Records a call of AddWorkAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddWorkAsync(CongregationWorkDTO input)
        {
            return Record(nameof(AddWorkAsync), input);
        }

        /// <summary>Records a call of UpdateWorkAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateWorkAsync(CongregationWorkUpdateDTO input)
        {
            return Record(nameof(UpdateWorkAsync), input);
        }

        /// <summary>Records a call of DeleteWorkAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteWorkAsync(int id)
        {
            return Record(nameof(DeleteWorkAsync), id);
        }

        /// <summary>Records a call of GetParishListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishListAsync(PortalParishQueryDTO query)
        {
            return Record(nameof(GetParishListAsync), query);
        }

        /// <summary>Records a call of ProposeParishAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ProposeParishAsync(PortalParishProposeDTO input)
        {
            return Record(nameof(ProposeParishAsync), input);
        }
    }
}
