import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useReportPrint } from '../hooks/useReports'
import { REPORT_PATHS, reportPrintStateFrom } from '../utils/reportUtils'
import { ReportPrintSheet } from './partials/ReportPrintSheet'

const PAGE_TITLE = 'Print Report'

/**
 * The print page of the reports (`/report-print`, the report and its filters in `location.state`; decision P74, the legacy `table-print` read the rows from
 * `localStorage` on a public route): the API answers every row (at most 2,000) with the parish letterhead and the browser prints the sheet. More rows show the
 * API's message ("Too Many Rows To Print. Narrow The Filters Or Export To Excel."); nothing is stored.
 */
export default function ReportPrintPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const printState = reportPrintStateFrom(location.state)
  const report = useReportPrint(printState?.request)
  //#endregion

  //#region Render
  if (!printState) return <Navigate to={REPORT_PATHS.birthdays} replace />
  if (report.isLoading) return <PageSpinner />

  const back = <Button id="btnBackToReport" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(printState.backTo) }}>Back</Button>
  if (report.error || !report.data)
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(report.error)}</Alert>
      </Stack>
    )

  return <ReportPrintSheet data={report.data} actions={back} />
  //#endregion
}
