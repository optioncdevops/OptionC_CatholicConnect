import { lazy, Suspense, useState } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Alert, Button, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { PageHeader, Stack } from '@app/components/layout'
import { certificateTicketFromState, toCertificateTicketReportUrl } from '../utils/reportUtils'

const ReportViewer = lazy(() => import('./partials/ReportViewer'))

const PAGE_TITLE = 'Certificate'

/**
 * The one-time view of an approved certificate (`/certificate-view`, phase 16 step C, decision F9), opened from View Certificate of the member's Certificate
 * Requests page with the kind, the single-use ticket and the issuing parish's layout in `location.state`. The Report API claims the ticket on the first data
 * read, renders the certificate of the issuing parish, and refuses a used or expired ticket with its message in the viewer; the member prints or downloads it
 * from the viewer's toolbar. The URL is built once, so a re-render never asks for a second view. Without a ticket it returns to Certificate Requests.
 */
export default function CertificateTicketViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  //#endregion

  //#region States
  const [view] = useState(() => certificateTicketFromState(location.state))
  //#endregion

  //#region Render
  if (view === undefined) return <Navigate to="/certificate-requests" replace />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackToCertificateRequests" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(view.backTo, { replace: true }) }}>Back</Button>}
      />
      <Alert tone="warning" title={PAGE_TITLE}>This certificate can be viewed only once. Print or download it now from the viewer&apos;s toolbar.</Alert>
      <PrimaryCard id="cardCertificateTicketView">
        <Suspense fallback={<Skeleton height="lg" />}>
          <ReportViewer reportUrl={toCertificateTicketReportUrl(view)} />
        </Suspense>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
