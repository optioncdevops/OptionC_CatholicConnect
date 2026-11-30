import { REPORT_PATHS, REPORT_VIEWER } from '../utils/reportUtils'
import { CertificateView } from './partials/CertificateView'

/**
 * The Confirmation Certificate of one entry (`/confirmation-report-certificate`, the entry id in `location.state`), opened by the certificate icon of a
 * Confirmation Report row: the `ConfirmationCertificate` report of the Report API in the DevExpress viewer (`partials/CertificateView`).
 */
export default function ConfirmationCertificateReportPage() {
  //#region Render
  return (
    <CertificateView
      pageTitle="Confirmation Certificate"
      reportName={REPORT_VIEWER.confirmationCertificate}
      backTo={REPORT_PATHS.confirmations}
      backButtonId="btnBackToConfirmationReport"
      cardId="cardConfirmationCertificate"
    />
  )
  //#endregion
}
