import { Badge, HeroBanner } from '@app/components/ui'
import { formatEventWindow } from '@app/utilities/dateFormat'
import type { PublicEventDetail } from '../../types/PublicEvent.types'
import { EventCountdown } from './EventCountdown'

export interface EventHeroBandProps {
  event: PublicEventDetail
}

/**
 * The top of the landing page: the name of the event large on the brand colour, the day and time it runs (`Friday, 30 April 2021, 9:00 AM - 5:00 PM`), whether registration
 * is open and the countdown to the start.
 */
export function EventHeroBand({ event }: EventHeroBandProps) {
  //#region Render
  return (
    <HeroBanner
      id="cardEventHero"
      title={event.name}
      subtitle={formatEventWindow(event.startDate, event.startTime, event.endDate, event.endTime)}
      badge={<Badge tone={event.registrationOpen ? 'success' : 'neutral'} dot>{event.registrationOpen ? 'Registration Open' : 'Registration Closed'}</Badge>}
    >
      <EventCountdown event={event} />
    </HeroBanner>
  )
  //#endregion
}
