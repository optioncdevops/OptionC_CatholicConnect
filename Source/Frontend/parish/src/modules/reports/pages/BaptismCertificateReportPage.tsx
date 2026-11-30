import { REPORT_PATHS, REPORT_VIEWER } from '../utils/reportUtils'
import { CertificateView } from './partials/CertificateView'

/**
 * The Baptism Certificate of one entry (`/baptism-report-certificate`, the entry id in `location.state`), opened by the certificate icon of a Baptism Report
 * row: the `BaptismCertificate` report of the Report API in the DevExpress viewer (`partials/CertificateView`).
 */
export default function BaptismCertificateReportPage() {
  //#region Render
  return (
    <CertificateView
      pageTitle="Baptism Certificate"
      reportName={REPORT_VIEWER.baptismCertificate}
      backTo={REPORT_PATHS.baptisms}
      backButtonId="btnBackToBaptismReport"
      cardId="cardBaptismCertificate"
    />
  )
  //#endregion
}
