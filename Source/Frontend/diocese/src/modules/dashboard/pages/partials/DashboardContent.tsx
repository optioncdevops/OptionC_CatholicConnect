import { Grid, Show, Stack } from '@app/components/layout'
import type { Dashboard } from '../../types/Dashboard.types'
import { toDashboardStats } from '../../utils/dashboardUtils'
import { DashboardAnnouncementsCard } from './DashboardAnnouncementsCard'
import { DashboardBirthdaysCard } from './DashboardBirthdaysCard'
import { DashboardBishopMessageCard } from './DashboardBishopMessageCard'
import { DashboardJubileesCard } from './DashboardJubileesCard'
import { DashboardSchoolsCard } from './DashboardSchoolsCard'
import { DashboardStatGrid } from './DashboardStatGrid'

export interface DashboardContentProps {
  data: Dashboard
}

/** The loaded dashboard: the count cards, the school figures of the school system (DashboardSchoolsCard), the people cards (only when the role may see people), the Bishop's Message and the latest announcements. */
export function DashboardContent({ data }: DashboardContentProps) {
  //#region Render
  return (
    <Stack gap={6}>
      <DashboardStatGrid stats={toDashboardStats(data.counts)} />
      <DashboardSchoolsCard />
      <Show when={data.canSeePeople}>
        <Grid cols={2}>
          <DashboardBirthdaysCard birthdays={data.birthdays} />
          <DashboardJubileesCard jubilees={data.jubilees} />
        </Grid>
      </Show>
      <Grid cols={2}>
        <DashboardBishopMessageCard message={data.bishopMessage} />
        <DashboardAnnouncementsCard announcements={data.announcements} />
      </Grid>
    </Stack>
  )
  //#endregion
}
