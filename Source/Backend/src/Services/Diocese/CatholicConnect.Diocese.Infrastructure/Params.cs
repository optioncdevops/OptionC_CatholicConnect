namespace CatholicConnect.Diocese.Infrastructure
{
    /// <summary>
    /// SQL parameter names of the Diocese microservice, used by the SQL texts (QueryText.cs) and the stored procedures
    /// (StoredProcedure.cs). Only parameter names live here: no SQL text, no procedure names.
    /// The names are grouped in nested static classes, the way the message catalog groups its texts:
    /// - Common: the parameters every procedure of every controller of this service can take (ActionId and the paging parameters), and any
    ///   parameter that two or more controllers of this service use. Use it as Params.Common.ActionId.
    /// - One class per API controller, named like the controller without the Controller suffix (Diocese for DioceseController), that holds the
    ///   parameters only that controller's procedures take. Use it as Params.Diocese.Id. Add a class when a controller is added.
    /// Rules:
    /// - The value is the parameter name exactly as it is written in SQL Server, with the leading @.
    /// - One constant per parameter, named after it without the @ (for example Id, Status, PageNumber).
    /// - A parameter is declared once: in Common when two or more controllers use it, otherwise in the class of its controller.
    /// - ActionId is the first parameter of every procedure that serves more than one action; its value is always a DefaultNumber
    ///   member (CatholicConnect.Unified.Enums), never a literal number.
    /// </summary>
    /// <example>
    /// <code>
    /// // in the repository:
    /// var parameters = new DynamicParameters();
    /// parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
    /// parameters.Add(Params.Diocese.Id, id, DbType.Int32);
    /// </code>
    /// </example>
    public static class Params
    {
        /// <summary>
        /// Parameters shared by every controller of the Diocese microservice: the action selector and the server-side list parameters
        /// (the fields of PagedQueryDTO).
        /// </summary>
        public static class Common
        {
            /// <summary>The action the stored procedure performs; pass a DefaultNumber member, for example (int)DefaultNumber.One for an insert.</summary>
            public const string ActionId = "@ActionId";

            /// <summary>The page to return, starting at 1 (PagedQueryDTO.PageNumber).</summary>
            public const string PageNumber = "@PageNumber";

            /// <summary>The number of rows in a page (PagedQueryDTO.PageSize).</summary>
            public const string PageSize = "@PageSize";

            /// <summary>The search text, or NULL for no search (PagedQueryDTO.Search).</summary>
            public const string Search = "@Search";

            /// <summary>The sort column name, matched against a whitelist in the procedure (PagedQueryDTO.SortBy).</summary>
            public const string SortBy = "@SortBy";

            /// <summary>1 for a descending sort, 0 for ascending (PagedQueryDTO.SortDescending).</summary>
            public const string SortDescending = "@SortDescending";

            /// <summary>The signed-in user's diocese (UserContextData.DioceseId); every query of this service is limited to it.</summary>
            public const string DioceseId = "@DioceseId";

            /// <summary>The signed-in user who changes a row (UserContextData.UserId), for the UpdatedBy audit column.</summary>
            public const string UpdatedBy = "@UpdatedBy";

            /// <summary>A name (diocese, vicariate).</summary>
            public const string Name = "@Name";

            /// <summary>An e-mail address (sign-in, diocese, vicariate).</summary>
            public const string Email = "@Email";

            /// <summary>A mobile number (diocese, vicariate).</summary>
            public const string Mobile = "@Mobile";

            /// <summary>The start date (diocese, vicariate).</summary>
            public const string StartedOn = "@StartedOn";

            /// <summary>The establishment date (diocese, vicariate).</summary>
            public const string EstablishedOn = "@EstablishedOn";

            /// <summary>Free notes (diocese, vicariate).</summary>
            public const string Notes = "@Notes";

            /// <summary>The identifier of the record an action reads, changes or deletes (vicariate, parish, mission parish).</summary>
            public const string Id = "@Id";

            /// <summary>The code of a record (Id on the screens): vicariate, parish, mission parish.</summary>
            public const string Code = "@Code";

            /// <summary>The signed-in user who adds a row (UserContextData.UserId), for the CreatedBy audit column.</summary>
            public const string CreatedBy = "@CreatedBy";

            /// <summary>Address line 1.</summary>
            public const string AddressLine1 = "@AddressLine1";

            /// <summary>Address line 2.</summary>
            public const string AddressLine2 = "@AddressLine2";

            /// <summary>The city.</summary>
            public const string City = "@City";

            /// <summary>The state (dbo.State.Id).</summary>
            public const string StateId = "@StateId";

            /// <summary>The zip code.</summary>
            public const string ZipCode = "@ZipCode";

            /// <summary>The country (dbo.Country.Id).</summary>
            public const string CountryId = "@CountryId";

            /// <summary>The landline number.</summary>
            public const string Landline = "@Landline";

            /// <summary>The website address.</summary>
            public const string Website = "@Website";

            /// <summary>The history text.</summary>
            public const string History = "@History";

            /// <summary>The patron saint of a parish or mission parish.</summary>
            public const string Patron = "@Patron";
        }

        /// <summary>
        /// Parameters of the AuthenticationController procedures.
        /// </summary>
        public static class Authentication
        {
            /// <summary>The account identifier.</summary>
            public const string UserId = "@UserId";

            /// <summary>The role to sign in with, or the role whose access is checked.</summary>
            public const string RoleId = "@RoleId";

            /// <summary>The feature whose access is checked (Diocese.ModuleFeature.Id).</summary>
            public const string FeatureId = "@FeatureId";

            /// <summary>The password typed on the sign-in form; the procedure compares it with the encrypted one and never returns it.</summary>
            public const string Password = "@Password";

            /// <summary>The current password of a password change, checked by the procedure.</summary>
            public const string CurrentPassword = "@CurrentPassword";

            /// <summary>The new password of a password change, encrypted by the procedure (dbo.usp_Password_Encrypt).</summary>
            public const string NewPassword = "@NewPassword";

            /// <summary>The id of a sign-in-as transfer (dbo.LoginTransfer.Id).</summary>
            public const string TransferId = "@TransferId";

            /// <summary>The portal that consumes the transfer (a LoginTransferPortal value); a transfer made for another portal is neither consumed nor burned.</summary>
            public const string TargetPortal = "@TargetPortal";
        }

        /// <summary>
        /// Parameters of the DioceseController procedures.
        /// </summary>
        public static class Diocese
        {
            /// <summary>The motto.</summary>
            public const string Motto = "@Motto";

            /// <summary>The bishop (dbo.UserDetails.Id).</summary>
            public const string BishopId = "@BishopId";

            /// <summary>The bishop's secretary (dbo.UserDetails.Id).</summary>
            public const string BishopSecretaryId = "@BishopSecretaryId";

            /// <summary>The vicar general (dbo.UserDetails.Id).</summary>
            public const string VicarGeneralId = "@VicarGeneralId";

            /// <summary>The administrator (dbo.UserDetails.Id).</summary>
            public const string AdministratorId = "@AdministratorId";

            /// <summary>The landline number.</summary>
            public const string Phone = "@Phone";

            /// <summary>The fax number.</summary>
            public const string Fax = "@Fax";

        }

        /// <summary>
        /// Parameters of the VicariateController procedures.
        /// </summary>
        public static class Vicariate
        {
            /// <summary>The vicar (dbo.UserDetails.Id).</summary>
            public const string VicarId = "@VicarId";

        }
        /// <summary>
        /// Parameters of the ParishController procedures.
        /// </summary>
        public static class Parish
        {
            /// <summary>The vicariate of the parish, or the vicariate the list is filtered on.</summary>
            public const string VicariateId = "@VicariateId";

            /// <summary>The pastor of a new parish (dbo.UserDetails.Id).</summary>
            public const string PastorId = "@PastorId";

            /// <summary>The associate pastors of a new parish, as a JSON array of account ids.</summary>
            public const string AssociatePastorIds = "@AssociatePastorIds";

            /// <summary>The assistant pastors of a new parish, as a JSON array of account ids.</summary>
            public const string AssistantPastorIds = "@AssistantPastorIds";

            /// <summary>The landmark of the parish.</summary>
            public const string Landmark = "@Landmark";

            /// <summary>The first name of the parish administrator account.</summary>
            public const string AdminFirstName = "@AdminFirstName";

            /// <summary>The last name of the parish administrator account.</summary>
            public const string AdminLastName = "@AdminLastName";

            /// <summary>The gender of the parish administrator (0 male, 1 female).</summary>
            public const string AdminGender = "@AdminGender";

            /// <summary>The login e-mail of the parish administrator account.</summary>
            public const string AdminEmail = "@AdminEmail";

            /// <summary>The password of the parish administrator account as typed, encrypted by the procedure, or NULL to keep it.</summary>
            public const string AdminPassword = "@AdminPassword";
        }

        /// <summary>
        /// Parameters of the MissionParishController procedures.
        /// </summary>
        public static class MissionParish
        {
            /// <summary>The parish a mission parish belongs to, or the parish the list is filtered on.</summary>
            public const string MainParishId = "@MainParishId";
        }
    }
}
