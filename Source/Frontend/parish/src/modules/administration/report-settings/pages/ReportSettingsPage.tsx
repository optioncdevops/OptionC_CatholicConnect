import { useCallback, useState } from 'react'
import { Cross, Droplet, Plus, Ring, Wheat } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, Tabs, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCertificateTemplates } from '../hooks/useReportSettings'
import type { CertificateTemplate, CertificateTemplateCreated, CertificateTemplateDialogMode } from '../types/ReportSetting.types'
import { DEFAULT_SECTION, REPORT_SETTING_ROUTES, SACRAMENT_SECTIONS, sectionByKey, templatesOf } from '../utils/reportSettingUtils'
import { CertificateTemplateDialog } from './partials/CertificateTemplateDialog'
import { CertificateTemplateList } from './partials/CertificateTemplateList'

const PAGE_TITLE = 'Report Settings'

/** The icon of each sacrament tab, by section key. */
const SECTION_ICONS: Readonly<Record<string, AppIconComponent>> = { Baptism: Droplet, HolyCommunion: Wheat, Confirmation: Cross, Matrimony: Ring }

/**
 * Report Settings (menu "Report Settings" under Administration, feature 127): one tab per sacrament certificate, each listing the built-in layouts, the designs of
 * the parish's diocese (read only) and the parish's own templates as small tiles with the one the parish prints marked (its own choice, else the one its diocese
 * set for all parishes, badge Set By Diocese). New Template creates a parish template blank or as a copy of any template (with its banner, or a new one), then
 * the certificate designer opens it. The certificate pages of the Reports menu print the chosen template by default and let the user pick another. A Read Only role sees the tiles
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
      <PagePanel>
        <Tabs id="navCertificateTemplates" items={SACRAMENT_SECTIONS.map((item) => ({ key: item.key, id: `tab${item.key}`, label: item.title, icon: <Icon as={SECTION_ICONS[item.key] ?? Droplet} /> }))} value={tab} onChange={setTab} />
        <CertificateTemplateList key={section.key} pageTitle={PAGE_TITLE} section={section} templates={templatesOf(all, section.sacramentType)} canWrite={access.canWrite} onOpenDialog={setDialog} onDesign={handleDesign} />
      </PagePanel>
      <Show when={dialog !== null}>
        {dialog && <CertificateTemplateDialog mode={dialog} templates={all} pageTitle={PAGE_TITLE} onClose={() => { setDialog(null) }} onCreated={handleCreated} />}
      </Show>
    </Stack>
  )
  //#endregion
}
