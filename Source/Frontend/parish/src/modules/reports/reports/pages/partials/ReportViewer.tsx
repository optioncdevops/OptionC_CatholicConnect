import DxReportViewer, { RequestOptions } from 'devexpress-reporting-react/dx-report-viewer'
import { fetchSetup } from '@devexpress/analytics-core/analytics-utils'
import 'devextreme/dist/css/dx.light.css'
import '@devexpress/analytics-core/dist/css/dx-analytics.common.css'
import '@devexpress/analytics-core/dist/css/dx-analytics.light.css'
import 'devexpress-reporting/dist/css/dx-webdocumentviewer.css'
import { reportViewerAuthorization, reportViewerHost } from '../../services/reportService'

// The viewer sends its own requests (fetch, not httpClient): each one carries the bearer token of the signed-in user, read when it is sent.
fetchSetup.fetchSettings = {
  beforeSend: (settings: RequestInit) => {
    const authorization = reportViewerAuthorization()
    if (authorization) settings.headers = { ...(settings.headers as Record<string, string> | undefined), Authorization: authorization }
  },
}

/** The props of the viewer: the report URL (`BaptismCertificate?id=7`) and its height. */
export interface ReportViewerProps {
  reportUrl: string
  height?: string
}

/**
 * The DevExpress Web Document Viewer (26.1.6, the version of the server packages) showing a report of the Report API: preview, print and export
 * (PDF) from its own toolbar. Heavy (DevExtreme), so the page loads this file lazily. The styles are DevExpress's own. A refusal of the API
 * (no right, no such entry) is shown in the viewer as the API's own message (F-11).
 */
export default function ReportViewer({ reportUrl, height = '80vh' }: ReportViewerProps) {
  //#region Render
  return (
    <DxReportViewer reportUrl={reportUrl} height={height} width="100%">
      <RequestOptions host={reportViewerHost()} invokeAction="DXXRDV" />
    </DxReportViewer>
  )
  //#endregion
}
