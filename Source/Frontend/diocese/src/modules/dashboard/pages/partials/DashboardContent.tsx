import { Grid, Show, Stack } from '@app/components/layout'
import type { Dashboard } from '../../types/Dashboard.types'
import type { DashboardActions } from '../../hooks/useDashboardActions'
import { toClergyBreakdown, toClergyStats, toCommunityStats, toCongregationStats, toSetupSteps } from '../../utils/dashboardUtils'
import { DashboardBishopMessageCard } from './DashboardBishopMessageCard'
import { DashboardClergy } from './DashboardClergy'
import { DashboardCommunity } from './DashboardCommunity'
import { DashboardCongregations } from './DashboardCongregations'
import { DashboardLife } from './DashboardLife'
import { DashboardQuickActions } from './DashboardQuickActions'
import { DashboardSchoolsCard } from './DashboardSchoolsCard'
import { DashboardSetupStepper } from './DashboardSetupStepper'

export interface DashboardContentProps {
  data: Dashboard
  actions: DashboardActions
}

/**
 * The loaded dashboard under the title row and the headline band: the setup tracker (only while a step is open), Clergy And Religious beside the Bishop's Message
 * (equal height, so no gap), the Community And Operations strip, the Religious Congregations strip (Congregations, Religious Away Now), the Schools panel (only for a role that may read the Catholic Schools and a diocese linked to the
 * school system), Diocese Life (Birthdays, Jubilees This Year, Latest Announcements) and the Quick Actions.
 */
export function DashboardContent({ data, actions }: DashboardContentProps) {
  //#region Render
  const steps = toSetupSteps(data.counts)
  const setupOpen = steps.some((step) => !step.done)
  return (
    <Stack gap={6}>
      <Show when={setupOpen}>
        <DashboardSetupStepper steps={steps} canAdd={actions.canAddVicariate || actions.canAddInstitute || actions.all.length > 0} />
      </Show>
      <Grid cols="2-1" gap={6}>
        <DashboardClergy stats={toClergyStats(data.counts)} breakdown={toClergyBreakdown(data.counts)} />
        <DashboardBishopMessageCard message={data.bishopMessage} canPost={actions.canWriteBishopMessage} />
      </Grid>
      <DashboardCommunity stats={toCommunityStats(data.counts)} />
      <DashboardCongregations stats={toCongregationStats(data.counts)} />
      <DashboardSchoolsCard />
      <DashboardLife data={data} canCreateAnnouncement={actions.canWriteAnnouncement} />
      <DashboardQuickActions actions={actions.all} />
    </Stack>
  )
  //#endregion
}
