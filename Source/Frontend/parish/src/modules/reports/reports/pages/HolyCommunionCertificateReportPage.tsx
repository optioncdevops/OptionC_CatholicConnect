import { REPORT_PATHS, REPORT_VIEWER } from '../utils/reportUtils'
import { CertificateView } from './partials/CertificateView'

/**
 * The First Holy Communion Certificate of one entry (`/holy-communion-report-certificate`, the entry id in `location.state`), opened by the certificate icon of a
 * Holy Eucharist Report row: the `HolyCommunionCertificate` report of the Report API in the DevExpress viewer (`partials/CertificateView`).
 */
export default function HolyCommunionCertificateReportPage() {
  //#region Render
  return (
    <CertificateView
      pageTitle="First Holy Communion Certificate"
      reportName={REPORT_VIEWER.holyCommunionCertificate}
      backTo={REPORT_PATHS.eucharists}
      backButtonId="btnBackToEucharistReport"
      cardId="cardHolyCommunionCertificate"
    />
  )
  //#endregion
}
