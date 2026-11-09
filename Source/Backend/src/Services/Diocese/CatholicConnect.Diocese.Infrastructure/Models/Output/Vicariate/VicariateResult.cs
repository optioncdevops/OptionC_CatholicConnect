namespace CatholicConnect.Diocese.Infrastructure.Models.Output.Vicariate
{
    /// <summary>
    /// A vicariate as the list shows it (Diocese.usp_Vicariate_Manage ActionId 5).
    /// </summary>
    public class VicariateBaseResult
    {
        /// <summary>
        /// Gets or sets the vicariate identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the vicariate code (Id on the screens).
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vicariate name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the vicar general, or null.
        /// </summary>
        public int? VicarId { get; set; }

        /// <summary>
        /// Gets or sets the name of the vicar general, or null.
        /// </summary>
        public string? VicarName { get; set; }

        /// <summary>
        /// Gets or sets the establishment date.
        /// </summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the mobile number.
        /// </summary>
        public string Mobile { get; set; } = string.Empty;
    }

    /// <summary>
    /// A vicariate with every field of the edit form (Diocese.usp_Vicariate_Manage ActionId 4).
    /// </summary>
    public class VicariateResult: VicariateBaseResult
    {
        /// <summary>
        /// Gets or sets the start date.
        /// </summary>
        public DateTime StartedOn { get; set; }

        /// <summary>
        /// Gets or sets the landline number.
        /// </summary>
        public string? Landline { get; set; }

        /// <summary>
        /// Gets or sets the notes.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The code setting of the diocese for vicariates (result 2 of Diocese.usp_Vicariate_Manage ActionId 6).
    /// </summary>
    public class VicariateCodeSettingResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the server generates the vicariate codes (then the form hides the Id field).
        /// </summary>
        public bool IsAutoCode { get; set; }

        /// <summary>
        /// Gets or sets the prefix of generated codes, or null.
        /// </summary>
        public string? VicariatePrefix { get; set; }
    }

    /// <summary>
    /// The lists of the vicariate form: the possible vicars and the code setting.
    /// </summary>
    public class VicariateOptionsResult: VicariateCodeSettingResult
    {
        /// <summary>
        /// Gets or sets the active pastors, associate pastors and assistant pastors of the diocese.
        /// </summary>
        public List<LookupResult> Vicars { get; set; } = [];
    }

    /// <summary>
    /// The result codes of the add, update and delete actions of Diocese.usp_Vicariate_Manage (an add returns the new id when positive).
    /// </summary>
    public enum VicariateSaveStatus
    {
        /// <summary>A vicariate with the same code exists in the diocese.</summary>
        CodeExists = -99,

        /// <summary>A vicariate with the same name exists in the diocese.</summary>
        NameExists = -98,

        /// <summary>A vicariate with the same e-mail exists in the diocese.</summary>
        EmailExists = -97,

        /// <summary>The code is required because the diocese does not generate codes.</summary>
        CodeRequired = -3,

        /// <summary>The vicar is not an active pastor of the diocese.</summary>
        InvalidVicar = -2,

        /// <summary>The vicariate does not exist in the diocese.</summary>
        NotFound = 0,

        /// <summary>The vicariate is used by a parish or mission parish and cannot be deleted.</summary>
        InUse = -4,

        /// <summary>The vicariate was updated or deleted.</summary>
        Done = 1
    }
}
