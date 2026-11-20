import { FileSpreadsheet, Printer } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { notify } from '@app/components/feedback'
import { Row } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { useReportExport } from '../../hooks/useReports'
import type { ReportPrintState, ReportRequest } from '../../types/Report.types'
import { REPORT_PATHS, exportFileName } from '../../utils/reportUtils'

export interface ReportActionsProps {
  /** The report with the applied filters, search and sort. */
  request: ReportRequest
  pageTitle: string
  /** The page the print page goes back to. */
  backTo: string
  /** True while there is nothing to print or export. */
  disabled: boolean
}

/**
 * The Print and Export To Excel buttons of a report (decision P74): Print opens the print page with the report in `location.state` (every row, at most
 * 2,000); Export saves the `.xlsx` the API writes (at most 20,000 rows). A refusal shows the API's message in a toast titled with the page.
 */
export function ReportActions({ request, pageTitle, backTo, disabled }: ReportActionsProps) {
  //#region Hooks
  const navigate = useNavigate()
  const exportReport = useReportExport()
  //#endregion

  //#region Handlers
  const print = () => {
    const state: ReportPrintState = { request, backTo }
    void navigate(REPORT_PATHS.print, { state })
  }

  const download = () => {
    exportReport.mutate(request, { onSuccess: (file) => { saveFile(file, exportFileName(request)) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Render
  return (
    <Row wrap>
      <Button id="btnPrintReport" variant="outline" size="sm" startIcon={<Icon as={Printer} />} disabled={disabled} onClick={print}>Print</Button>
      <Button id="btnExportReport" variant="outline" size="sm" startIcon={<Icon as={FileSpreadsheet} />} disabled={disabled} loading={exportReport.isPending} onClick={download}>Export To Excel</Button>
    </Row>
  )
  //#endregion
}
