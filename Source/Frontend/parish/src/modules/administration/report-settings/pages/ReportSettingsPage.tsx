import { useCallback, useState } from 'react'
import { Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, TabPanel, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCertificateTemplates } from '../hooks/useReportSettings'
import type { CertificateTemplate, CertificateTemplateCreated, CertificateTemplateDialogMode } from '../types/ReportSetting.types'
import { DEFAULT_SECTION, REPORT_SETTING_ROUTES, SACRAMENT_SECTIONS, sectionByKey, templatesOf } from '../utils/reportSettingUtils'
import { CertificateTemplateDialog } from './partials/CertificateTemplateDialog'
import { CertificateTemplateList } from './partials/CertificateTemplateList'

const PAGE_TITLE = 'Report Settings'
const TABS_ID = 'tabsCertificateTemplates'

/**
 * Report Settings (menu "Report Settings" under Administration, feature 127): one tab per sacrament certificate, each listing the built-in layouts and the parish's
 * own templates as small tiles with the one the parish prints marked. New Template creates a parish template blank or as a copy of any template, then the certificate
 * designer opens it. The certificate pages of the Reports menu print the chosen template by default and let the user pick another. A Read Only role sees the tiles
 * and no action.
 */
export default function ReportSettingsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(REPORT_SETTING_ROUTES.page)
  const templates = useCertificateTemplates()
  //#endregion

  //#region States
  const [tab, setTab] = useState<string>(DEFAULT_SECTION.key)
  const [dialog, setDialog] = useState<CertificateTemplateDialogMode | null>(null)
  const section = sectionByKey(tab)
  //#endregion

  //#region Handlers
  const openDesigner = useCallback((id: number) => { void navigate(REPORT_SETTING_ROUTES.designer, { state: { id } }) }, [navigate])
  const handleDesign = useCallback((template: CertificateTemplate) => { openDesigner(template.id) }, [openDesigner])
  const handleCreated = (created: CertificateTemplateCreated) => {
    setDialog(null)
    if (created.id !== null) openDesigner(created.id)
  }
  //#endregion

  //#region Render
  if (templates.isLoading) return <PageSpinner />
  if (templates.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(templates.error)}</Alert>

  const all = templates.data ?? []
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description="Design the parish's certificate templates and choose the layout each sacrament certificate is printed with."
        actions={access.canWrite ? <Button id="btnNewTemplate" variant="primary" startIcon={<Icon as={Plus} />} onClick={() => { setDialog({ kind: 'create' }) }}>New Template</Button> : undefined}
      />
      <Stack gap={0}>
        <Tabs id={TABS_ID} items={SACRAMENT_SECTIONS.map((item) => ({ key: item.key, id: `tab${item.key}`, label: item.title }))} value={tab} onChange={setTab} />
        <TabPanel tabsId={TABS_ID} tabKey={section.key} tabId={`tab${section.key}`}>
          <CertificateTemplateList key={section.key} pageTitle={PAGE_TITLE} section={section} templates={templatesOf(all, section.sacramentType)} canWrite={access.canWrite} onOpenDialog={setDialog} onDesign={handleDesign} />
        </TabPanel>
      </Stack>
      <Show when={dialog !== null}>
        {dialog && <CertificateTemplateDialog mode={dialog} templates={all} pageTitle={PAGE_TITLE} onClose={() => { setDialog(null) }} onCreated={handleCreated} />}
      </Show>
    </Stack>
  )
  //#endregion
}
