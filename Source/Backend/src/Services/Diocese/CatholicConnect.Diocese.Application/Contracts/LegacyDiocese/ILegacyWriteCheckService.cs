namespace CatholicConnect.Diocese.Application.Contracts.LegacyDiocese
{
    /// <summary>
    /// Service contract of the business rules the Diocese API applies to a legacy write call after its body passed the validator and before it is
    /// forwarded (LegacyWriteGuard): rules that need data, and the making safe of rich text.
    /// </summary>
    public interface ILegacyWriteCheckService
    {
        #region POST Methods

        /// <summary>
        /// Checks that no other school group of the caller's diocese has the name of the group being saved.
        /// </summary>
        /// <remarks>
        /// Purpose: Answer a duplicate name with a clear 409 (the legacy unique index ends in a 500).
        /// Request Flow: LegacyDioceseForwarder.ForwardAsync() -> LegacyWriteGuard.CheckAsync() -> ILegacyWriteCheckService.CheckSchoolGroupNameAsync() -> ILegacyDioceseReader.GetSchoolGroupsAsync().
        /// Validation Details: LegacySchoolGroupSaveDTOValidator or LegacySchoolGroupUpdateDTOValidator passed.
        /// Business Logic: The trimmed name is compared, letter case ignored, with every group of the diocese except the one being edited.
        /// Service Interaction: Calls ILegacyDioceseReader.GetSchoolGroupsAsync().
        /// Response Details: Success; Conflict "A School Group With This Name Already Exists."; 503 when the list cannot be read; InternalServerError.
        /// </remarks>
        /// <param name="input">The group being saved.</param>
        /// <param name="schoolGroupId">The id of the group being edited, 0 for an insert.</param>
        /// <param name="target">The allowed call (legacy diocese and login).</param>
        /// <returns>ResultArgs with Success when the save may go ahead.</returns>
        Task<ResultArgs> CheckSchoolGroupNameAsync(LegacySchoolGroupSaveDTO input, int schoolGroupId, LegacyForwardResult target);

        /// <summary>
        /// Makes the rich-text content of a training event safe before it is forwarded.
        /// </summary>
        /// <remarks>
        /// Purpose: The legacy API stores and shows the content as HTML without any check.
        /// Request Flow: LegacyDioceseForwarder.ForwardAsync() -> LegacyWriteGuard.CheckAsync() -> ILegacyWriteCheckService.PrepareTrainingEvent().
        /// Validation Details: LegacyTrainingEventSaveDTOValidator passed (the content holds text once made safe).
        /// Business Logic: Description becomes ConversionHelper.ToSafeRichText(Description).
        /// Service Interaction: None.
        /// Response Details: Success; InternalServerError.
        /// </remarks>
        /// <param name="input">The event being saved; its Description is replaced.</param>
        /// <returns>ResultArgs with Success when the save may go ahead.</returns>
        ResultArgs PrepareTrainingEvent(LegacyTrainingEventSaveDTO input);

        #endregion POST Methods
    }
}
