import { PrimaryCard } from '@app/components/ui'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { PUBLIC_FILE_KIND, type PublicEventDetail } from '../../types/PublicEvent.types'
import { eventPlaceText } from '../../utils/publicEventUtils'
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
    <PrimaryCard title="Event Details">
      <Stack gap={3}>
        <Show when={banner}>
          <PublicEventImage id="imgEventBanner" eventId={event.id} kind={PUBLIC_FILE_KIND.image} fileId={banner?.id ?? 0} alt={event.name} aspect="banner" />
        </Show>
        <Row gap={4} wrap>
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
          <Fact strongLabel id="txtEventPlace" label="Location" value={eventPlaceText(event)} />
          <Fact strongLabel id="txtEventCurrency" label="Currency" value={event.currencyCode} />
        </Grid>
        <Fact strongLabel id="txtEventDescription" label="About This Event" value={event.description} multiline />
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
