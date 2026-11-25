namespace CatholicConnect.Congregation.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of the seven repositories of the RC7 portal screens (houses, members, formation, assignments, absences, works, parishes): every write answers
    /// <see cref="Outcome"/>, every get answers <see cref="Found"/> when it has the type asked for (otherwise null), every list an empty page; each call is recorded by name.
    /// </summary>
    public sealed class FakePortalScreenRepository: IHouseRepository, IMemberRepository, IFormationRepository, IAssignmentRepository, IAbsenceRepository, IWorkRepository, IParishRepository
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

        /// <summary>Records a call of IHouseRepository.GetHouseOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>Empty options.</returns>
        Task<HouseOptionsResult> IHouseRepository.GetHouseOptionsAsync(HouseOptionQueryDTO query)
        {
            Calls.Add("IHouseRepository.GetHouseOptionsAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new HouseOptionsResult());
        }

        /// <summary>Records a call of IHouseRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<HouseListResult>> IHouseRepository.GetListAsync(HouseQueryDTO query)
        {
            Calls.Add("IHouseRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<HouseListResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IHouseRepository.GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<CongregationHouseDetailResult?> IHouseRepository.GetByIdAsync(int id)
        {
            Calls.Add("IHouseRepository.GetByIdAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as CongregationHouseDetailResult);
        }

        /// <summary>Records a call of IHouseRepository.AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IHouseRepository.AddAsync(CongregationHouseDTO input)
        {
            Calls.Add("IHouseRepository.AddAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IHouseRepository.UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IHouseRepository.UpdateAsync(CongregationHouseUpdateDTO input)
        {
            Calls.Add("IHouseRepository.UpdateAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IHouseRepository.DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IHouseRepository.DeleteAsync(int id)
        {
            Calls.Add("IHouseRepository.DeleteAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IMemberRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<MemberListResult>> IMemberRepository.GetListAsync(MemberQueryDTO query)
        {
            Calls.Add("IMemberRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<MemberListResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IMemberRepository.GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<MemberResult?> IMemberRepository.GetByIdAsync(int id)
        {
            Calls.Add("IMemberRepository.GetByIdAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as MemberResult);
        }

        /// <summary>Records a call of IMemberRepository.GetTransferHistoryAsync.</summary>
        /// <param name="memberId">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<IReadOnlyList<MemberTransferResult>> IMemberRepository.GetTransferHistoryAsync(int memberId)
        {
            Calls.Add("IMemberRepository.GetTransferHistoryAsync");
            LastArgument = memberId;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult<IReadOnlyList<MemberTransferResult>>([]);
        }

        /// <summary>Records a call of IMemberRepository.AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IMemberRepository.AddAsync(MemberDTO input)
        {
            Calls.Add("IMemberRepository.AddAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IMemberRepository.UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IMemberRepository.UpdateAsync(MemberUpdateDTO input)
        {
            Calls.Add("IMemberRepository.UpdateAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IMemberRepository.TransferAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IMemberRepository.TransferAsync(MemberTransferDTO input)
        {
            Calls.Add("IMemberRepository.TransferAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IMemberRepository.DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IMemberRepository.DeleteAsync(int id)
        {
            Calls.Add("IMemberRepository.DeleteAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IFormationRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<FormationListResult>> IFormationRepository.GetListAsync(FormationQueryDTO query)
        {
            Calls.Add("IFormationRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<FormationListResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IFormationRepository.GetMemberHistoryAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<CongregationMemberFormationResult?> IFormationRepository.GetMemberHistoryAsync(int id)
        {
            Calls.Add("IFormationRepository.GetMemberHistoryAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as CongregationMemberFormationResult);
        }

        /// <summary>Records a call of IFormationRepository.GetStageOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        Task<IReadOnlyList<CongregationLookupOptionResult>> IFormationRepository.GetStageOptionsAsync()
        {
            Calls.Add("IFormationRepository.GetStageOptionsAsync");
            LastArgument = null;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult<IReadOnlyList<CongregationLookupOptionResult>>([]);
        }

        /// <summary>Records a call of IFormationRepository.SaveRowAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IFormationRepository.SaveRowAsync(FormationRowDTO input)
        {
            Calls.Add("IFormationRepository.SaveRowAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IFormationRepository.DeleteRowAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IFormationRepository.DeleteRowAsync(int id)
        {
            Calls.Add("IFormationRepository.DeleteRowAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IAssignmentRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<AssignmentResult>> IAssignmentRepository.GetListAsync(AssignmentQueryDTO query)
        {
            Calls.Add("IAssignmentRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<AssignmentResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IAssignmentRepository.GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<AssignmentResult?> IAssignmentRepository.GetByIdAsync(int id)
        {
            Calls.Add("IAssignmentRepository.GetByIdAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as AssignmentResult);
        }

        /// <summary>Records a call of IAssignmentRepository.GetTargetOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<CongregationAssignmentOptionsResult> IAssignmentRepository.GetTargetOptionsAsync(CongregationAssignmentTargetQueryDTO query)
        {
            Calls.Add("IAssignmentRepository.GetTargetOptionsAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new CongregationAssignmentOptionsResult());
        }

        /// <summary>Records a call of IAssignmentRepository.AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IAssignmentRepository.AddAsync(CongregationAssignmentDTO input)
        {
            Calls.Add("IAssignmentRepository.AddAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IAssignmentRepository.UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IAssignmentRepository.UpdateAsync(CongregationAssignmentUpdateDTO input)
        {
            Calls.Add("IAssignmentRepository.UpdateAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IAssignmentRepository.EndAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IAssignmentRepository.EndAsync(CongregationAssignmentEndDTO input)
        {
            Calls.Add("IAssignmentRepository.EndAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IAssignmentRepository.DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IAssignmentRepository.DeleteAsync(int id)
        {
            Calls.Add("IAssignmentRepository.DeleteAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IAbsenceRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<AbsenceResult>> IAbsenceRepository.GetListAsync(AbsenceQueryDTO query)
        {
            Calls.Add("IAbsenceRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<AbsenceResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IAbsenceRepository.GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<AbsenceResult?> IAbsenceRepository.GetByIdAsync(int id)
        {
            Calls.Add("IAbsenceRepository.GetByIdAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as AbsenceResult);
        }

        /// <summary>Records a call of IAbsenceRepository.GetOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<CongregationAbsenceOptionsResult> IAbsenceRepository.GetOptionsAsync(AbsenceOptionQueryDTO query)
        {
            Calls.Add("IAbsenceRepository.GetOptionsAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new CongregationAbsenceOptionsResult());
        }

        /// <summary>Records a call of IAbsenceRepository.AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IAbsenceRepository.AddAsync(CongregationAbsenceDTO input)
        {
            Calls.Add("IAbsenceRepository.AddAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IAbsenceRepository.UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IAbsenceRepository.UpdateAsync(CongregationAbsenceUpdateDTO input)
        {
            Calls.Add("IAbsenceRepository.UpdateAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IAbsenceRepository.RecordReturnAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IAbsenceRepository.RecordReturnAsync(CongregationAbsenceReturnDTO input)
        {
            Calls.Add("IAbsenceRepository.RecordReturnAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IAbsenceRepository.DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IAbsenceRepository.DeleteAsync(int id)
        {
            Calls.Add("IAbsenceRepository.DeleteAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IWorkRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<WorkListResult>> IWorkRepository.GetListAsync(WorkQueryDTO query)
        {
            Calls.Add("IWorkRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<WorkListResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IWorkRepository.GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<CongregationWorkDetailResult?> IWorkRepository.GetByIdAsync(int id)
        {
            Calls.Add("IWorkRepository.GetByIdAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Found as CongregationWorkDetailResult);
        }

        /// <summary>Records a call of IWorkRepository.GetOptionsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<WorkOptionsResult> IWorkRepository.GetOptionsAsync(WorkOptionQueryDTO query)
        {
            Calls.Add("IWorkRepository.GetOptionsAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new WorkOptionsResult());
        }

        /// <summary>Records a call of IWorkRepository.AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IWorkRepository.AddAsync(CongregationWorkDTO input)
        {
            Calls.Add("IWorkRepository.AddAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IWorkRepository.UpdateAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IWorkRepository.UpdateAsync(CongregationWorkUpdateDTO input)
        {
            Calls.Add("IWorkRepository.UpdateAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IWorkRepository.DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IWorkRepository.DeleteAsync(int id)
        {
            Calls.Add("IWorkRepository.DeleteAsync");
            LastArgument = id;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }

        /// <summary>Records a call of IParishRepository.GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<PagedResult<ParishResult>> IParishRepository.GetListAsync(ParishQueryDTO query)
        {
            Calls.Add("IParishRepository.GetListAsync");
            LastArgument = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<ParishResult> { Items = [], TotalCount = 0, PageNumber = 1, PageSize = 10 });
        }

        /// <summary>Records a call of IParishRepository.ProposeAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        Task<int> IParishRepository.ProposeAsync(ParishProposeDTO input)
        {
            Calls.Add("IParishRepository.ProposeAsync");
            LastArgument = input;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(Outcome);
        }
    }
}
