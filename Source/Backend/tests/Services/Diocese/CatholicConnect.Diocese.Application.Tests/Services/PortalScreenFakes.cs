namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of the seven repositories of the RC7 portal screens (houses, members, formation, assignments, absences, works, parishes): every write answers
    /// <see cref="Outcome"/>, every get answers <see cref="Found"/> when it has the type asked for (otherwise null), every list an empty page; each call is recorded by name.
    /// </summary>
    public sealed class FakePortalScreenRepository: IPortalHouseRepository, IPortalMemberRepository, IPortalFormationRepository, IPortalAssignmentRepository, IPortalAbsenceRepository, IPortalWorkRepository, IPortalParishRepository
    {
        /// <summary>Gets or sets the result of every write (an id, 1 done, 0 not found or a negative outcome).</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the object the gets return when it has the asked type, or null.</summary>
        public object? Found { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order (interface.method).</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument a method received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call of IPortalHouseRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<PortalHouseListResult>> IPortalHouseRepository.GetListAsync(PortalHouseQueryDTO query)
        {
            Calls.Add("IPortalHouseRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<PortalHouseListResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IPortalHouseRepository.GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<CongregationHouseDetailResult?> IPortalHouseRepository.GetByIdAsync(int id)
        {
            Calls.Add("IPortalHouseRepository.GetByIdAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as CongregationHouseDetailResult);
        }

        /// <summary>Records a call of IPortalHouseRepository.AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalHouseRepository.AddAsync(CongregationHouseDTO input)
        {
            Calls.Add("IPortalHouseRepository.AddAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalHouseRepository.UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalHouseRepository.UpdateAsync(CongregationHouseUpdateDTO input)
        {
            Calls.Add("IPortalHouseRepository.UpdateAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalHouseRepository.DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalHouseRepository.DeleteAsync(int id)
        {
            Calls.Add("IPortalHouseRepository.DeleteAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalMemberRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<PortalMemberListResult>> IPortalMemberRepository.GetListAsync(PortalMemberQueryDTO query)
        {
            Calls.Add("IPortalMemberRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<PortalMemberListResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IPortalMemberRepository.GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PortalMemberResult?> IPortalMemberRepository.GetByIdAsync(int id)
        {
            Calls.Add("IPortalMemberRepository.GetByIdAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as PortalMemberResult);
        }

        /// <summary>Records a call of IPortalMemberRepository.GetTransferHistoryAsync.</summary>
        /// <param name="memberId">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<IReadOnlyList<PortalMemberTransferResult>> IPortalMemberRepository.GetTransferHistoryAsync(int memberId)
        {
            Calls.Add("IPortalMemberRepository.GetTransferHistoryAsync");
            LastArgument = memberId;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult<IReadOnlyList<PortalMemberTransferResult>>([]);
        }

        /// <summary>Records a call of IPortalMemberRepository.AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalMemberRepository.AddAsync(PortalMemberDTO input)
        {
            Calls.Add("IPortalMemberRepository.AddAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalMemberRepository.UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalMemberRepository.UpdateAsync(PortalMemberUpdateDTO input)
        {
            Calls.Add("IPortalMemberRepository.UpdateAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalMemberRepository.TransferAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalMemberRepository.TransferAsync(PortalMemberTransferDTO input)
        {
            Calls.Add("IPortalMemberRepository.TransferAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalMemberRepository.DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalMemberRepository.DeleteAsync(int id)
        {
            Calls.Add("IPortalMemberRepository.DeleteAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalFormationRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<PortalFormationListResult>> IPortalFormationRepository.GetListAsync(PortalFormationQueryDTO query)
        {
            Calls.Add("IPortalFormationRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<PortalFormationListResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IPortalFormationRepository.GetMemberHistoryAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<CongregationMemberFormationResult?> IPortalFormationRepository.GetMemberHistoryAsync(int id)
        {
            Calls.Add("IPortalFormationRepository.GetMemberHistoryAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as CongregationMemberFormationResult);
        }

        /// <summary>Records a call of IPortalFormationRepository.GetStageOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        Task<IReadOnlyList<CongregationLookupOptionResult>> IPortalFormationRepository.GetStageOptionsAsync()
        {
            Calls.Add("IPortalFormationRepository.GetStageOptionsAsync");
            LastArgument = null;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult<IReadOnlyList<CongregationLookupOptionResult>>([]);
        }

        /// <summary>Records a call of IPortalFormationRepository.SaveRowAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalFormationRepository.SaveRowAsync(PortalFormationRowDTO input)
        {
            Calls.Add("IPortalFormationRepository.SaveRowAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalFormationRepository.DeleteRowAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalFormationRepository.DeleteRowAsync(int id)
        {
            Calls.Add("IPortalFormationRepository.DeleteRowAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalAssignmentRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<PortalAssignmentResult>> IPortalAssignmentRepository.GetListAsync(PortalAssignmentQueryDTO query)
        {
            Calls.Add("IPortalAssignmentRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<PortalAssignmentResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IPortalAssignmentRepository.GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PortalAssignmentResult?> IPortalAssignmentRepository.GetByIdAsync(int id)
        {
            Calls.Add("IPortalAssignmentRepository.GetByIdAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as PortalAssignmentResult);
        }

        /// <summary>Records a call of IPortalAssignmentRepository.GetTargetOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<CongregationAssignmentOptionsResult> IPortalAssignmentRepository.GetTargetOptionsAsync(CongregationAssignmentTargetQueryDTO query)
        {
            Calls.Add("IPortalAssignmentRepository.GetTargetOptionsAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new CongregationAssignmentOptionsResult());
        }

        /// <summary>Records a call of IPortalAssignmentRepository.AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalAssignmentRepository.AddAsync(CongregationAssignmentDTO input)
        {
            Calls.Add("IPortalAssignmentRepository.AddAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalAssignmentRepository.UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalAssignmentRepository.UpdateAsync(CongregationAssignmentUpdateDTO input)
        {
            Calls.Add("IPortalAssignmentRepository.UpdateAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalAssignmentRepository.EndAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalAssignmentRepository.EndAsync(CongregationAssignmentEndDTO input)
        {
            Calls.Add("IPortalAssignmentRepository.EndAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalAssignmentRepository.DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalAssignmentRepository.DeleteAsync(int id)
        {
            Calls.Add("IPortalAssignmentRepository.DeleteAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalAbsenceRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<PortalAbsenceResult>> IPortalAbsenceRepository.GetListAsync(PortalAbsenceQueryDTO query)
        {
            Calls.Add("IPortalAbsenceRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<PortalAbsenceResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IPortalAbsenceRepository.GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PortalAbsenceResult?> IPortalAbsenceRepository.GetByIdAsync(int id)
        {
            Calls.Add("IPortalAbsenceRepository.GetByIdAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as PortalAbsenceResult);
        }

        /// <summary>Records a call of IPortalAbsenceRepository.GetOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<CongregationAbsenceOptionsResult> IPortalAbsenceRepository.GetOptionsAsync(PortalAbsenceOptionQueryDTO query)
        {
            Calls.Add("IPortalAbsenceRepository.GetOptionsAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new CongregationAbsenceOptionsResult());
        }

        /// <summary>Records a call of IPortalAbsenceRepository.AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalAbsenceRepository.AddAsync(CongregationAbsenceDTO input)
        {
            Calls.Add("IPortalAbsenceRepository.AddAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalAbsenceRepository.UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalAbsenceRepository.UpdateAsync(CongregationAbsenceUpdateDTO input)
        {
            Calls.Add("IPortalAbsenceRepository.UpdateAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalAbsenceRepository.RecordReturnAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalAbsenceRepository.RecordReturnAsync(CongregationAbsenceReturnDTO input)
        {
            Calls.Add("IPortalAbsenceRepository.RecordReturnAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalAbsenceRepository.DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalAbsenceRepository.DeleteAsync(int id)
        {
            Calls.Add("IPortalAbsenceRepository.DeleteAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalWorkRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<PortalWorkListResult>> IPortalWorkRepository.GetListAsync(PortalWorkQueryDTO query)
        {
            Calls.Add("IPortalWorkRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<PortalWorkListResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IPortalWorkRepository.GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<CongregationWorkDetailResult?> IPortalWorkRepository.GetByIdAsync(int id)
        {
            Calls.Add("IPortalWorkRepository.GetByIdAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as CongregationWorkDetailResult);
        }

        /// <summary>Records a call of IPortalWorkRepository.GetOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PortalWorkOptionsResult> IPortalWorkRepository.GetOptionsAsync(PortalWorkOptionQueryDTO query)
        {
            Calls.Add("IPortalWorkRepository.GetOptionsAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PortalWorkOptionsResult());
        }

        /// <summary>Records a call of IPortalWorkRepository.AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalWorkRepository.AddAsync(CongregationWorkDTO input)
        {
            Calls.Add("IPortalWorkRepository.AddAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalWorkRepository.UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalWorkRepository.UpdateAsync(CongregationWorkUpdateDTO input)
        {
            Calls.Add("IPortalWorkRepository.UpdateAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalWorkRepository.DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalWorkRepository.DeleteAsync(int id)
        {
            Calls.Add("IPortalWorkRepository.DeleteAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IPortalParishRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<PortalParishResult>> IPortalParishRepository.GetListAsync(PortalParishQueryDTO query)
        {
            Calls.Add("IPortalParishRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<PortalParishResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IPortalParishRepository.ProposeAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IPortalParishRepository.ProposeAsync(PortalParishProposeDTO input)
        {
            Calls.Add("IPortalParishRepository.ProposeAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }
    }
}
