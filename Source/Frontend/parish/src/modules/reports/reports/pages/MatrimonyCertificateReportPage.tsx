import { REPORT_PATHS, REPORT_VIEWER } from '../utils/reportUtils'
import { CertificateView } from './partials/CertificateView'

/**
 * The Holy Matrimony Certificate of one entry (`/matrimony-report-certificate`, the entry id in `location.state`), opened by the certificate icon of a
 * Matrimony Report row: the `MatrimonyCertificate` report of the Report API in the DevExpress viewer (`partials/CertificateView`).
 */
export default function MatrimonyCertificateReportPage() {
  //#region Render
  return (
    <CertificateView
      pageTitle="Holy Matrimony Certificate"
      reportName={REPORT_VIEWER.matrimonyCertificate}
      backTo={REPORT_PATHS.matrimonies}
      backButtonId="btnBackToMatrimonyReport"
      cardId="cardMatrimonyCertificate"
    />
  )
  //#endregion
}
