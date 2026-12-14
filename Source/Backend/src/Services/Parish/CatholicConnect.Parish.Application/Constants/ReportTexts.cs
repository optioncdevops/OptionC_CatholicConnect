namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// The texts of the printed and exported reports of phase 13 (decision P74): the report titles, the column headers of the Excel exports, the filter and
    /// footer lines, and the words of the coded values. The print page of the app writes its own headers; the export uses these.
    /// </summary>
    public static class ReportTexts
    {
        /// <summary>Title of the birthday report (feature 72).</summary>
        public const string BirthdayTitle = "Birthday Report";

        /// <summary>Title of the registered member report (feature 74, the legacy "Member Statistics").</summary>
        public const string RegisteredMembersTitle = "Member Statistics Report";

        /// <summary>Title of the parish member report (feature 96).</summary>
        public const string ParishMembersTitle = "Parish Member Report";

        /// <summary>Title of the member notes report (feature 77).</summary>
        public const string MemberNotesTitle = "Member Notes Report";

        /// <summary>Title of the active member directory.</summary>
        public const string ActiveMembersTitle = "Active Members";

        /// <summary>Title of the inactive member directory.</summary>
        public const string InactiveMembersTitle = "Inactive Members";

        /// <summary>Title of the religious men directory.</summary>
        public const string ReligiousMenTitle = "Religious Orders Men";

        /// <summary>Title of the religious women directory.</summary>
        public const string ReligiousWomenTitle = "Religious Orders Women";

        /// <summary>Title of the clergy directory.</summary>
        public const string ClergyTitle = "Clergy";

        /// <summary>Title of the family directory.</summary>
        public const string FamiliesTitle = "Families";

        /// <summary>Title of the family statistics (feature 73).</summary>
        public const string FamilyStatisticsTitle = "Family Statistics Report";

        /// <summary>Title of the ministry members report (feature 95, the legacy "Tags").</summary>
        public const string MinistryMembersTitle = "Ministry Members Report";

        /// <summary>Title of the parish ministries report (feature 97).</summary>
        public const string ParishMinistriesTitle = "Parish Ministries Report";

        /// <summary>Header: the member or family code.</summary>
        public const string IdHeader = "Id";

        /// <summary>Header: the name of a person or a family.</summary>
        public const string NameHeader = "Name";

        /// <summary>Header: the member's name.</summary>
        public const string MemberNameHeader = "Member Name";

        /// <summary>Header: the family code.</summary>
        public const string FamilyIdHeader = "Family Id";

        /// <summary>Header: the family name.</summary>
        public const string FamilyNameHeader = "Family Name";

        /// <summary>Header: the head of a family.</summary>
        public const string HeadOfFamilyHeader = "Head Of Family";

        /// <summary>Header: the date of birth.</summary>
        public const string DateOfBirthHeader = "Date Of Birth";

        /// <summary>Header: the mobile number.</summary>
        public const string MobileHeader = "Mobile Number";

        /// <summary>Header: the home phone of a family.</summary>
        public const string HomePhoneHeader = "Home Phone";

        /// <summary>Header: the e-mail.</summary>
        public const string EmailHeader = "Email";

        /// <summary>Header: the gender.</summary>
        public const string GenderHeader = "Gender";

        /// <summary>Header: the marital status.</summary>
        public const string MaritalStatusHeader = "Marital Status";

        /// <summary>Header: the date a member or a family was registered.</summary>
        public const string RegisteredOnHeader = "Registered Date";

        /// <summary>Header: the city of the family.</summary>
        public const string CityHeader = "City";

        /// <summary>Header: the active or inactive status.</summary>
        public const string StatusHeader = "Status";

        /// <summary>Header: the date of a note.</summary>
        public const string NoteDateHeader = "Note Date";

        /// <summary>Header: the title of a note.</summary>
        public const string TitleHeader = "Title";

        /// <summary>Header: the text of a note.</summary>
        public const string NotesHeader = "Notes";

        /// <summary>Header: the designation of a religious person or the role of a clergy member.</summary>
        public const string PositionHeader = "Position";

        /// <summary>Header: the number of members of a family.</summary>
        public const string TotalMembersHeader = "Total Members";

        /// <summary>Header: the month of the family statistics.</summary>
        public const string MonthHeader = "Month";

        /// <summary>Header: the families registered in the month.</summary>
        public const string NewFamiliesHeader = "New Families";

        /// <summary>Header: the families active at the end of the month.</summary>
        public const string ActiveFamiliesHeader = "Active Families";

        /// <summary>Header: the families made inactive in the month.</summary>
        public const string InactiveFamiliesHeader = "Inactive Families";

        /// <summary>Header: the families deleted in the month.</summary>
        public const string DeletedFamiliesHeader = "Deleted Families";

        /// <summary>Header: the families transferred to another parish in the month.</summary>
        public const string TransferredFamiliesHeader = "Transferred Families";

        /// <summary>Header: the kind of a ministry.</summary>
        public const string MinistryTypeHeader = "Ministry Type";

        /// <summary>Header: the name of a ministry.</summary>
        public const string MinistryNameHeader = "Ministry Name";

        /// <summary>Header: the active directors of a ministry.</summary>
        public const string MinistryHeadHeader = "Ministry Head";

        /// <summary>Header: the establishment date of a ministry.</summary>
        public const string DateEstablishedHeader = "Date Established";

        /// <summary>Header: the number of active members of a ministry.</summary>
        public const string ActiveMembersHeader = "Active Members";

        /// <summary>Header: the person type of a ministry member (Member, Pastor, Religious Men, Religious Women).</summary>
        public const string PersonTypeHeader = "Person Type";

        /// <summary>Header: the management role of a ministry member.</summary>
        public const string RoleHeader = "Role";

        /// <summary>Header: the date a ministry member joined.</summary>
        public const string DateOfJoiningHeader = "Date Of Joining";

        /// <summary>Header: the date a ministry member left.</summary>
        public const string DateOfExitHeader = "Date Of Exit";
        /// <summary>Title of the baptism report (feature 79).</summary>
        public const string BaptismReportTitle = "Baptism Report";

        /// <summary>Title of the holy eucharist report (feature 80).</summary>
        public const string EucharistReportTitle = "Holy Eucharist Report";

        /// <summary>Title of the confirmation report (feature 81).</summary>
        public const string ConfirmationReportTitle = "Confirmation Report";

        /// <summary>Title of the matrimony report (feature 82).</summary>
        public const string MatrimonyReportTitle = "Matrimony Report";

        /// <summary>Title of the bereavement and funeral report (feature 83).</summary>
        public const string FuneralReportTitle = "Bereavement And Funeral Report";

        /// <summary>Header: the code of a baptism entry.</summary>
        public const string BaptismIdHeader = "Baptism Id";

        /// <summary>Header: the code of a holy eucharist entry.</summary>
        public const string EucharistIdHeader = "Holy Eucharist Id";

        /// <summary>Header: the code of a confirmation entry.</summary>
        public const string ConfirmationIdHeader = "Confirmation Id";

        /// <summary>Header: the code of a matrimony entry.</summary>
        public const string MatrimonyIdHeader = "Matrimony Id";

        /// <summary>Header: the code of a funeral entry.</summary>
        public const string FuneralIdHeader = "Funeral Id";

        /// <summary>Header: the Christian name given at baptism.</summary>
        public const string BaptismNameHeader = "Baptism Name";

        /// <summary>Header: the father's name.</summary>
        public const string FatherNameHeader = "Father Name";

        /// <summary>Header: the mother's name.</summary>
        public const string MotherNameHeader = "Mother Name";

        /// <summary>Header: the godfather's name.</summary>
        public const string GodfatherNameHeader = "Godfather Name";

        /// <summary>Header: the godmother's name.</summary>
        public const string GodmotherNameHeader = "Godmother Name";

        /// <summary>Header and range label: the baptism date.</summary>
        public const string BaptismDateHeader = "Baptism Date";

        /// <summary>Header and range label: the date of the first holy communion.</summary>
        public const string EucharistDateHeader = "Holy Eucharist Date";

        /// <summary>Header: the date of the first reconciliation.</summary>
        public const string ReconciliationDateHeader = "First Reconciliation Date";

        /// <summary>Header: the confirmation name.</summary>
        public const string ConfirmationNameHeader = "Confirmation Name";

        /// <summary>Header: the confirmation sponsor's name.</summary>
        public const string SponsorNameHeader = "Sponsor Name";

        /// <summary>Header and range label: the confirmation date.</summary>
        public const string ConfirmationDateHeader = "Confirmation Date";

        /// <summary>Header: the bridegroom.</summary>
        public const string GroomNameHeader = "Bridegroom";

        /// <summary>Header: the bridegroom's father's name.</summary>
        public const string GroomFatherNameHeader = "Bridegroom Father Name";

        /// <summary>Header: the bridegroom's mother's name.</summary>
        public const string GroomMotherNameHeader = "Bridegroom Mother Name";

        /// <summary>Header: the bride.</summary>
        public const string BrideNameHeader = "Bride";

        /// <summary>Header: the bride's father's name.</summary>
        public const string BrideFatherNameHeader = "Bride Father Name";

        /// <summary>Header: the bride's mother's name.</summary>
        public const string BrideMotherNameHeader = "Bride Mother Name";

        /// <summary>Header and range label: the marriage date.</summary>
        public const string MarriageDateHeader = "Marriage Date";

        /// <summary>Header: the first witness of a marriage.</summary>
        public const string FirstWitnessHeader = "First Witness";

        /// <summary>Header: the second witness of a marriage.</summary>
        public const string SecondWitnessHeader = "Second Witness";

        /// <summary>Header and range label: the date of death.</summary>
        public const string DateOfDeathHeader = "Date Of Death";

        /// <summary>Header: the place of death.</summary>
        public const string PlaceOfDeathHeader = "Place Of Death";

        /// <summary>Header: the cause of death.</summary>
        public const string CauseOfDeathHeader = "Cause Of Death";

        /// <summary>Header: the name of the spouse of the deceased.</summary>
        public const string SpouseNameHeader = "Spouse Name";

        /// <summary>Header: the burial date.</summary>
        public const string BurialDateHeader = "Burial Date";

        /// <summary>Header: the burial place.</summary>
        public const string BurialPlaceHeader = "Burial Place";

        /// <summary>Header: the place of the funeral service.</summary>
        public const string FuneralPlaceHeader = "Funeral Place";

        /// <summary>Header: the place of a sacrament.</summary>
        public const string PlaceHeader = "Place";

        /// <summary>Header: the minister of a sacrament.</summary>
        public const string MinisterHeader = "Minister";

        /// <summary>Header: the register book number.</summary>
        public const string BookNumberHeader = "Book Number";

        /// <summary>Header: the page of the register book.</summary>
        public const string BookPageHeader = "Book Page";

        /// <summary>Header: the entry number on the page.</summary>
        public const string EntryNumberHeader = "Entry Number";

        /// <summary>Filter label of the year of the family statistics.</summary>
        public const string YearLabel = "Year";

        /// <summary>Filter label of the church of the family statistics.</summary>
        public const string ChurchLabel = "Parish Or Mission Parish";

        /// <summary>Filter label of the ministry kind.</summary>
        public const string MinistryTypeLabel = "Ministry Type";

        /// <summary>Filter label of the ministry.</summary>
        public const string MinistryLabel = "Ministry";

        /// <summary>The word of an association.</summary>
        public const string AssociationText = "Association";

        /// <summary>The word of a council.</summary>
        public const string CouncilText = "Council";

        /// <summary>The word of a community.</summary>
        public const string CommunityText = "Community";

        /// <summary>The word of an active ministry member.</summary>
        public const string ActiveText = "Active";

        /// <summary>The word of an inactive ministry member.</summary>
        public const string InactiveText = "Inactive";

        /// <summary>The word of a ministry member who left.</summary>
        public const string ExitText = "Exit";

        /// <summary>Filter label of the birthday range (the month and the day of the two dates).</summary>
        public const string BirthdayLabel = "Birthday";

        /// <summary>Filter label of the custom report type.</summary>
        public const string ReportTypeLabel = "Report Type";

        /// <summary>The word of the member custom report type.</summary>
        public const string MemberTypeText = "Member";

        /// <summary>The word of the staff custom report type.</summary>
        public const string StaffTypeText = "Staff";

        /// <summary>The word of the family custom report type.</summary>
        public const string FamilyTypeText = "Family";

        /// <summary>The word of the religious men custom report type.</summary>
        public const string ReligiousMenTypeText = "Religious Orders Men";

        /// <summary>The word of the religious women custom report type.</summary>
        public const string ReligiousWomenTypeText = "Religious Orders Women";

        /// <summary>The value of a filter that is not applied.</summary>
        public const string AllValue = "All";

        /// <summary>Title of the mass request report (feature 75).</summary>
        public const string MassRequestReportTitle = "Mass Request Report";

        /// <summary>Header: whom a mass is dedicated to.</summary>
        public const string DedicatedToHeader = "Dedicated To";

        /// <summary>Header: the mass intention.</summary>
        public const string MassIntentionHeader = "Mass Intention";

        /// <summary>Header: the first choice date of a mass request.</summary>
        public const string FirstChoiceDateHeader = "First Choice Date";

        /// <summary>Header: the second choice date of a mass request.</summary>
        public const string SecondChoiceDateHeader = "Second Choice Date";

        /// <summary>Header and filter label: the day a mass request was made.</summary>
        public const string RequestDateHeader = "Request Date";

        /// <summary>Header: the church of a mass request.</summary>
        public const string ChurchHeader = "Parish";

        /// <summary>Header: the amount recorded with an approved mass request.</summary>
        public const string AmountHeader = "Amount";

        /// <summary>The word of a Requested mass request.</summary>
        public const string RequestedText = "Requested";

        /// <summary>The word of an Approved mass request.</summary>
        public const string ApprovedText = "Approved";

        /// <summary>The word of a Rejected mass request.</summary>
        public const string RejectedText = "Rejected";

        /// <summary>
        /// The filter line of a date range ("Date From 01/11/2026 To 30/11/2026", "Date From 01/11/2026", "Date To 30/11/2026"), or null when neither day is given.
        /// </summary>
        /// <param name="label">The name of the range ("Date", "Date Of Birth", "Registered Date").</param>
        /// <param name="fromDate">The first day, or null.</param>
        /// <param name="toDate">The last day, or null.</param>
        /// <returns>The line, or null.</returns>
        public static string? RangeLine(string label, DateTime? fromDate, DateTime? toDate)
        {
            if (fromDate is null)
            {
                return toDate is null ? null : $"{label} To {ConversionHelper.FormatDate(toDate)}";
            }

            return toDate is null ? $"{label} From {ConversionHelper.FormatDate(fromDate)}" : $"{label} From {ConversionHelper.FormatDate(fromDate)} To {ConversionHelper.FormatDate(toDate)}";
        }

        /// <summary>
        /// The lines above an exported report: the parish name, its address, the diocese, the report title and the filter lines (empty ones are skipped by the
        /// writer).
        /// </summary>
        /// <param name="header">The letterhead of the parish.</param>
        /// <param name="title">The report title.</param>
        /// <param name="filters">The filter lines (null entries are skipped).</param>
        /// <returns>The lines, in order.</returns>
        public static IReadOnlyList<string?> TitleLines(ReportHeaderResult header, string title, IEnumerable<string?> filters)
        {
            ArgumentNullException.ThrowIfNull(header);
            ArgumentNullException.ThrowIfNull(filters);
            string address = string.Join(", ", new[] { header.AddressLine1, header.AddressLine2, header.City, header.StateName, header.ZipCode, header.CountryName }.Where(part => !string.IsNullOrWhiteSpace(part)));
            return [header.ParishName, address, header.DioceseName, title, .. filters];
        }

        /// <summary>
        /// The filter line of the search text ("Search: Smith"), or null when there is none.
        /// </summary>
        /// <param name="search">The search text, or null.</param>
        /// <returns>The line, or null.</returns>
        public static string? SearchLine(string? search)
        {
            return string.IsNullOrWhiteSpace(search) ? null : $"Search: {search.Trim()}";
        }

        /// <summary>
        /// The line under a printed or exported report ("Printed On 15/11/2026 10:30 AM (UTC) By Jane Doe").
        /// </summary>
        /// <param name="printedOn">The time the report was read (UTC).</param>
        /// <param name="printedBy">The name of the caller, or null.</param>
        /// <returns>The line.</returns>
        public static string FooterLine(DateTime printedOn, string? printedBy)
        {
            string time = $"Printed On {ConversionHelper.FormatDateTime(printedOn)} (UTC)";
            return string.IsNullOrWhiteSpace(printedBy) ? time : $"{time} By {printedBy}";
        }

        /// <summary>
        /// The word of a gender value (0 Male, 1 Female).
        /// </summary>
        /// <param name="gender">The value, or null.</param>
        /// <returns>The word, or null for no or an unknown value.</returns>
        public static string? GenderText(byte? gender)
        {
            return gender switch
            {
                0 => ImportChoices.Male,
                1 => ImportChoices.Female,
                _ => null
            };
        }

        /// <summary>
        /// The word of a marital status value (1 Single, 2 Married).
        /// </summary>
        /// <param name="maritalStatus">The value, or null.</param>
        /// <returns>The word, or null for no or an unknown value.</returns>
        public static string? MaritalStatusText(byte? maritalStatus)
        {
            return maritalStatus switch
            {
                1 => ImportChoices.Single,
                2 => ImportChoices.Married,
                _ => null
            };
        }

        /// <summary>
        /// The title of a member directory type.
        /// </summary>
        /// <param name="type">The directory type.</param>
        /// <returns>The title.</returns>
        public static string DirectoryTitle(DirectoryType type)
        {
            return type switch
            {
                DirectoryType.ActiveMembers => ActiveMembersTitle,
                DirectoryType.InactiveMembers => InactiveMembersTitle,
                DirectoryType.ReligiousMen => ReligiousMenTitle,
                DirectoryType.ReligiousWomen => ReligiousWomenTitle,
                DirectoryType.Clergy => ClergyTitle,
                DirectoryType.Families => FamiliesTitle,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        }

        /// <summary>
        /// The filter line of one coded filter ("Gender: Female", "Gender: All").
        /// </summary>
        /// <param name="label">The name of the filter.</param>
        /// <param name="value">The word of the chosen value, or null for all.</param>
        /// <returns>The line.</returns>
        public static string ChoiceLine(string label, string? value)
        {
            return $"{label}: {value ?? AllValue}";
        }

        /// <summary>
        /// The word of a mass request status (1 Requested, 2 Approved, 3 Rejected).
        /// </summary>
        /// <param name="status">The status, or null.</param>
        /// <returns>The word, or null for no or an unknown value.</returns>
        public static string? MassRequestStatusText(int? status)
        {
            return status switch
            {
                (int)MassRequestStatus.Requested => RequestedText,
                (int)MassRequestStatus.Approved => ApprovedText,
                (int)MassRequestStatus.Rejected => RejectedText,
                _ => null
            };
        }

        /// <summary>
        /// The filter line of the year of the family statistics ("Year: 2025").
        /// </summary>
        /// <param name="year">The year.</param>
        /// <returns>The line.</returns>
        public static string YearLine(int year)
        {
            return $"{YearLabel}: {year}";
        }

        /// <summary>
        /// The word of a ministry kind.
        /// </summary>
        /// <param name="kind">The ministry kind.</param>
        /// <returns>The word.</returns>
        public static string MinistryKindText(MinistryKind kind)
        {
            return kind switch
            {
                MinistryKind.Association => AssociationText,
                MinistryKind.Council => CouncilText,
                MinistryKind.Community => CommunityText,
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
            };
        }

        /// <summary>
        /// The word of a custom report type.
        /// </summary>
        /// <param name="reportType">The report type.</param>
        /// <returns>The word.</returns>
        public static string CustomReportTypeText(CustomReportType reportType)
        {
            return reportType switch
            {
                CustomReportType.Member => MemberTypeText,
                CustomReportType.Staff => StaffTypeText,
                CustomReportType.Family => FamilyTypeText,
                CustomReportType.ReligiousMen => ReligiousMenTypeText,
                CustomReportType.ReligiousWomen => ReligiousWomenTypeText,
                _ => throw new ArgumentOutOfRangeException(nameof(reportType), reportType, null)
            };
        }

        /// <summary>
        /// The lines under the title of a printed or exported custom report: the type ("Report Type: Member") and the description when there is one.
        /// </summary>
        /// <param name="reportType">The report type.</param>
        /// <param name="description">The description, or null.</param>
        /// <returns>The lines.</returns>
        public static IReadOnlyList<string> CustomReportLines(CustomReportType reportType, string? description)
        {
            string type = ChoiceLine(ReportTypeLabel, CustomReportTypeText(reportType));
            return string.IsNullOrWhiteSpace(description) ? [type] : [type, description.Trim()];
        }

        /// <summary>
        /// The Excel kind of a catalogue value kind (1 date, 2 number, else text).
        /// </summary>
        /// <param name="valueKind">The value kind of Parish.CustomReportColumn.</param>
        /// <returns>The kind of the export column.</returns>
        public static ExcelListValueKind CustomReportValueKind(byte valueKind)
        {
            return valueKind switch
            {
                1 => ExcelListValueKind.Date,
                2 => ExcelListValueKind.Number,
                _ => ExcelListValueKind.Text
            };
        }

        /// <summary>
        /// The word of a ministry member status (1 Active, 2 Inactive, 3 Exit).
        /// </summary>
        /// <param name="status">The status.</param>
        /// <returns>The word, or null for an unknown value.</returns>
        public static string? MinistryMemberStatusText(byte status)
        {
            return status switch
            {
                MinistryMemberStatus.Active => ActiveText,
                MinistryMemberStatus.Inactive => InactiveText,
                MinistryMemberStatus.Exit => ExitText,
                _ => null
            };
        }

        /// <summary>Title of the Virtual Store items list (feature 117, print and export).</summary>
        public const string StoreItemsTitle = "Virtual Store Items";

        /// <summary>Title of the stock balance (feature 119, print and export).</summary>
        public const string StoreStockBalanceTitle = "Virtual Store Stock Balance";

        /// <summary>Title of the stock history (feature 119, print and export).</summary>
        public const string StoreStockMovementsTitle = "Virtual Store Stock History";

        /// <summary>Title of the low stock list (feature 119, print and export).</summary>
        public const string StoreLowStockTitle = "Virtual Store Low Stock";

        /// <summary>Title of the sales history (feature 120, export).</summary>
        public const string StoreSalesTitle = "Virtual Store Sales";

        /// <summary>Title of the returns list (feature 121, export).</summary>
        public const string StoreReturnsTitle = "Virtual Store Returns";

        /// <summary>Title of the daily sales report (feature 122, export).</summary>
        public const string StoreDailySalesTitle = "Virtual Store Daily Sales";

        /// <summary>Title of the item sales report (feature 122, export).</summary>
        public const string StoreItemSalesTitle = "Virtual Store Item Sales";

        /// <summary>Title of the payment summary report (feature 122, export).</summary>
        public const string StorePaymentSummaryTitle = "Virtual Store Payment Summary";

        /// <summary>Column header of the receipt number.</summary>
        public const string ReceiptHeader = "Receipt";

        /// <summary>Column header of the customer (the member or the walk-in name).</summary>
        public const string CustomerHeader = "Customer";

        /// <summary>Column header of the subtotal of a sale.</summary>
        public const string SubtotalHeader = "Subtotal";

        /// <summary>Column header of the discount of a sale.</summary>
        public const string DiscountHeader = "Discount";

        /// <summary>Column header of the tax of a sale.</summary>
        public const string TaxHeader = "Tax";

        /// <summary>Column header of the total of a sale.</summary>
        public const string TotalHeader = "Total";

        /// <summary>Column header of the amount paid for a sale.</summary>
        public const string PaidHeader = "Paid";

        /// <summary>Label of the sale status filter.</summary>
        public const string SaleStatusFilterHeader = "Sale Status";

        /// <summary>Label of the payment method filter and the column header of a method.</summary>
        public const string PaymentMethodHeader = "Payment Method";

        /// <summary>Column header of the return number.</summary>
        public const string ReturnNumberHeader = "Return";

        /// <summary>Column header of the refund amount.</summary>
        public const string RefundHeader = "Refund";

        /// <summary>Column header of the refund method.</summary>
        public const string RefundMethodHeader = "Refund Method";

        /// <summary>Label of the date range line of the sales and the reports.</summary>
        public const string SalesDateRangeHeader = "Date";

        /// <summary>Column header of the number of sales.</summary>
        public const string SalesCountHeader = "Sales";

        /// <summary>Column header of the value of the returns of a day.</summary>
        public const string ReturnsHeader = "Returns";

        /// <summary>Column header of the net sales of a day.</summary>
        public const string NetSalesHeader = "Net Sales";

        /// <summary>Column header of the quantity sold.</summary>
        public const string QuantitySoldHeader = "Quantity Sold";

        /// <summary>Column header of the quantity returned.</summary>
        public const string QuantityReturnedHeader = "Quantity Returned";

        /// <summary>Column header of the net quantity.</summary>
        public const string NetQuantityHeader = "Net Quantity";

        /// <summary>Column header of the gross amount sold.</summary>
        public const string GrossAmountHeader = "Gross Amount";

        /// <summary>Column header of the amount refunded.</summary>
        public const string RefundedAmountHeader = "Refunded Amount";

        /// <summary>Column header of the net amount.</summary>
        public const string NetAmountHeader = "Net Amount";

        /// <summary>Column header of the number of payments of a method.</summary>
        public const string PaymentsCountHeader = "Payments";

        /// <summary>Column header of the amount received.</summary>
        public const string ReceivedHeader = "Received";

        /// <summary>Column header of the refunds paid.</summary>
        public const string RefundsHeader = "Refunds";

        /// <summary>Column header of the net of a method.</summary>
        public const string NetHeader = "Net";

        /// <summary>
        /// The word of a payment or refund method (1 Cash, 2 Card, 3 Check, 4 Other).
        /// </summary>
        /// <param name="method">The method.</param>
        /// <returns>The word, or null for an unknown value.</returns>
        public static string? PaymentMethodText(byte method)
        {
            return method switch
            {
                StoreLimits.PaymentMethodCash => "Cash",
                StoreLimits.PaymentMethodCard => "Card",
                StoreLimits.PaymentMethodCheck => "Check",
                StoreLimits.PaymentMethodOther => "Other",
                _ => null
            };
        }

        /// <summary>
        /// The word of a sale status (1 Completed, 2 Partially Returned, 3 Fully Returned).
        /// </summary>
        /// <param name="status">The sale status.</param>
        /// <returns>The word, or null for an unknown value.</returns>
        public static string? SaleStatusText(byte status)
        {
            return status switch
            {
                StoreLimits.SaleStatusCompleted => "Completed",
                StoreLimits.SaleStatusPartiallyReturned => "Partially Returned",
                StoreLimits.SaleStatusFullyReturned => "Fully Returned",
                _ => null
            };
        }

        /// <summary>Title of the order queue (feature 123, export).</summary>
        public const string StoreOrdersTitle = "Virtual Store Orders";

        /// <summary>Column header of the order number.</summary>
        public const string OrderNumberHeader = "Order";

        /// <summary>Column header of the member who placed an order.</summary>
        public const string OrderMemberHeader = "Member";

        /// <summary>Column header and filter label of the status of an order.</summary>
        public const string OrderStatusHeader = "Order Status";

        /// <summary>Column header of the number of units of an order.</summary>
        public const string OrderUnitsHeader = "Units";

        /// <summary>Column header of the day an order was placed.</summary>
        public const string OrderPlacedHeader = "Placed On";

        /// <summary>Column header of the end of the hold of an order.</summary>
        public const string OrderHoldEndsHeader = "Hold Ends";

        /// <summary>Title of the online payments export.</summary>
        public const string StorePaymentsTitle = "Virtual Store Online Payments";

        /// <summary>Column header of the payment number.</summary>
        public const string PaymentNumberHeader = "Payment";

        /// <summary>Column header of the day a payment was started.</summary>
        public const string PaymentStartedHeader = "Started On";

        /// <summary>Column header of the day a payment was received.</summary>
        public const string PaymentPaidHeader = "Paid On";

        /// <summary>Label of the filter of the orders that expire soon.</summary>
        public const string OrderExpiringHeader = "Expiring Within (Hours)";

        /// <summary>
        /// The word of an order status (1 New, 2 Confirmed, 3 Packed, 4 Ready For Pickup, 5 Completed, 6 Cancelled).
        /// </summary>
        /// <param name="status">The order status.</param>
        /// <returns>The word, or null for an unknown value.</returns>
        public static string? OrderStatusText(byte status)
        {
            return status switch
            {
                StoreLimits.OrderStatusNew => "New",
                StoreLimits.OrderStatusConfirmed => "Confirmed",
                StoreLimits.OrderStatusPacked => "Packed",
                StoreLimits.OrderStatusReady => "Ready For Pickup",
                StoreLimits.OrderStatusCompleted => "Completed",
                StoreLimits.OrderStatusCancelled => "Cancelled",
                StoreLimits.OrderStatusShipped => "Shipped",
                StoreLimits.OrderStatusOutForDelivery => "Out For Delivery",
                StoreLimits.OrderStatusDelivered => "Delivered",
                StoreLimits.OrderStatusDeliveryFailed => "Delivery Failed",
                StoreLimits.OrderStatusReturnedToParish => "Returned To Parish",
                _ => null
            };
        }

        /// <summary>Column header of the day of a stock movement.</summary>
        public const string MovementDateHeader = "Date";

        /// <summary>Column header of the type of a stock movement.</summary>
        public const string MovementTypeHeader = "Type";

        /// <summary>Column header of the signed change of a stock movement.</summary>
        public const string QuantityChangeHeader = "Change";

        /// <summary>Column header of the stock before a movement.</summary>
        public const string QuantityBeforeHeader = "Before";

        /// <summary>Column header of the stock after a movement.</summary>
        public const string QuantityAfterHeader = "After";

        /// <summary>Column header of the reference of a movement.</summary>
        public const string ReferenceHeader = "Reference";

        /// <summary>Column header of the reason of a movement.</summary>
        public const string ReasonHeader = "Reason";

        /// <summary>Column header of the user who recorded a movement.</summary>
        public const string RecordedByHeader = "Recorded By";

        /// <summary>Column header of the low stock level.</summary>
        public const string LowStockLevelHeader = "Low Stock Level";

        /// <summary>Label of the movement type filter line.</summary>
        public const string MovementTypeFilterHeader = "Movement Type";

        /// <summary>Label of the date range line of the stock history.</summary>
        public const string MovementDateRangeHeader = "Date";

        /// <summary>
        /// The word of a movement type (1 Opening Stock, 2 Stock In, 3 Stock Out, 4 Adjustment, 5 Reversal).
        /// </summary>
        /// <param name="movementType">The movement type.</param>
        /// <returns>The word, or null for an unknown value.</returns>
        public static string? MovementTypeText(byte movementType)
        {
            return movementType switch
            {
                StoreLimits.MovementOpening => "Opening Stock",
                StoreLimits.MovementStockIn => "Stock In",
                StoreLimits.MovementStockOut => "Stock Out",
                StoreLimits.MovementAdjustment => "Adjustment",
                StoreLimits.MovementReversal => "Reversal",
                StoreLimits.MovementSale => "Sale",
                StoreLimits.MovementReturn => "Return",
                _ => null
            };
        }

        /// <summary>Column header of the item name.</summary>
        public const string ItemNameHeader = "Item Name";

        /// <summary>Column header of the item code.</summary>
        public const string ItemCodeHeader = "Code";

        /// <summary>Column header of the category.</summary>
        public const string CategoryHeader = "Category";

        /// <summary>Column header of the quantity available.</summary>
        public const string QuantityHeader = "Quantity Available";

        /// <summary>Column header of the physical stock (the stock balance and the low stock list).</summary>
        public const string PhysicalStockHeader = "Physical Stock";

        /// <summary>Column header of the quantity reserved by open orders (the stock balance and the low stock list).</summary>
        public const string ReservedHeader = "Reserved";

        /// <summary>Column header of the quantity available to sell or order, the physical stock less the reserved quantity (the stock balance and the low stock list).</summary>
        public const string AvailableHeader = "Available";

        /// <summary>Column header of the unit.</summary>
        public const string UnitHeader = "Unit";

        /// <summary>Column header of the availability.</summary>
        public const string AvailabilityHeader = "Availability";

        /// <summary>Column header of the publish status.</summary>
        public const string PublishStatusHeader = "Publish Status";

        /// <summary>Column header of the Featured flag.</summary>
        public const string FeaturedHeader = "Featured";

        /// <summary>Column header of the price.</summary>
        public const string PriceHeader = "Price";

        /// <summary>Column header of the last update of the quantity.</summary>
        public const string LastUpdatedHeader = "Last Updated";

        /// <summary>The word of a Yes value.</summary>
        public const string YesText = "Yes";

        /// <summary>The word of a No value.</summary>
        public const string NoText = "No";

        /// <summary>
        /// The word of an availability value (1 Available, 2 Low Stock, 3 Out Of Stock).
        /// </summary>
        /// <param name="availabilityId">The availability.</param>
        /// <returns>The word, or null for an unknown value.</returns>
        public static string? AvailabilityText(byte availabilityId)
        {
            return availabilityId switch
            {
                StoreLimits.AvailabilityAvailable => "Available",
                StoreLimits.AvailabilityLowStock => "Low Stock",
                StoreLimits.AvailabilityOutOfStock => "Out Of Stock",
                _ => null
            };
        }

        /// <summary>
        /// The word of a publish status value (1 Draft, 2 Published, 3 Unpublished, 4 Archived).
        /// </summary>
        /// <param name="publishStatus">The publish status.</param>
        /// <returns>The word, or null for an unknown value.</returns>
        public static string? PublishStatusText(byte publishStatus)
        {
            return publishStatus switch
            {
                StoreLimits.PublishStatusDraft => "Draft",
                StoreLimits.PublishStatusPublished => "Published",
                StoreLimits.PublishStatusUnpublished => "Unpublished",
                StoreLimits.PublishStatusArchived => "Archived",
                _ => null
            };
        }

        /// <summary>The column header of the time a form was submitted (the form submissions export, phase DC3).</summary>
        public const string SubmittedAtHeader = "Submitted At";

        /// <summary>The column header of the user who submitted a form.</summary>
        public const string SubmittedByHeader = "Submitted By";

        /// <summary>The column header of a family code.</summary>
        public const string FamilyCodeHeader = "Family Code";

        /// <summary>The sheet name of the form submissions export.</summary>
        public const string FormSubmissionsSheet = "Submissions";

        /// <summary>The title of the form submissions export: {0} the form title.</summary>
        public static readonly System.Text.CompositeFormat FormSubmissionsTitle = System.Text.CompositeFormat.Parse("{0} - Submissions");

        /// <summary>
        /// The word of a form submission status value (1 New, 2 Reviewed).
        /// </summary>
        /// <param name="status">The status.</param>
        /// <returns>The word, or null for an unknown value.</returns>
        public static string? FormSubmissionStatusText(byte status)
        {
            return status switch
            {
                DocumentFormLimits.StatusNew => "New",
                DocumentFormLimits.StatusReviewed => "Reviewed",
                _ => null
            };
        }
    }
}
