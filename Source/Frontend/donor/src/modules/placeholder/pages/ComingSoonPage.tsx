import { Hammer } from 'lucide-react'
import { PageHeader, Stack } from '@app/components/layout'
import { PrimaryCard, EmptyState, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'

/** Stands in for the module of this app while its backend service is still a skeleton. Replace the route with the real module. */
export default function ComingSoonPage() {
  return (
    <Stack gap={6}>
      <PageHeader title={appConfig.moduleTitle} />
      <PrimaryCard>
        <EmptyState icon={<Icon as={Hammer} size="lg" />} title="Coming Soon" description="This module is waiting for its backend service." />
      </PrimaryCard>
    </Stack>
  )
}
