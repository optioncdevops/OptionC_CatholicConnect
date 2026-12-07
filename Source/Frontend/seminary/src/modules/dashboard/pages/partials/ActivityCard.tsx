import { Row, Show, Stack, Text } from '@app/components/layout'
import { EmptyState, PrimaryCard } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { DashboardActivity } from '../../types/Dashboard.types'
import { activityText } from '../../utils/dashboardUtils'

/** Recent Activity: the last changes in the seminary (when, who, action, record). */
export function ActivityCard({ activity }: { activity: DashboardActivity[] }) {
  return (
    <PrimaryCard id="cardRecentActivity" title="Recent Activity">
      <Show when={activity.length > 0} fallback={<EmptyState compact title="No Activity Yet" />}>
        <Stack gap={3}>
          {activity.map((a) => (
            <Stack key={a.id} gap={0}>
              <Row gap={2} justify="between">
                <Text weight="semibold">{a.userName || 'System'}</Text>
                <Text tone="muted">{formatUtcDateTime(a.createdAt)}</Text>
              </Row>
              <Text tone="muted">{activityText(a)}</Text>
            </Stack>
          ))}
        </Stack>
      </Show>
    </PrimaryCard>
  )
}
