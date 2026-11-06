import { Hammer } from 'lucide-react'
import { useLocation } from 'react-router-dom'
import { PageHeader, Stack } from '@app/components/layout'
import { Card, EmptyState, Icon } from '@app/components/ui'

/** Stands in for a module whose backend service is still a skeleton. Replace the route with the real module. */
export default function ComingSoonPage() {
  const { pathname } = useLocation()
  const title = pathname.replace('/', '').replace(/^\w/, (c) => c.toUpperCase())
  return (
    <Stack gap={6}>
      <PageHeader title={title} />
      <Card>
        <EmptyState icon={<Icon as={Hammer} size="lg" />} title="Coming soon" description="This module is waiting for its backend service." />
      </Card>
    </Stack>
  )
}
