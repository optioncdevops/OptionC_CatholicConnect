import DxReportViewer, { RequestOptions } from 'devexpress-reporting-react/dx-report-viewer'
import { fetchSetup } from '@devexpress/analytics-core/analytics-utils'
import 'devextreme/dist/css/dx.light.css'
import '@devexpress/analytics-core/dist/css/dx-analytics.common.css'
import '@devexpress/analytics-core/dist/css/dx-analytics.light.css'
import 'devexpress-reporting/dist/css/dx-webdocumentviewer.css'
import { apiServiceRoot } from '@app/config/apiRoutes'
import { env } from '@app/config/env'
import { useSession } from '@app/stores/sessionStore'
import type { ReportParameters } from './ReportViewer'

/** The endpoint of the Report API that the DevExpress viewer calls (its `WebDocumentViewerController`). */
const VIEWER_ACTION = 'DXXRDV'

/** The Report API behind the gateway (`{VITE_API_BASE_URL}/report/`); the viewer adds `DXXRDV` itself. */
const reportHost = (): string => `${env.apiBaseUrl.replace(/\/+$/, '')}${apiServiceRoot('report')}`

/** The report URL the viewer asks for: `{report}?{name}={value}&...`, empty and blank values left out (the Report API reads them as "all"). */
const toReportUrl = (report: string, parameters: ReportParameters): string => {
  const query = new URLSearchParams()
  for (const [name, value] of Object.entries(parameters)) {
    const text = value?.trim()
    if (text) query.set(name, text)
  }
  const queryText = query.toString()
  return queryText ? `${report}?${queryText}` : report
}

// The viewer sends its own requests (fetch, not httpClient): each one carries the bearer token of the signed-in user, read when it is sent.
fetchSetup.fetchSettings = {
  beforeSend: (settings: RequestInit) => {
    const { token } = useSession.getState()
    if (token) settings.headers = { ...(settings.headers as Record<string, string> | undefined), Authorization: `Bearer ${token}` }
  },
}

/** The props of the DevExpress part: the report name, its parameters and the height. */
export interface ReportDocumentViewerProps {
  report: string
  parameters: ReportParameters
  height: string
}

/**
 * The heavy half of `ReportViewer`: the DevExpress Web Document Viewer (26.1.6, the version of the server packages) with its styles, the Report API
 * address and the token. Loaded lazily by `ReportViewer` only; never import it from a page.
 */
export default function ReportDocumentViewer({ report, parameters, height }: ReportDocumentViewerProps) {
  //#region Render
  return (
    <DxReportViewer reportUrl={toReportUrl(report, parameters)} height={height} width="100%">
      <RequestOptions host={reportHost()} invokeAction={VIEWER_ACTION} />
    </DxReportViewer>
  )
  //#endregion
}
