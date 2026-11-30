import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import logoIcon from '@assets/brand/logo-icon.png'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useReportDocument } from '../hooks/useReports'
import type { ReportPreviewState } from '../types/Reports.types'
import { REPORT_PATHS, REPORTS } from '../utils/reportsUtils'

const PAGE_TITLE = 'Report Preview'

/**
 * The PDF preview of a document report (a released evaluation, a transcript, an internship evaluation): the seminary's letterhead, the values, the tables
 * and the signature lines, laid out for paper; Print uses the browser (Save As PDF). The footer says when it was released to the sponsor.
 */
export default function ReportPreviewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const state = useLocation().state as ReportPreviewState | null
  const { data, isLoading, error } = useReportDocument(state?.report, state?.id)
  //#endregion

  //#region Render
  if (!state) return <Navigate to={REPORT_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const label = REPORTS.find((item) => item.key === state.report)?.label ?? PAGE_TITLE
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={label} breadcrumbs={[{ label: 'Reports', to: REPORT_PATHS.list }, { label: PAGE_TITLE }]} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {data ? (
        <PrintableDocument
          id="docReportPreview"
          title={data.title}
          letterhead={data.letterhead}
          logoSrc={logoIcon}
          logoAlt="Seminary Logo"
          intro={data.intro}
          fields={data.fields.map((field) => ({ label: field.label, value: field.date ? formatDate(field.value) || '-' : field.value, wide: field.wide }))}
          tables={data.tables.map((table, index) => ({ id: `tblReportPreview${String(index)}`, title: table.title, headers: table.headers, rows: table.rows, emptyText: 'Nothing recorded.' }))}
          signatures={data.signatures}
          issued={data.releasedOn ? `Confidential - Released To ${data.releasedTo ?? 'The Sponsor'} On ${formatDate(data.releasedOn)}` : 'Confidential - Not Yet Released To The Sponsor'}
          printButtonId="btnPrintReport"
          actions={<Button id="btnBackToReports" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(REPORT_PATHS.list) }}>Back</Button>}
        />
      ) : null}
    </Stack>
  )
  //#endregion
}
