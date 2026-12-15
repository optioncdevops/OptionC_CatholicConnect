import { lazy, Suspense } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrimaryCard, Skeleton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCertificateTemplates, useRefreshCertificateTemplates } from '../hooks/useReportSettings'
import { designerTemplateIdFromState, REPORT_SETTING_ROUTES, sacramentTitle, toDesignerReportUrl } from '../utils/reportSettingUtils'

const CertificateDesigner = lazy(() => import('./partials/CertificateDesigner'))

const PAGE_TITLE = 'Certificate Designer'

/**
 * The certificate designer of one diocese template (opened from Report Settings with the template id in `location.state`): the DevExpress report designer with the
 * certificate's fields, where text, pictures, lines and shapes are placed and formatted and the person's fields are dropped in; Save stores the layout through the
 * Report API. Only a Read/Write role on Report Settings and only a template of the diocese: otherwise, and without an id, it returns to Report Settings.
 */
export default function CertificateDesignerPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess(REPORT_SETTING_ROUTES.page)
  const templates = useCertificateTemplates()
  const refresh = useRefreshCertificateTemplates()
  const id = designerTemplateIdFromState(location.state)
  //#endregion

  //#region Render
  if (id === undefined || !access.canWrite) return <Navigate to={REPORT_SETTING_ROUTES.page} replace />
  if (templates.isLoading) return <PageSpinner />
  if (templates.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(templates.error)}</Alert>

  const template = templates.data?.find((item) => item.id === id && item.isCustom)
  if (!template) return <Navigate to={REPORT_SETTING_ROUTES.page} replace />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description={`${template.name} - ${sacramentTitle(template.sacramentType)}`}
        actions={<Button id="btnBackToReportSettings" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(REPORT_SETTING_ROUTES.page) }}>Back</Button>}
      />
      <PrimaryCard id="cardCertificateDesigner">
        <Suspense fallback={<Skeleton height="lg" />}>
          <CertificateDesigner reportUrl={toDesignerReportUrl(template)} onSaved={() => { void refresh() }} />
        </Suspense>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
