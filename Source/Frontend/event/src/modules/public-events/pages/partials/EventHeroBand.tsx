import { Badge, HeroBanner } from '@app/components/ui'
import { formatEventWindow } from '@app/utilities/dateFormat'
import type { PublicEventDetail } from '../../types/PublicEvent.types'
import { PUBLIC_FILE_KIND } from '../../types/PublicEvent.types'
import { EventCountdown } from './EventCountdown'
import { PublicEventImage } from './PublicEventImage'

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
      logo={event.hasOrganizerLogo ? <PublicEventImage id="imgEventLogo" eventId={event.id} kind={PUBLIC_FILE_KIND.organizerLogo} fileId={0} alt={event.parishName} aspect="square" fit="contain" size="sm" showCaption={false} /> : undefined}
      subtitle={formatEventWindow(event.startDate, event.startTime, event.endDate, event.endTime)}
      badge={event.registrationOpen ? <Badge tone="success" dot>Registration Open</Badge> : undefined}
    >
      <EventCountdown event={event} />
    </HeroBanner>
  )
  //#endregion
}
