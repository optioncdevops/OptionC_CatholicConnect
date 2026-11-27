import DxReportViewer, { RequestOptions } from 'devexpress-reporting-react/dx-report-viewer'
import { fetchSetup } from '@devexpress/analytics-core/analytics-utils'
import 'devextreme/dist/css/dx.light.css'
import '@devexpress/analytics-core/dist/css/dx-analytics.common.css'
import '@devexpress/analytics-core/dist/css/dx-analytics.light.css'
import 'devexpress-reporting/dist/css/dx-webdocumentviewer.css'
import { reportViewerAuthorization, reportViewerHost } from '../../services/dioceseService'

// The viewer sends its own requests (fetch, not httpClient): each one carries the bearer token of the signed-in user, read when it is sent.
fetchSetup.fetchSettings = {
  beforeSend: (settings: RequestInit) => {
    const authorization = reportViewerAuthorization()
    if (authorization) settings.headers = { ...(settings.headers as Record<string, string> | undefined), Authorization: authorization }
  },
}

/** The props of the viewer: the report URL (`DioceseList?search=...`) and its height. */
export interface DioceseReportViewerProps {
  reportUrl: string
  height?: string
}

/**
 * The DevExpress Web Document Viewer (26.1.6, the version of the server packages) showing a report of the Report API: preview, print and export
 * from its own toolbar. Heavy (DevExtreme), so the Diocese Report page loads this file lazily. The styles are DevExpress's own.
 */
export default function DioceseReportViewer({ reportUrl, height = '75vh' }: DioceseReportViewerProps) {
  //#region Render
  return (
    <DxReportViewer reportUrl={reportUrl} height={height} width="100%">
      <RequestOptions host={reportViewerHost()} invokeAction="DXXRDV" />
    </DxReportViewer>
  )
  //#endregion
}
