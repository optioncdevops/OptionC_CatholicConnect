import { useState, type ReactNode } from 'react'
import { Archive, Award, BookOpen, Layers, ListChecks, Tags } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, ButtonNavbar, Icon, PageSpinner } from '@app/components/ui'
import { useSettings } from '../hooks/useSettings'
import type { SettingsTab } from '../types/Settings.types'
import { MASTER_TYPE, SETTINGS_TABS } from '../utils/settingsUtils'
import { CourseAreasTab } from './partials/CourseAreasTab'
import { GradeScaleTab } from './partials/GradeScaleTab'
import { ReasonsTab } from './partials/ReasonsTab'
import { PrerequisitesTab, RetentionTab } from './partials/RulesTabs'
import { YearLevelsTab } from './partials/YearLevelsTab'

const PAGE_TITLE = 'Settings'

const SETTINGS_TAB_ICONS: Record<SettingsTab, ReactNode> = {
  yearLevels: <Icon as={Layers} />,
  gradeScale: <Icon as={Award} />,
  courseAreas: <Icon as={BookOpen} />,
  prerequisites: <Icon as={ListChecks} />,
  reasons: <Icon as={Tags} />,
  retention: <Icon as={Archive} />,
}

/**
 * Administration > Settings: the seminary's own lists and rules, one tab each (year levels, grade scale, course areas, theology prerequisites, reason categories,
 * data retention). Every change is written to the Audit Log. Seminary API: `Settings/GetSettings` (each tab calls its own save, delete or move).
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
      <PagePanel>
        <ButtonNavbar id="navSettings" ariaLabel="Choose Section" value={tab} onChange={setTab} items={SETTINGS_TABS.map((item) => ({ key: item.key, label: item.label, icon: SETTINGS_TAB_ICONS[item.key] }))} />
      </PagePanel>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isLoading}>
        <PageSpinner />
      </Show>
      <Show when={data}>
        <Show when={tab === 'yearLevels'}><YearLevelsTab rows={data?.yearLevels ?? []} /></Show>
        <Show when={tab === 'gradeScale'}><GradeScaleTab rows={data?.gradeScale ?? []} /></Show>
        <Show when={tab === 'courseAreas'}><CourseAreasTab rows={(data?.masterValues ?? []).filter((row) => row.masterType === MASTER_TYPE.courseArea)} /></Show>
        <Show when={tab === 'prerequisites' && data}>{data ? <PrerequisitesTab values={data.values} /> : null}</Show>
        <Show when={tab === 'reasons'}><ReasonsTab rows={(data?.masterValues ?? []).filter((row) => row.masterType === MASTER_TYPE.statusChangeReason)} /></Show>
        <Show when={tab === 'retention' && data}>{data ? <RetentionTab values={data.values} /> : null}</Show>
      </Show>
    </Stack>
  )
  //#endregion
}
