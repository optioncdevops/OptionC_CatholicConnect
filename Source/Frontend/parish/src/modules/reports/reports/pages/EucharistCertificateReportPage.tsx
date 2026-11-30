import { REPORT_PATHS, REPORT_VIEWER } from '../utils/reportUtils'
import { CertificateView } from './partials/CertificateView'

/**
 * The First Holy Communion Certificate of one entry (`/eucharist-report-certificate`, the entry id in `location.state`), opened by the certificate icon of a
 * Holy Eucharist Report row: the `EucharistCertificate` report of the Report API in the DevExpress viewer (`partials/CertificateView`).
 */
export default function EucharistCertificateReportPage() {
  //#region Render
  return (
    <CertificateView
      pageTitle="First Holy Communion Certificate"
      reportName={REPORT_VIEWER.eucharistCertificate}
      backTo={REPORT_PATHS.eucharists}
      backButtonId="btnBackToEucharistReport"
      cardId="cardEucharistCertificate"
    />
  )
  //#endregion
}
