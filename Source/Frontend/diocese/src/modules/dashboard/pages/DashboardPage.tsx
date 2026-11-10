import { LayoutDashboard } from 'lucide-react'
import { PageHeader, Stack, WelcomeBanner } from '@app/components/layout'
import { Card, EmptyState, Icon } from '@app/components/ui'

/** The dashboard of the Diocese app. It has no figures until the backend service has endpoints to read them from. */
export default function DashboardPage() {
  return (
    <Stack gap={6}>
      <WelcomeBanner description="Here's what's happening across your network." />
      <PageHeader title="Dashboard" description="A snapshot of Diocese." />
      <Card>
        <EmptyState icon={<Icon as={LayoutDashboard} size="lg" />} title="No Data Yet" description="The dashboard fills in when the Diocese service has endpoints." />
      </Card>
    </Stack>
  )
}
