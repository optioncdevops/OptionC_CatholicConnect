import { BarChartCard } from '@app/components/charts'
import { Grid, Show, Stack } from '@app/components/layout'
import type { Dashboard } from '../../types/Dashboard.types'
import { toClergyDistribution, toDashboardStatGroups } from '../../utils/dashboardUtils'
import { DashboardAnnouncementsCard } from './DashboardAnnouncementsCard'
import { DashboardBirthdaysCard } from './DashboardBirthdaysCard'
import { DashboardBishopMessageCard } from './DashboardBishopMessageCard'
import { DashboardJubileesCard } from './DashboardJubileesCard'
import { DashboardStatGrid } from './DashboardStatGrid'

export interface DashboardContentProps {
  data: Dashboard
}

/** The loaded dashboard: the count cards, the people cards (only when the role may see people), the Bishop's Message and the latest announcements. */
export function DashboardContent({ data }: DashboardContentProps) {
  //#region Render
  return (
    <Stack gap={5}>
      <DashboardStatGrid groups={toDashboardStatGroups(data.counts)} />
      <Grid cols="2-1">
        <BarChartCard title="Clergy And Religious Distribution" description="Current counts of the diocese" data={toClergyDistribution(data.counts)} height={220} emptyTitle="No Clergy Or Religious Recorded" emptyDescription="Figures appear here once pastors, religious and seminarians are added." />
        <DashboardBishopMessageCard message={data.bishopMessage} />
      </Grid>
      <Show when={data.canSeePeople} fallback={<DashboardAnnouncementsCard announcements={data.announcements} />}>
        <Grid cols="cards-3">
          <DashboardBirthdaysCard birthdays={data.birthdays} />
          <DashboardJubileesCard jubilees={data.jubilees} />
          <DashboardAnnouncementsCard announcements={data.announcements} />
        </Grid>
      </Show>
    </Stack>
  )
  //#endregion
}
