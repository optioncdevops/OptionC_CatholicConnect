import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, ImagePreview, ProgressBar, SecondaryCard } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatDateTimeMedium } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useCardEventImage } from '../../hooks/useDashboard'
import type { DashboardCard } from '../../types/Dashboard.types'
import { associateSponsors, checklistPercent, moneyText, titleSponsors } from '../../utils/dashboardUtils'
import { DashboardLink } from './DashboardLink'
import { DashboardSpeakerTile, DashboardSponsorTile } from './DashboardCardPersonTile'

export interface DashboardEventCardProps {
  card: DashboardCard
}

/**
 * One event card of the dashboard (the legacy event card): the cover image, the name (it opens the event), the place and dates, the event type, the funds the event aims at and the
 * funds collected, the title and associate sponsors, the checklist progress (it opens the checklist of the event) and the speakers.
 */
export function DashboardEventCard({ card }: DashboardEventCardProps) {
  //#region Hooks
  const image = useCardEventImage(card.id, card.coverImageId)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  const title = titleSponsors(card)
  const associate = associateSponsors(card)
  return (
    <SecondaryCard>
      <Stack gap={3}>
        <Show when={card.coverImageId !== null}>
          <ImagePreview id={`imgDashboardEvent${String(card.id)}`} aspect="banner" alt={card.name} caption="" src={url} loading={image.isFetching} />
        </Show>
        <Stack gap={1}>
          <DashboardLink id={`lnkDashboardEvent${String(card.id)}`} feature="/events" to={`/events/${String(card.id)}`} state={{ from: '/' }}>
            <Text weight="semibold">{card.name}</Text>
          </DashboardLink>
          <Text tone="muted" size="sm">{joinFilled([formatDateTimeMedium(card.startsAt), formatDateTimeMedium(card.endsAt)], ' - ')}</Text>
          <Text tone="muted" size="sm">{card.locationName}</Text>
          <Row gap={2} wrap>
            <Show when={card.eventTypeName !== ''}><Badge tone="info">{card.eventTypeName}</Badge></Show>
            <Show when={card.isFundRaising && card.targetAmount !== null}>
              <Badge tone="warning">{`Funds Targeted: ${moneyText(card.targetAmount ?? 0, card.currencyCode)}`}</Badge>
            </Show>
            <Show when={card.isFundRaising}>
              <Badge tone="success">{`Collected Amount: ${moneyText(card.collectedAmount, card.currencyCode)}`}</Badge>
            </Show>
          </Row>
        </Stack>
        <Show when={title.length > 0}>
          <Stack gap={1}>
            <Text weight="semibold" size="sm">Title Sponsors</Text>
            {title.map((sponsor) => <DashboardSponsorTile key={sponsor.id} sponsor={sponsor} />)}
          </Stack>
        </Show>
        <Show when={associate.length > 0}>
          <Stack gap={1}>
            <Text weight="semibold" size="sm">Associate Sponsors</Text>
            {associate.map((sponsor) => <DashboardSponsorTile key={sponsor.id} sponsor={sponsor} />)}
          </Stack>
        </Show>
        <DashboardLink id={`lnkDashboardChecklist${String(card.id)}`} feature="/checklist" to={`/checklist?eventId=${String(card.id)}`}>
          {card.checklistTotal === 0
            ? <Text tone="muted" size="sm">No Checklist Yet - Add Tasks</Text>
            : <ProgressBar label={`Checklist: ${String(card.checklistDone)} Of ${String(card.checklistTotal)} Done`} value={checklistPercent(card)} showValue tone="success" />}
        </DashboardLink>
        <Show when={card.speakers.length > 0}>
          <Stack gap={1}>
            <Text weight="semibold" size="sm">Speakers</Text>
            {card.speakers.map((speaker) => <DashboardSpeakerTile key={speaker.id} speaker={speaker} />)}
          </Stack>
        </Show>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
