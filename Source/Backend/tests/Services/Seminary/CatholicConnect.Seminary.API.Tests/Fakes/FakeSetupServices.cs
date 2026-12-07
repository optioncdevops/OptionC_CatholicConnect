namespace CatholicConnect.Seminary.API.Tests.Fakes
{
    /// <summary>
    /// Hand-written fakes of the module 2 services for the controller tests: every call is recorded with its argument and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeSetupServices: ISeminaryProfileService, IStaffService, ISettingsService
    {
        /// <summary>Gets or sets the answer of every call (200 by default).</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the calls in order: the method name and its argument.</summary>
        public List<(string Method, object? Argument)> Calls { get; } = [];

        /// <summary>Records a call.</summary>
        /// <param name="method">The method.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string method, object? argument)
        {
            Calls.Add((method, argument));
            return Task.FromResult(Answer);
        }

        /// <summary>Records ISeminaryProfileService.GetAsync and ISettingsService.GetAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAsync()
        {
            return Record(nameof(GetAsync), null);
        }

        /// <summary>Records ISeminaryProfileService.UpdateAsync.</summary>
        /// <param name="input">The details.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(SeminaryProfileDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records IStaffService.GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(StaffQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records IStaffService.GetByIdAsync.</summary>
        /// <param name="id">The staff member.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id);
        }

        /// <summary>Records IStaffService.GetRightsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRightsAsync()
        {
            return Record(nameof(GetRightsAsync), null);
        }

        /// <summary>Records IStaffService.SetActiveAsync.</summary>
        /// <param name="input">The staff member and the value.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetActiveAsync(StaffActiveDTO input)
        {
            return Record(nameof(SetActiveAsync), input);
        }

        /// <summary>Records IStaffService.GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync), null);
        }

        /// <summary>Records IStaffService.GetPhotoAsync.</summary>
        /// <param name="id">The staff member.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoAsync(int id)
        {
            return Record(nameof(GetPhotoAsync), id);
        }

        /// <summary>Records IStaffService.SavePhotoAsync.</summary>
        /// <param name="input">The staff member and the image.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SavePhotoAsync(StaffPhotoDTO input)
        {
            return Record(nameof(SavePhotoAsync), input);
        }

        /// <summary>Records IStaffService.DeletePhotoAsync.</summary>
        /// <param name="input">The staff member.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeletePhotoAsync(StaffIdDTO input)
        {
            return Record(nameof(DeletePhotoAsync), input);
        }

        /// <summary>Records IStaffService.AddAsync.</summary>
        /// <param name="input">The staff member.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(StaffDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records IStaffService.UpdateAsync.</summary>
        /// <param name="input">The staff member.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(StaffUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records IStaffService.EndAccessAsync.</summary>
        /// <param name="input">The staff member.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> EndAccessAsync(StaffIdDTO input)
        {
            return Record(nameof(EndAccessAsync), input);
        }

        /// <summary>Records IStaffService.SaveRightsAsync.</summary>
        /// <param name="input">The rows.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveRightsAsync(UserRightsDTO input)
        {
            return Record(nameof(SaveRightsAsync), input);
        }

        /// <summary>Records IStaffService.SetPasswordAsync.</summary>
        /// <param name="input">The password.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetPasswordAsync(StaffPasswordDTO input)
        {
            return Record(nameof(SetPasswordAsync), input);
        }

        /// <summary>Records ISettingsService.SaveYearLevelAsync.</summary>
        /// <param name="input">The year level.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveYearLevelAsync(YearLevelDTO input)
        {
            return Record(nameof(SaveYearLevelAsync), input);
        }

        /// <summary>Records ISettingsService.SaveGradeAsync.</summary>
        /// <param name="input">The grade.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveGradeAsync(GradeScaleDTO input)
        {
            return Record(nameof(SaveGradeAsync), input);
        }

        /// <summary>Records ISettingsService.SaveMasterValueAsync.</summary>
        /// <param name="input">The value.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveMasterValueAsync(MasterValueDTO input)
        {
            return Record(nameof(SaveMasterValueAsync), input);
        }

        /// <summary>Records ISettingsService.MoveYearLevelAsync.</summary>
        /// <param name="input">The move.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MoveYearLevelAsync(YearLevelMoveDTO input)
        {
            return Record(nameof(MoveYearLevelAsync), input);
        }

        /// <summary>Records ISettingsService.SaveValuesAsync.</summary>
        /// <param name="input">The values.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveValuesAsync(SettingValuesDTO input)
        {
            return Record(nameof(SaveValuesAsync), input);
        }

        /// <summary>Records ISettingsService.DeleteYearLevelAsync.</summary>
        /// <param name="id">The year level.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteYearLevelAsync(int id)
        {
            return Record(nameof(DeleteYearLevelAsync), id);
        }

        /// <summary>Records ISettingsService.DeleteGradeAsync.</summary>
        /// <param name="id">The grade.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteGradeAsync(int id)
        {
            return Record(nameof(DeleteGradeAsync), id);
        }

        /// <summary>Records ISettingsService.DeleteMasterValueAsync.</summary>
        /// <param name="id">The value.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteMasterValueAsync(int id)
        {
            return Record(nameof(DeleteMasterValueAsync), id);
        }
    }
}
