import { lazy, Suspense } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { PageHeader, Stack } from '@app/components/layout'
import { Button, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { REPORT_PATHS, certificateIdFromState, toBaptismCertificateReportUrl } from '../utils/reportUtils'

const ReportViewer = lazy(() => import('./partials/ReportViewer'))

const PAGE_TITLE = 'Baptism Certificate'

/**
 * The Baptism Certificate of one entry (`/baptism-report-certificate`, the entry id in `location.state`), opened by the certificate icon of a Baptism Report
 * row: the `BaptismCertificate` report of the Report API (DevExpress) in the DevExpress viewer, which previews, prints and exports it to PDF. The Report API
 * reads the entry with the scope of the token's parish, checks the role's right and shows its own message in the viewer when it refuses.
 */
export default function BaptismCertificateReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = certificateIdFromState(location.state)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={REPORT_PATHS.baptisms} replace />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackToBaptismReport" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(REPORT_PATHS.baptisms) }}>Back</Button>}
      />
      <PrimaryCard id="cardBaptismCertificate">
        <Suspense fallback={<Skeleton height="lg" />}>
          <ReportViewer reportUrl={toBaptismCertificateReportUrl(id)} />
        </Suspense>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
