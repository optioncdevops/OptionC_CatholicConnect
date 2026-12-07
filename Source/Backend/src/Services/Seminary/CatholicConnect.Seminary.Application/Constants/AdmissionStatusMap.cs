namespace CatholicConnect.Seminary.Application.Constants
{
    /// <summary>
    /// Maps the outcome of an Admissions write (the Result of Seminary.usp_Application_Manage) to a status code and a user-facing message, and names the folder of a seminary's
    /// documents, so ApplicationService stays short.
    /// </summary>
    public static class AdmissionStatusMap
    {
        /// <summary>
        /// Describes the outcome of a write: a positive result is the success given, a known negative code is its refusal, anything else is a failed save.
        /// </summary>
        /// <param name="outcome">The value the procedure returned.</param>
        /// <param name="successCode">The status code of a success (Created or Success).</param>
        /// <param name="successMessage">The message of a success.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) Describe(int outcome, int successCode, string successMessage)
        {
            return outcome switch
            {
                > 0 => (successCode, successMessage),
                AdmissionLimits.ResultNotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                AdmissionLimits.ResultConfidential => (ErrorCodes.Forbidden, SeminaryMessages.ConfidentialRightRequired),
                AdmissionLimits.ResultClosed => (ErrorCodes.UnprocessableEntity, SeminaryMessages.ApplicationClosed),
                AdmissionLimits.ResultNotReady => (ErrorCodes.UnprocessableEntity, SeminaryMessages.ApplicationNotReady),
                AdmissionLimits.ResultStateNotInCountry => (ErrorCodes.UnprocessableEntity, SeminaryMessages.StateNotInCountry),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
            };
        }

        /// <summary>
        /// Gives the folder, relative to Doc_BasePath, that holds the documents of one seminary (Seminary/Application/Documents/{SeminaryId}).
        /// </summary>
        /// <param name="seminaryId">The seminary.</param>
        /// <returns>The relative folder.</returns>
        public static string DocumentDirectory(int seminaryId)
        {
            return Path.Combine(AdmissionLimits.DocumentFolder, ConversionHelper.ToText(seminaryId));
        }
    }
}
