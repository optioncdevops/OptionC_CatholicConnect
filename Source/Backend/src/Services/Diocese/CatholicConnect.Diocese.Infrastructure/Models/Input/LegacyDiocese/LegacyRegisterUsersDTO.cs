namespace CatholicConnect.Diocese.Infrastructure.Models.Input.LegacyDiocese
{
    /// <summary>
    /// The JSON body of the legacy Training/RegisterUsers (TrainingInputs.RegisterUsers), read by the Diocese API to check it before the call is
    /// forwarded unchanged (Doc/Migration/OptionCDioceseApi/Inventory/E_filelibrary_training_support.md section 14).
    /// </summary>
    public class LegacyRegisterUsersDTO
    {
        /// <summary>Gets or sets the training event id.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the user ids joined by commas.</summary>
        public string? UsersList { get; set; }
    }
}
