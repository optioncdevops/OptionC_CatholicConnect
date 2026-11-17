import { Badge, PrimaryCard } from '@app/components/ui'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { PUBLIC_FILE_KIND, type PublicEventDetail } from '../../types/PublicEvent.types'
import { eventDatesText, eventPlaceText } from '../../utils/publicEventUtils'
import { PublicEventImage } from './PublicEventImage'

export interface EventDetailsCardProps {
  event: PublicEventDetail
}

/** The banner (the first image), the greetings, the description and the facts of the event. */
export function EventDetailsCard({ event }: EventDetailsCardProps) {
  //#region Functions
  const banner = event.images[0]
  //#endregion

  //#region Render
  return (
    <PrimaryCard
      title={event.name}
      actions={<Badge tone={event.registrationOpen ? 'success' : 'neutral'} dot>{event.registrationOpen ? 'Registration Open' : 'Registration Closed'}</Badge>}
    >
      <Stack gap={5}>
        <Show when={banner}>
          <PublicEventImage id="imgEventBanner" eventId={event.id} kind={PUBLIC_FILE_KIND.image} fileId={banner?.id ?? 0} alt={event.name} aspect="banner" />
        </Show>
        <Row gap={4} wrap>
          <Show when={event.hasOrganizerLogo}>
            <PublicEventImage id="imgOrganizerLogo" eventId={event.id} kind={PUBLIC_FILE_KIND.organizerLogo} fileId={0} alt={event.parishName} aspect="square" fit="contain" />
          </Show>
          <Stack gap={1}>
            <Show when={event.greeting1}>
              <Text id="txtGreeting1" size="lg" weight="semibold">{event.greeting1}</Text>
            </Show>
            <Show when={event.greeting2}>
              <Text id="txtGreeting2" tone="muted">{event.greeting2}</Text>
            </Show>
          </Stack>
        </Row>
        <Grid cols={3}>
          <Fact id="txtEventDates" label="Dates" value={eventDatesText(event)} />
          <Fact id="txtEventTime" label="Time" value={`${event.startTime} - ${event.endTime}`} />
          <Fact id="txtEventTimeZone" label="Time Zone" value={event.timeZoneId} />
          <Fact id="txtEventPlace" label="Location" value={eventPlaceText(event)} />
          <Fact id="txtEventCurrency" label="Currency" value={event.currencyCode} />
        </Grid>
        <Fact id="txtEventDescription" label="About This Event" value={event.description} multiline />
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
