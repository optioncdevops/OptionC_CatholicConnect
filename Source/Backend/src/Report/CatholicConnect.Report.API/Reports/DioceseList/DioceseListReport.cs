namespace CatholicConnect.Report.API.Reports.DioceseList
{
    /// <summary>
    /// The Diocese List report (A4 landscape): the title and the printed-on time, a header row repeated on every page, one row per diocese bound
    /// to DioceseListReportResult by name, the number of dioceses at the end and "Page X Of Y" at the foot of every page. Built in code (there is
    /// no designer file); the storage sends its layout to the viewer and then sets the data (ViewerLayoutStore.AfterGetDataAsync).
    /// </summary>
    internal sealed class DioceseListReport: XtraReport
    {
        /// <summary>
        /// Builds the bands, tables and bindings of the report from DioceseListReportLayout.
        /// </summary>
        public DioceseListReport()
        {
            DisplayName = DioceseListReportLayout.Title;
            Landscape = true;
            PaperKind = DXPaperKind.A4;
            Margins = new DXMargins(DioceseListReportLayout.Margin, DioceseListReportLayout.Margin, DioceseListReportLayout.Margin, DioceseListReportLayout.Margin);
            Font = new DXFont(DioceseListReportLayout.FontName, DioceseListReportLayout.BodyFontSize);

            var title = new XRLabel { Text = DioceseListReportLayout.Title, BoundsF = new RectangleF(0F, 0F, DioceseListReportLayout.PageWidth, DioceseListReportLayout.TitleHeight), Font = new DXFont(DioceseListReportLayout.FontName, DioceseListReportLayout.TitleFontSize, DXFontStyle.Bold) };
            var printedOn = new XRLabel { BoundsF = new RectangleF(0F, DioceseListReportLayout.TitleHeight, DioceseListReportLayout.PageWidth, DioceseListReportLayout.LineHeight), ForeColor = Color.DimGray };
            printedOn.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", DioceseListReportLayout.PrintedOnExpression));
            var reportHeader = new ReportHeaderBand { HeightF = DioceseListReportLayout.TitleHeight + (DioceseListReportLayout.LineHeight * 2) };
            reportHeader.Controls.AddRange([title, printedOn]);

            var headerRow = new XRTableRow { HeightF = DioceseListReportLayout.LineHeight };
            var detailRow = new XRTableRow { HeightF = DioceseListReportLayout.LineHeight };
            foreach (var column in DioceseListReportLayout.Columns)
            {
                headerRow.Cells.Add(new XRTableCell { Text = column.Header, WidthF = column.Width, Font = new DXFont(DioceseListReportLayout.FontName, DioceseListReportLayout.BodyFontSize, DXFontStyle.Bold), Padding = new PaddingInfo(4, 4, 0, 0) });
                var cell = new XRTableCell { WidthF = column.Width, Padding = new PaddingInfo(4, 4, 0, 0) };
                cell.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", column.Expression));
                detailRow.Cells.Add(cell);
            }

            var headerTable = new XRTable { BoundsF = new RectangleF(0F, 0F, DioceseListReportLayout.PageWidth, DioceseListReportLayout.LineHeight), BackColor = Color.Gainsboro, Borders = BorderSide.All, BorderColor = Color.Silver };
            headerTable.BeginInit();
            headerTable.Rows.Add(headerRow);
            headerTable.EndInit();
            var detailTable = new XRTable { BoundsF = new RectangleF(0F, 0F, DioceseListReportLayout.PageWidth, DioceseListReportLayout.LineHeight), Borders = BorderSide.Left | BorderSide.Right | BorderSide.Bottom, BorderColor = Color.Silver };
            detailTable.BeginInit();
            detailTable.Rows.Add(detailRow);
            detailTable.EndInit();
            var pageHeader = new PageHeaderBand { HeightF = DioceseListReportLayout.LineHeight };
            pageHeader.Controls.Add(headerTable);
            var detail = new DetailBand { HeightF = DioceseListReportLayout.LineHeight };
            detail.Controls.Add(detailTable);

            var total = new XRLabel { BoundsF = new RectangleF(0F, DioceseListReportLayout.LineHeight / 2, DioceseListReportLayout.PageWidth, DioceseListReportLayout.LineHeight), Font = new DXFont(DioceseListReportLayout.FontName, DioceseListReportLayout.BodyFontSize, DXFontStyle.Bold) };
            total.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", DioceseListReportLayout.TotalExpression));
            total.Summary = new XRSummary { Running = SummaryRunning.Report };
            var reportFooter = new ReportFooterBand { HeightF = DioceseListReportLayout.LineHeight * 2 };
            reportFooter.Controls.Add(total);

            var pageNumber = new XRPageInfo { BoundsF = new RectangleF(0F, 0F, DioceseListReportLayout.PageWidth, DioceseListReportLayout.LineHeight), PageInfo = PageInfo.NumberOfTotal, TextFormatString = DioceseListReportLayout.PageNumberFormat, TextAlignment = TextAlignment.MiddleRight, ForeColor = Color.DimGray };
            var pageFooter = new PageFooterBand { HeightF = DioceseListReportLayout.LineHeight };
            pageFooter.Controls.Add(pageNumber);

            Bands.AddRange([reportHeader, pageHeader, detail, reportFooter, pageFooter]);
        }
    }
}
