import { CalendarDays } from '@app/components/icons/fontAwesome'
import { Show, Text } from '@app/components/layout'
import { ListRow, ListRows } from '@app/components/prayer'
import { Badge, Icon } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { intToText } from '@app/utilities/valueConvert'
import type { LivestreamUpcoming } from '../../types/Livestream.types'
import { LIVESTREAM_TEXT, upcomingDetailLine } from '../../utils/livestreamUtils'

interface UpcomingBroadcastsCardProps {
  upcoming: LivestreamUpcoming[]
}

/** The Upcoming Broadcasts card: the title, the presider, the schedule and the tag of each broadcast, as a plain list. */
export function UpcomingBroadcastsCard({ upcoming }: UpcomingBroadcastsCardProps) {
  //#region Render
  return (
    <Card id="cardUpcomingBroadcasts" title="Upcoming Broadcasts" icon={<Icon as={CalendarDays} />} header="band">
      <Show when={upcoming.length === 0}>
        <Text id="txtNoUpcomingBroadcasts" tone="muted">{LIVESTREAM_TEXT.noUpcoming}</Text>
      </Show>
      <ListRows>
        {upcoming.map((item) => (
          <ListRow key={item.id} id={`cardUpcomingBroadcast${intToText(item.id)}`} title={item.title} meta={upcomingDetailLine(item)} aside={item.tag !== '' ? <Badge tone="info">{item.tag}</Badge> : undefined} />
        ))}
      </ListRows>
    </Card>
  )
  //#endregion
}
