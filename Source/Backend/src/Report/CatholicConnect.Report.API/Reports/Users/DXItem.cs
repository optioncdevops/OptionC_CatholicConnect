namespace CatholicConnect.Report.API.Reports.Users
{
    /// <summary>
    /// The "Users" report (PrintCatalog.Users): one row per diocese with its code, email and mobile.
    /// Layout: DXItem.Designer.cs, edited in the Visual Studio report designer (its field list comes from the ObjectDataSource of type
    /// DioceseListReportResult, offered by DesignerDataTypeProvider). Data: the rows of the Diocese List, set by ViewerLayoutStore.AfterGetDataAsync.
    /// </summary>
    internal sealed partial class DXItem: XtraReport
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DXItem"/> class with the layout of the designer.
        /// </summary>
        public DXItem()
        {
            InitializeComponent();
        }
    }
}
