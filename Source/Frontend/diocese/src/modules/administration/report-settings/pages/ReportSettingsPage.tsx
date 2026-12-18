import { useCallback, useState, type ReactNode } from 'react'
import { Cross, Droplet, Plus, Ring, Wheat } from '@app/components/icons/fontAwesome'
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

/** The icon of each sacrament tab (by section key). */
const SECTION_ICONS: Record<string, ReactNode> = {
  Baptism: <Icon as={Droplet} />,
  HolyCommunion: <Icon as={Wheat} />,
  Confirmation: <Icon as={Cross} />,
  Matrimony: <Icon as={Ring} />,
}

/**
 * Report Settings of the diocese (menu "Report Settings", Diocese feature 76): one tab per sacrament certificate, each listing the built-in layouts and the diocese's
 * own templates as small tiles, the one set for all the parishes of the diocese marked. New Template creates a diocese template blank or as a copy of any template
 * (with its banner, or a new one), then the certificate designer opens it (its Preview shows sample data). Set For All Parishes makes a template the one every parish
 * prints, shown there as Set By Diocese; each parish may still choose another. A Read Only role sees the tiles and no action.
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
        description="Design the diocese's certificate templates and set the one every parish of the diocese prints each sacrament certificate with."
        actions={access.canWrite ? <Button id="btnNewTemplate" variant="primary" startIcon={<Icon as={Plus} />} onClick={() => { setDialog({ kind: 'create' }) }}>New Template</Button> : undefined}
      />
      <PagePanel>
        <Tabs id="navCertificateTemplates" items={SACRAMENT_SECTIONS.map((item) => ({ key: item.key, id: `tab${item.key}`, label: item.title, icon: SECTION_ICONS[item.key] }))} value={tab} onChange={setTab} />
        <CertificateTemplateList key={section.key} pageTitle={PAGE_TITLE} section={section} templates={templatesOf(all, section.sacramentType)} canWrite={access.canWrite} onOpenDialog={setDialog} onDesign={handleDesign} />

      </PagePanel>
      <Show when={dialog !== null}>
        {dialog && <CertificateTemplateDialog mode={dialog} templates={all} pageTitle={PAGE_TITLE} onClose={() => { setDialog(null) }} onCreated={handleCreated} />}
      </Show>
    </Stack>
  )
  //#endregion
}
