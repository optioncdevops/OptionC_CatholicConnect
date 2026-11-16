import { LayoutDashboard } from 'lucide-react'
import { PageHeader, Stack } from '@app/components/layout'
import { PrimaryCard, EmptyState, Icon } from '@app/components/ui'

/** The dashboard of the Event Acutis app. It has no figures until the backend service has endpoints to read them from. */
export default function DashboardPage() {
  return (
    <Stack gap={6}>
      <PageHeader title="Dashboard" description="A snapshot of Event Acutis." />
      <PrimaryCard>
        <EmptyState icon={<Icon as={LayoutDashboard} size="lg" />} title="No Data Yet" description="The dashboard fills in when the Event Acutis service has endpoints." />
      </PrimaryCard>
    </Stack>
  )
}
