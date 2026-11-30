import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrintableTable } from '@app/components/ui'
import { toImageDataUrl } from '@app/utilities/imageData'
import { intToText } from '@app/utilities/valueConvert'
import { useCustomReportPrint } from '../hooks/useCustomReports'
import { CUSTOM_REPORT_PATHS, customReportIdFromState, customReportLetterhead, customReportPrintColumns, customReportPrintedLine } from '../utils/customReportUtils'

const PAGE_TITLE = 'Print Report'

/**
 * The print page of a custom report (`/custom-report-print`, the id in `location.state`; decision P74): the API answers every row (at most 2,000) with the
 * parish letterhead, the report name, the type and description lines; the browser prints the sheet. More rows show the API's message; nothing is stored.
 */
export default function CustomReportPrintPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = customReportIdFromState(location.state)
  const print = useCustomReportPrint(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={CUSTOM_REPORT_PATHS.list} replace />
  if (print.isLoading) return <PageSpinner />

  const back = <Button id="btnBackToCustomReport" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(CUSTOM_REPORT_PATHS.view, { state: { id } }) }}>Back</Button>
  if (print.error || !print.data)
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(print.error)}</Alert>
      </Stack>
    )

  const data = print.data
  return (
    <PrintableTable
      id="docCustomReport"
      printButtonId="btnPrintCustomReport"
      actions={back}
      title={data.title}
      letterhead={customReportLetterhead(data.header)}
      logoSrc={toImageDataUrl(data.header.logo, data.header.logoContentType)}
      logoAlt={data.header.parishName}
      subtitle={data.filterLines}
      columns={customReportPrintColumns(data.columns)}
      rows={data.rows}
      getRowKey={(row) => intToText(row.id)}
      footer={customReportPrintedLine(data)}
    />
  )
  //#endregion
}
