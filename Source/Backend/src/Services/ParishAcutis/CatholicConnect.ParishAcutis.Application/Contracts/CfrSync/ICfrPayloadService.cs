namespace CatholicConnect.ParishAcutis.Application.Contracts.CfrSync
{
    /// <summary>
    /// Service contract that turns a source row into the body CFR expects: it trims every value, joins and cuts the values to the CFR limits and refuses what CFR would refuse.
    /// Service Responsibility:
    /// - Pure and stateless: no database, no network, no logging; a cut is reported in the note of the result so a dry run shows it.
    /// </summary>
    public interface ICfrPayloadService
    {
        #region GET Methods

        /// <summary>
        /// Builds the body of Dioceses/UpsertDiocese from a diocese row.
        /// </summary>
        /// <remarks>
        /// Purpose: The payload of a diocese.
        /// Request Flow: ICfrPushService.PushRowAsync() -> ICfrPayloadService.BuildDiocese().
        /// Validation Details: The name must not be blank (Invalid otherwise).
        /// Business Logic: The address is both address lines joined with a comma; the contact person is the administrator; every value is trimmed and cut to the CFR limit, each cut named in the note.
        /// Response Details: Ready with the payload and the notes, or Invalid with the reason.
        /// </remarks>
        /// <param name="row">The diocese row.</param>
        /// <returns>The payload result.</returns>
        CfrPayloadResult<CfrDioceseUpsertDTO> BuildDiocese(CfrSyncSourceResult row);

        /// <summary>
        /// Builds the body of Parishes/UpsertParish from a main parish row or a mission parish row.
        /// </summary>
        /// <remarks>
        /// Purpose: The payload of a parish or a mission.
        /// Request Flow: ICfrPushService.PushRowAsync() -> ICfrPayloadService.BuildParish().
        /// Validation Details: The name must not be blank (Invalid otherwise).
        /// Business Logic: A mission carries the id of its main parish; the address, the vicariate and the other values are trimmed and cut as for a diocese.
        /// Response Details: Ready with the payload and the notes, or Invalid with the reason.
        /// </remarks>
        /// <param name="row">The parish or mission row.</param>
        /// <returns>The payload result.</returns>
        CfrPayloadResult<CfrParishUpsertDTO> BuildParish(CfrSyncSourceResult row);

        /// <summary>
        /// Builds the body of Users/CreateUser from a user row.
        /// </summary>
        /// <remarks>
        /// Purpose: The payload of a user, with his Catholic Connect password.
        /// Request Flow: ICfrPushService.PushRowAsync() -> ICfrPayloadService.BuildUser().
        /// Validation Details: A missing e-mail, first name, last name or password skips the row; an e-mail that is not valid, or a password CFR would refuse, makes it Invalid.
        /// Business Logic: The entity type is diocese for a diocese user and parish otherwise, the organisation is the diocese or parish he administers, the external id is his account id and the role is CfrSyncLimits.AdministratorRoleId.
        /// Response Details: Ready with the payload (holding the password; never log it), or Skipped / Invalid with the reason.
        /// </remarks>
        /// <param name="row">The administrator row.</param>
        /// <returns>The payload result.</returns>
        CfrPayloadResult<CfrUserUpsertDTO> BuildUser(CfrSyncSourceResult row);

        #endregion GET Methods
    }
}
