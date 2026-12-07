import { PrimaryCard } from '@app/components/ui'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { PUBLIC_FILE_KIND, type PublicEventDetail } from '../../types/PublicEvent.types'
import { aboutText, eventPlaceText, stripGreetingLabel } from '../../utils/publicEventUtils'
import { PublicEventImage } from './PublicEventImage'

export interface EventDetailsCardProps {
  event: PublicEventDetail
}

/** The banner (the first image), the greetings, the description and the facts of the event. */
export function EventDetailsCard({ event }: EventDetailsCardProps) {
  //#region Functions
  const banner = event.images[0]
  const headline = stripGreetingLabel(event.greeting1)
  const message = stripGreetingLabel(event.greeting2)
  const about = aboutText(event.description, [headline, message])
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
            <Show when={headline}>
              <Text id="txtGreeting1" size="lg" weight="semibold">{headline}</Text>
            </Show>
            <Show when={message}>
              <Text id="txtGreeting2" tone="muted">{message}</Text>
            </Show>
          </Stack>
        </Row>
        <Grid cols={3}>
          <Fact strongLabel id="txtEventPlace" label="Location" value={eventPlaceText(event)} />
          <Fact strongLabel id="txtEventCurrency" label="Currency" value={event.currencyCode} />
        </Grid>
        <Show when={about}>
          <Fact strongLabel id="txtEventDescription" label="About This Event" value={about} multiline />
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
