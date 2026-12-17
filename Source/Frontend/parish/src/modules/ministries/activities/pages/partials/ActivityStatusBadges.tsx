import { Row, Show } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import { ACTIVITY_OVERDUE_LABEL, activityStatusText, activityStatusTone, isOverdueActivity } from '../../utils/activityUtils'

/** The saved status of an activity, with an "Overdue" badge beside it when its day has passed and it is still planned or pending. */
export function ActivityStatusBadges({ activity }: { activity: { startsAt: string; status: number | null } }) {
  //#region Render
  return (
    <Row gap={2} wrap>
      <Badge tone={activityStatusTone(activity.status)} dot>{activityStatusText(activity.status)}</Badge>
      <Show when={isOverdueActivity(activity)}><Badge tone="danger">{ACTIVITY_OVERDUE_LABEL}</Badge></Show>
    </Row>
  )
  //#endregion
}
