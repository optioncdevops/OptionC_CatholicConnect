import { LayoutDashboard } from '@app/components/icons/fontAwesome'
import { PageHeader, Stack } from '@app/components/layout'
import { PrimaryCard, EmptyState, Icon } from '@app/components/ui'

/** The dashboard of the Job Portal app. It has no figures until the Job Portal API has endpoints to read them from. */
export default function DashboardPage() {
  return (
    <Stack gap={6}>
      <PageHeader title="Dashboard" />
      <PrimaryCard>
        <EmptyState icon={<Icon as={LayoutDashboard} size="lg" />} title="No Data Yet" description="The dashboard fills in when the Job Portal service has endpoints." />
      </PrimaryCard>
    </Stack>
  )
}
