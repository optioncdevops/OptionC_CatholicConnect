import { Grid, Show, Stack } from '@app/components/layout'
import type { Dashboard } from '../../types/Dashboard.types'
import type { DashboardActions } from '../../hooks/useDashboardActions'
import { toClergyBreakdown, toClergyStats, toCommunityStats, toSetupSteps } from '../../utils/dashboardUtils'
import { DashboardBishopMessageCard } from './DashboardBishopMessageCard'
import { DashboardClergy } from './DashboardClergy'
import { DashboardCommunity } from './DashboardCommunity'
import { DashboardLife } from './DashboardLife'
import { DashboardQuickActions } from './DashboardQuickActions'
import { DashboardSetupStepper } from './DashboardSetupStepper'

export interface DashboardContentProps {
  data: Dashboard
  actions: DashboardActions
}

/**
 * The loaded dashboard under the hero (which holds the four headline tiles): the slim setup band (only while a step is open), Clergy And Religious beside the warm
 * Bishop's Message (equal height, so no gap), the Community And Operations strip, Diocese Life (Birthdays, Jubilees This Year, Latest Announcements) and the Quick Actions.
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
      <DashboardLife data={data} canCreateAnnouncement={actions.canWriteAnnouncement} />
      <DashboardQuickActions actions={actions.all} />
    </Stack>
  )
  //#endregion
}
