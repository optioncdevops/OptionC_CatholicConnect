namespace CatholicConnect.Diocese.Infrastructure.Models.Input.LegacyDiocese
{
    /// <summary>
    /// The legacy OptionC Diocese API endpoint a forwarded call asks for, bound from the route
    /// api/v1/Legacy/{LegacyController}/{LegacyAction} of LegacyDioceseController. The query string and the body are forwarded unchanged and
    /// are not part of this DTO.
    /// </summary>
    public class LegacyForwardDTO
    {
        /// <summary>Gets or sets the legacy controller name without the "Controller" suffix (for example "CatholicSchool").</summary>
        public string LegacyController { get; set; } = string.Empty;

        /// <summary>Gets or sets the legacy action name (for example "GetList").</summary>
        public string LegacyAction { get; set; } = string.Empty;
    }
}
