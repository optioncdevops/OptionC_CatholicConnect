namespace CatholicConnect.DPCommon.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the DPCommon library (SQL Server), shared by the Diocese and Parish services. A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name; never the sp_ prefix. The objects of this library are in dbo (owner decision 2026-11-12).
    /// - The read/write procedure of a feature is {Schema}.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is {Schema}.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose}, with the feature's XML doc that lists the ActionId values it handles.
    /// - The procedure itself is a numbered script in Source/Database/2.Script.
    /// </summary>
    public static class StoredProcedure
    {
        /// <summary>
        /// Religious person operations (religious women 9, religious men 8, seminarians 35) of the signed-in user's diocese, or of the signed-in user's parish for
        /// the Parish portal, selected by @ActionId (1 insert, 2 update, 3 delete, 4 get by id with the sacraments and the two grids, 5 get list, 6 options,
        /// 7 photo file name, 8 set photo, 9 remove photo). Parameters: @ActionId, @DioceseId, @ParishId, @PersonType, @Id, @TargetParishId, @MissionParishId,
        /// the profile, contact and address columns, @Notes, @HasPortalAccess, @LoginEmail, @Password, @IsActive, @IsLocked, @PhotoFileName, the sacrament columns,
        /// @Educations (<see cref="ReligiousEducationType"/>), @Formations (<see cref="ReligiousFormationType"/>), @CreatedBy, @UpdatedBy, the paging parameters.
        /// </summary>
        public const string ReligiousPersonManage = "dbo.usp_ReligiousPerson_Manage";

        /// <summary>The table type of the education grid of a save (RowNo, EducationLevelId, EducationProgramId, Institution, YearOfPassing, Notes).</summary>
        public const string ReligiousEducationType = "dbo.ReligiousEducationType";

        /// <summary>The table type of the formation grid of a save (RowNo, FormationStageId, Institution, HeadOfInstitution, DateFrom, DateTo, Place).</summary>
        public const string ReligiousFormationType = "dbo.ReligiousFormationType";
    }
}
