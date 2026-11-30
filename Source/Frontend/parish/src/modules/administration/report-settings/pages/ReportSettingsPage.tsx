import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCertificateTemplates } from '../hooks/useReportSettings'
import { SACRAMENT_SECTIONS, templatesOf } from '../utils/reportSettingUtils'
import { CertificateTemplateCard } from './partials/CertificateTemplateCard'

const PAGE_TITLE = 'Report Settings'

/**
 * Report Settings (menu "Report Settings" under Administration, feature 127): one card per sacrament with its certificate templates and the one the parish
 * prints. The certificate pages of the Reports menu read the choice and ask the Report API for that layout. A Read Only role sees the choices and no Save.
 */
export default function ReportSettingsPage() {
  //#region Hooks
  const access = useFeatureAccess('/report-settings')
  const templates = useCertificateTemplates()
  //#endregion

  //#region Render
  if (templates.isLoading) return <PageSpinner />
  if (templates.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(templates.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="Choose the layout each sacrament certificate is printed with." />
      {SACRAMENT_SECTIONS.map((section) => (
        <CertificateTemplateCard key={section.key} pageTitle={PAGE_TITLE} section={section} templates={templatesOf(templates.data ?? [], section.sacramentType)} readOnly={!access.canWrite} />
      ))}
    </Stack>
  )
  //#endregion
}
