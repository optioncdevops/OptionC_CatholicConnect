import { Heart } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { Heading, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, PrimaryCard } from '@app/components/ui'
import { formatEventWindow } from '@app/utilities/dateFormat'
import type { PublicEventDetail } from '../../types/PublicEvent.types'
import { canDonate, donatePath } from '../../utils/publicEventUtils'
import { EventCountdown } from './EventCountdown'

export interface EventHeroBandProps {
  event: PublicEventDetail
}

/**
 * The top of the landing page, as the legacy preview page opened: the name of the event, the day and time it runs (`Friday, 30 April 2021, 9:00 AM - 5:00 PM`), whether registration is
 * open, Donate Now (only for a fund-raising event that takes donations and is not completed; it opens the pledge page) and the countdown to the start.
 */
export function EventHeroBand({ event }: EventHeroBandProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  return (
    <PrimaryCard>
      <Stack gap={4} align="center">
        <Heading id="txtEventName" level={2}>{event.name}</Heading>
        <Text id="txtEventWindow" size="lg" weight="semibold">{formatEventWindow(event.startDate, event.startTime, event.endDate, event.endTime)}</Text>
        <Badge tone={event.registrationOpen ? 'success' : 'neutral'} dot>{event.registrationOpen ? 'Registration Open' : 'Registration Closed'}</Badge>
        <Show when={canDonate(event)}>
          <Button id="btnDonateNow" startIcon={<Icon as={Heart} />} onClick={() => { void navigate(donatePath(event.id)) }}>Donate Now</Button>
        </Show>
        <EventCountdown event={event} />
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
