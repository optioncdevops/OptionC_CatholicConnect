import { Badge, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { Grid, Heading, Row, Show, Stack, Text } from '@app/components/layout'
import { PUBLIC_FILE_KIND, type PublicEventDetail } from '../../types/PublicEvent.types'
import { isTitleSponsor, speakerName, speakerRole } from '../../utils/publicEventUtils'
import { PublicEventImage } from './PublicEventImage'

export interface EventPeopleCardsProps {
  /** Which card to draw: the speakers or the sponsors (the landing page shows one section at a time). */
  section: 'speakers' | 'sponsors'
  event: PublicEventDetail
}

/**
 * The Speakers card and the Sponsors card of the landing page, each its own banner; each shows only when the event has any (the API leaves them out when the module is off). A person with
 * a picture shows the picture with the name under it (the caption of the picture); one without a picture shows the name alone.
 */
export function EventPeopleCards({ event, section }: EventPeopleCardsProps) {
  //#region Render
  return (
    <>
      <Show when={section === 'speakers' && event.speakers.length > 0}>
        <PrimaryCard title="Speakers">
          <Grid cols={3}>
            {event.speakers.map((speaker) => (
              <SecondaryCard key={speaker.id}>
                <Stack gap={2}>
                  <Show when={speaker.hasLogo}>
                    <PublicEventImage id={`imgSpeaker${String(speaker.id)}`} eventId={event.id} kind={PUBLIC_FILE_KIND.speaker} fileId={speaker.id} alt={speakerName(speaker)} aspect="square" />
                  </Show>
                  <Show when={!speaker.hasLogo}>
                    <Heading id={`txtSpeakerName${String(speaker.id)}`} level={3}>{speakerName(speaker)}</Heading>
                  </Show>
                  <Show when={speakerRole(speaker) !== ''}>
                    <Text id={`txtSpeakerRole${String(speaker.id)}`} tone="muted">{speakerRole(speaker)}</Text>
                  </Show>
                  <Show when={speaker.profile}>
                    <Text id={`txtSpeakerProfile${String(speaker.id)}`}>{speaker.profile}</Text>
                  </Show>
                </Stack>
              </SecondaryCard>
            ))}
          </Grid>
        </PrimaryCard>
      </Show>
      <Show when={section === 'sponsors' && event.sponsors.length > 0}>
        <PrimaryCard title="Sponsors">
          <Grid cols={4}>
            {event.sponsors.map((sponsor) => (
              <SecondaryCard key={sponsor.id}>
                <Stack gap={2}>
                  <Show when={sponsor.hasLogo}>
                    <PublicEventImage id={`imgSponsor${String(sponsor.id)}`} eventId={event.id} kind={PUBLIC_FILE_KIND.sponsor} fileId={sponsor.id} alt={sponsor.name} aspect="square" fit="contain" />
                  </Show>
                  <Row gap={2} wrap>
                    <Show when={!sponsor.hasLogo}>
                      <Text id={`txtSponsorName${String(sponsor.id)}`} weight="medium">{sponsor.name}</Text>
                    </Show>
                    <Show when={isTitleSponsor(sponsor)}>
                      <Badge tone="gold">Title Sponsor</Badge>
                    </Show>
                  </Row>
                </Stack>
              </SecondaryCard>
            ))}
          </Grid>
        </PrimaryCard>
      </Show>
    </>
  )
  //#endregion
}
