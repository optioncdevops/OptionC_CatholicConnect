import { useState } from 'react'
import { Award, Church, Gavel, Landmark, School, LayoutDashboard, Layers } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, PagePanel, Stack, Text } from '@app/components/layout'
import { Alert, Icon, PageSpinner, TabPanel, Tabs } from '@app/components/ui'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import { useSession } from '@app/stores/sessionStore'
import { useHealthOverview } from '../hooks/useHealthDashboard'
import { HEALTH_DASHBOARD_TITLE, HEALTH_TAB_KEYS, HEALTH_TAB_LABELS, defaultHealthPeriod, type HealthTabKey } from '../utils/healthDashboardUtils'
import { periodError } from '../validators/HealthDashboard.validator'
import { CongregationsClergyTab } from './partials/CongregationsClergyTab'
import { GovernanceTab } from './partials/GovernanceTab'
import { HealthAlertsButton } from './partials/HealthAlertsButton'
import { HealthOverviewTab } from './partials/HealthOverviewTab'
import { HealthPeriodFilter } from './partials/HealthPeriodFilter'
import { InstitutionsSchoolsTab } from './partials/InstitutionsSchoolsTab'
import { LeadershipTab } from './partials/LeadershipTab'
import { MinistriesActivitiesTab } from './partials/MinistriesActivitiesTab'
import { ParishAnalyticsTab } from './partials/ParishAnalyticsTab'

const TAB_ICONS = { overview: LayoutDashboard, leadership: Award, parishes: Church, congregations: Landmark, ministries: Layers, institutions: School, governance: Gavel } as const

/**
 * The Diocese Health Dashboard, the landing page of the Diocese portal: a header with the diocese, the signed-in administrator and role, and the Alerts list, the global date filter (start, end,
 * comparison) and seven tabs (Diocese Overview, Leadership & Historical Records, Parish Analytics, Congregations & Clergy, Ministries & Activities, Institutions & Schools, Governance & Reports). Every tab keeps to one screen: its views
 * are switched with a pill control and its tables show a few rows to a page, so the page does not scroll. Only the open tab reads from the API, with the selected period.
 */
export default function HealthDashboardPage() {
  //#region Hooks
  usePageTitle(HEALTH_DASHBOARD_TITLE)
  const user = useSession((state) => state.user)
  //#endregion

  //#region States
  const [tab, setTab] = useState<HealthTabKey>('overview')
  const [draft, setDraft] = useState(defaultHealthPeriod)
  //#endregion

  //#region Functions
  // An end before the start is shown on the field but never sent: the last valid period stays applied.
  const [applied, setApplied] = useState(draft)
  const changePeriod = (next: typeof draft) => {
    setDraft(next)
    if (periodError(next) === undefined && next.fromDate !== '' && next.toDate !== '') setApplied(next)
  }
  const overview = useHealthOverview(applied)
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <PageHeader id="txtPageTitle" title={HEALTH_DASHBOARD_TITLE} actions={<HealthAlertsButton alerts={overview.data?.alerts ?? []} onOpenTab={setTab} />} />
      <PagePanel>
        <Text tone="muted">{`${user?.dioceseName ?? ''}${user ? ` - ${user.name} (${user.role})` : ''} - ${formatLongDate(todayIsoDate())}`}</Text>
        <HealthPeriodFilter period={draft} onChange={changePeriod} />
      <Tabs id="tabsHealth" wrap value={tab} onChange={setTab} items={HEALTH_TAB_KEYS.map((key) => ({ key, id: `tabHealth${key.charAt(0).toUpperCase()}${key.slice(1)}`, label: HEALTH_TAB_LABELS[key], icon: <Icon as={TAB_ICONS[key]} /> }))} />
      <TabPanel tabsId="tabsHealth" tabKey={tab} tabId={`tabHealth${tab.charAt(0).toUpperCase()}${tab.slice(1)}`}>
        {tab === 'overview' ? (
          <>
            {overview.isError ? <Alert tone="danger" title={HEALTH_DASHBOARD_TITLE}>{errorMessage(overview.error)}</Alert> : null}
            {overview.isLoading ? <PageSpinner /> : null}
            {overview.data ? <HealthOverviewTab overview={overview.data} compareMode={applied.compareMode} /> : null}
          </>
        ) : null}
        {tab === 'leadership' ? <LeadershipTab period={applied} pageTitle={HEALTH_TAB_LABELS.leadership} /> : null}
        {tab === 'parishes' ? <ParishAnalyticsTab period={applied} compareMode={applied.compareMode} pageTitle={HEALTH_TAB_LABELS.parishes} /> : null}
        {tab === 'congregations' ? <CongregationsClergyTab period={applied} pageTitle={HEALTH_TAB_LABELS.congregations} /> : null}
        {tab === 'ministries' ? <MinistriesActivitiesTab period={applied} pageTitle={HEALTH_TAB_LABELS.ministries} /> : null}
        {tab === 'institutions' ? <InstitutionsSchoolsTab compareMode={applied.compareMode} pageTitle={HEALTH_TAB_LABELS.institutions} /> : null}
        {tab === 'governance' ? <GovernanceTab period={applied} pageTitle={HEALTH_TAB_LABELS.governance} /> : null}
      </TabPanel>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
