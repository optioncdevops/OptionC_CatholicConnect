namespace CatholicConnect.Donor.Infrastructure.Models.Input.SurveySetting
{
    /// <summary>
    /// Input DTO of the organisation's Survey Settings (legacy save-survey-setting: a GET with the organisation from the browser, defects 1, 5
    /// and 15): exactly one of the two kinds is enabled. The organisation is the token's.
    /// </summary>
    public class SurveySettingDTO
    {
        /// <summary>Gets or sets a value indicating whether the default survey is offered for the organisation's events.</summary>
        public bool IsDefaultEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the event surveys are offered for the organisation's events.</summary>
        public bool IsEventEnabled { get; set; }
    }
}
