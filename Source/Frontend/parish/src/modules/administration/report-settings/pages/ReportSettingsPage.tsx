import { useState } from 'react'
import { Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, TabPanel, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCertificateTemplates } from '../hooks/useReportSettings'
import type { CertificateTemplateRouteState } from '../types/ReportSetting.types'
import { DEFAULT_SECTION, SACRAMENT_SECTIONS, sectionByKey, templatesOf } from '../utils/reportSettingUtils'
import { CertificateTemplateList } from './partials/CertificateTemplateList'

const PAGE_TITLE = 'Report Settings'
const TABS_ID = 'tabsCertificateTemplates'

/**
 * Report Settings (menu "Report Settings" under Administration, feature 127): one tab per sacrament certificate, each listing the catalog layouts and the
 * parish's custom templates as tiles with the one the parish prints marked. Add Template opens the form for a custom template of the open tab's sacrament.
 * The certificate pages of the Reports menu read the choice and ask the Report API for that layout. A Read Only role sees the tiles and no actions.
 */
export default function ReportSettingsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/report-settings')
  const templates = useCertificateTemplates()
  //#endregion

  //#region States
  const [tab, setTab] = useState<string>(DEFAULT_SECTION.key)
  const section = sectionByKey(tab)
  //#endregion

  //#region Handlers
  const handleAdd = () => {
    const state: CertificateTemplateRouteState = { sacramentType: section.sacramentType }
    void navigate('/add-certificate-template', { state })
  }
  //#endregion

  //#region Render
  if (templates.isLoading) return <PageSpinner />
  if (templates.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(templates.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddTemplate" startIcon={<Icon as={Plus} />} onClick={handleAdd}>Add Template</Button> : undefined}
      />
      <Stack gap={0}>
        <Tabs id={TABS_ID} items={SACRAMENT_SECTIONS.map((item) => ({ key: item.key, id: `tab${item.key}`, label: item.title }))} value={tab} onChange={setTab} />
        <TabPanel tabsId={TABS_ID} tabKey={section.key} tabId={`tab${section.key}`}>
          <Show when={templates.data !== undefined}>
            <CertificateTemplateList key={section.key} pageTitle={PAGE_TITLE} section={section} templates={templatesOf(templates.data ?? [], section.sacramentType)} canWrite={access.canWrite} />
          </Show>
        </TabPanel>
      </Stack>
    </Stack>
  )
  //#endregion
}
