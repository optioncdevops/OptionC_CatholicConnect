namespace CatholicConnect.Report.Application.Services.Engine
{
    /// <summary>
    /// Builds a list report in code: the title and a "Printed By" line on the first page, a header row repeated on every page, one detail row per data
    /// row and "Page x Of y" in the footer, on A4 paper. Used by report definitions whose layout is a plain table, so they need no designer file.
    /// </summary>
    public static class TabularReportBuilder
    {
        /// <summary>
        /// Builds a tabular report bound to the rows.
        /// </summary>
        /// <param name="layout">Title, columns and orientation.</param>
        /// <param name="context">The request; its PrintedBy and PrintedAtUtc are printed under the title.</param>
        /// <param name="rows">The rows (a list of the row class); each column shows the property its FieldName names.</param>
        /// <returns>The report; the caller disposes it.</returns>
        public static XtraReport Build(TabularReportLayout layout, ReportRequestContext context, IEnumerable rows)
        {
            ArgumentNullException.ThrowIfNull(layout);
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(rows);

            var report = new XtraReport
            {
                PaperKind = DXPaperKind.A4,
                Landscape = layout.Landscape,
                Margins = new DXMargins(ReportLayout.PageMargin, ReportLayout.PageMargin, ReportLayout.PageMargin, ReportLayout.PageMargin),
                DisplayName = layout.Title,
                DataSource = rows
            };
            float pageWidth = report.PageWidth - report.Margins.Left - report.Margins.Right;
            float totalWeight = Math.Max(layout.Columns.Sum(column => column.Width), 1f);

            var reportHeader = new ReportHeaderBand { HeightF = ReportLayout.ReportHeaderHeight };
            reportHeader.Controls.Add(new XRLabel { Text = layout.Title, BoundsF = new RectangleF(0f, 0f, pageWidth, ReportLayout.TitleHeight), Font = new DXFont(ReportLayout.FontName, ReportLayout.TitleFontSize, DXFontStyle.Bold) });
            reportHeader.Controls.Add(new XRLabel { Text = string.Format(CultureInfo.InvariantCulture, ReportMessages.PrintedBy, context.PrintedBy, ConversionHelper.FormatDateTime(context.PrintedAtUtc)), BoundsF = new RectangleF(0f, ReportLayout.PrintedByTop, pageWidth, ReportLayout.SmallLineHeight), Font = new DXFont(ReportLayout.FontName, ReportLayout.SmallFontSize) });

            var headerRow = new XRTableRow();
            var detailRow = new XRTableRow();
            foreach (var column in layout.Columns)
            {
                headerRow.Cells.Add(new XRTableCell { Text = column.Caption, Weight = column.Width / totalWeight, Font = new DXFont(ReportLayout.FontName, ReportLayout.TableFontSize, DXFontStyle.Bold), BackColor = Color.Gainsboro, Padding = new PaddingInfo(ReportLayout.CellPaddingHorizontal, ReportLayout.CellPaddingHorizontal, ReportLayout.CellPaddingVertical, ReportLayout.CellPaddingVertical) });
                var cell = new XRTableCell { Weight = column.Width / totalWeight, Font = new DXFont(ReportLayout.FontName, ReportLayout.TableFontSize), TextFormatString = column.TextFormat, Padding = new PaddingInfo(ReportLayout.CellPaddingHorizontal, ReportLayout.CellPaddingHorizontal, ReportLayout.CellPaddingVertical, ReportLayout.CellPaddingVertical) };
                cell.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", "[" + column.FieldName + "]"));
                detailRow.Cells.Add(cell);
            }

            var headerTable = new XRTable { BoundsF = new RectangleF(0f, 0f, pageWidth, ReportLayout.HeaderRowHeight), Borders = BorderSide.All };
            headerTable.Rows.Add(headerRow);
            var detailTable = new XRTable { BoundsF = new RectangleF(0f, 0f, pageWidth, ReportLayout.RowHeight), Borders = BorderSide.Left | BorderSide.Right | BorderSide.Bottom };
            detailTable.Rows.Add(detailRow);

            var pageHeader = new PageHeaderBand { HeightF = ReportLayout.HeaderRowHeight };
            pageHeader.Controls.Add(headerTable);
            var detail = new DetailBand { HeightF = ReportLayout.RowHeight };
            detail.Controls.Add(detailTable);
            var pageFooter = new PageFooterBand { HeightF = ReportLayout.PageFooterHeight };
            pageFooter.Controls.Add(new XRPageInfo { PageInfo = PageInfo.NumberOfTotal, TextFormatString = ReportMessages.PageNumber, BoundsF = new RectangleF(0f, ReportLayout.PageNumberTop, pageWidth, ReportLayout.SmallLineHeight), TextAlignment = TextAlignment.MiddleRight, Font = new DXFont(ReportLayout.FontName, ReportLayout.SmallFontSize) });

            report.Bands.AddRange([reportHeader, pageHeader, detail, pageFooter]);
            return report;
        }
    }
}
