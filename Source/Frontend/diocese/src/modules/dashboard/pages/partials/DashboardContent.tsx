import { DonutChartCard } from '@app/components/charts'
import { Grid, Show, Stack } from '@app/components/layout'
import type { Dashboard } from '../../types/Dashboard.types'
import { toClergyDistribution, toDashboardStatGroups, toSetupSteps } from '../../utils/dashboardUtils'
import { DashboardBishopMessageCard } from './DashboardBishopMessageCard'
import { DashboardHeadlineRow } from './DashboardHeadlineRow'
import { DashboardSchoolsCard } from './DashboardSchoolsCard'
import { DashboardGlancePanel } from './DashboardGlancePanel'
import { DashboardSetupCard } from './DashboardSetupCard'
import { DashboardUpcomingCard } from './DashboardUpcomingCard'

export interface DashboardContentProps {
  data: Dashboard
}

/** The loaded dashboard as two columns: the counts, the school figures of the school system (DashboardSchoolsCard) and the distribution chart on the left; setup, the Bishop's Message and what is coming up in a right rail. */
export function DashboardContent({ data }: DashboardContentProps) {
  //#region Render
  const steps = toSetupSteps(data.counts)
  return (
    <Stack gap={5}>
      <DashboardHeadlineRow counts={data.counts} />
    <Grid cols="2-1" gap={5}>
      <Stack gap={5}>
        <DashboardGlancePanel groups={toDashboardStatGroups(data.counts)} />
        <DashboardSchoolsCard />
        <DonutChartCard title="Clergy And Religious Distribution" description="How the people of the diocese are made up" totalLabel="People" data={toClergyDistribution(data.counts)} height={220} emptyTitle="No Clergy Or Religious Recorded" emptyDescription="Figures appear here once pastors, religious and seminarians are added." />
      </Stack>
      <Stack gap={5}>
        <Show when={steps.some((step) => !step.done)}>
          <DashboardSetupCard steps={steps} />
        </Show>
        <DashboardBishopMessageCard message={data.bishopMessage} />
        <DashboardUpcomingCard birthdays={data.birthdays} jubilees={data.jubilees} announcements={data.announcements} canSeePeople={data.canSeePeople} />
      </Stack>
    </Grid>
    </Stack>
  )
  //#endregion
}
