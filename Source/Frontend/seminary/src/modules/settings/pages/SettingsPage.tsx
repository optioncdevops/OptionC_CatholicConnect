import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, PageSpinner, TabPanel, Tabs } from '@app/components/ui'
import { useSettings } from '../hooks/useSettings'
import type { SettingsTab } from '../types/Settings.types'
import { SETTINGS_TABS } from '../utils/settingsUtils'
import { CourseAreasTab } from './partials/CourseAreasTab'
import { GradeScaleTab } from './partials/GradeScaleTab'
import { ReasonsTab } from './partials/ReasonsTab'
import { PrerequisitesTab, RetentionTab } from './partials/RulesTabs'
import { SitesTab } from './partials/SitesTab'
import { TemplateTab } from './partials/TemplateTab'
import { YearLevelsTab } from './partials/YearLevelsTab'

const PAGE_TITLE = 'Settings'

/**
 * Administration > Settings: the seminary's own lists and rules, one tab each (year levels, grade scale, course areas, theology prerequisites, the
 * evaluation form template, internship sites, reason categories, data retention). Every change is written to the Audit Log.
 */
export default function SettingsPage() {
  //#region Hooks
  const { data, isLoading, error } = useSettings()
  //#endregion

  //#region States
  const [tab, setTab] = useState<SettingsTab>('yearLevels')
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} breadcrumbs={[{ label: 'Administration' }, { label: PAGE_TITLE }]} />
      <Tabs id="tabsSettings" value={tab} onChange={setTab} wrap items={SETTINGS_TABS.map((item) => ({ key: item.key, label: item.label }))} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isLoading}>
        <PageSpinner />
      </Show>
      <Show when={data}>
        <TabPanel tabsId="tabsSettings" tabKey={tab}>
          <Show when={tab === 'yearLevels'}><YearLevelsTab rows={data?.yearLevels ?? []} /></Show>
          <Show when={tab === 'gradeScale'}><GradeScaleTab rows={data?.gradeScale ?? []} /></Show>
          <Show when={tab === 'courseAreas'}><CourseAreasTab rows={data?.courseAreas ?? []} /></Show>
          <Show when={tab === 'prerequisites' && data}>{data ? <PrerequisitesTab value={data.prerequisites} /> : null}</Show>
          <Show when={tab === 'template' && data}>{data ? <TemplateTab template={data.template} /> : null}</Show>
          <Show when={tab === 'sites'}><SitesTab rows={data?.sites ?? []} /></Show>
          <Show when={tab === 'reasons'}><ReasonsTab rows={data?.reasons ?? []} /></Show>
          <Show when={tab === 'retention' && data}>{data ? <RetentionTab years={data.retentionYears} /> : null}</Show>
        </TabPanel>
      </Show>
    </Stack>
  )
  //#endregion
}
