namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// The database a report reads. The Report service has two connection strings because the platform keeps its data in two databases.
    /// </summary>
    public enum ReportDatabase
    {
        /// <summary>The Diocese, Parish and ParishAcutis database (optionccom_parish), ConnectionStrings:ConnString, read through IDapperHandler.</summary>
        Parish = 1,

        /// <summary>The Event and Donor database (optionccom_ed), ConnectionStrings:EDConnString, read through IEDDapperHandler.</summary>
        EventDonor = 2
    }
}
