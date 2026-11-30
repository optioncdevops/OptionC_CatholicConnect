import { lazy, Suspense } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { PageHeader, Stack } from '@app/components/layout'
import { Button, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { useSelectedCertificateTemplates } from '../../hooks/useReports'
import { certificateIdFromState, certificateTemplateCode, toCertificateReportUrl, type CertificateReportName } from '../../utils/reportUtils'

const ReportViewer = lazy(() => import('./ReportViewer'))

/** The props of a certificate page: its title, the Report API report, the report page it returns to, and the ids of its back button and card. */
export interface CertificateViewProps {
  pageTitle: string
  reportName: CertificateReportName
  backTo: string
  backButtonId: string
  cardId: string
}

/**
 * The page of one sacrament certificate (Baptism, First Holy Communion, Confirmation, Holy Matrimony), opened by the certificate icon of a report row
 * with the entry id in `location.state`: the certificate report of the Report API (DevExpress) in the template the parish chose on Report Settings, in the
 * DevExpress viewer, which previews, prints and exports it to PDF. While the template is read the card shows a skeleton; when it cannot be read the
 * Report API's standard layout opens. Without an id it returns to the report page. The Report API reads the entry with the scope of the token's parish,
 * checks the role's right and shows its own message in the viewer when it refuses.
 */
export function CertificateView({ pageTitle, reportName, backTo, backButtonId, cardId }: CertificateViewProps) {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const templates = useSelectedCertificateTemplates()
  const id = certificateIdFromState(location.state)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={backTo} replace />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={pageTitle}
        actions={<Button id={backButtonId} variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(backTo) }}>Back</Button>}
      />
      <PrimaryCard id={cardId}>
        {templates.isLoading ? <Skeleton height="lg" /> : (
          <Suspense fallback={<Skeleton height="lg" />}>
            <ReportViewer reportUrl={toCertificateReportUrl(reportName, id, certificateTemplateCode(templates.data, reportName))} />
          </Suspense>
        )}
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
