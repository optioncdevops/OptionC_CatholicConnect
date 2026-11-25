import { CreditCard, Eye, Heart, Share2 } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, ImagePreview, ProgressBar, SecondaryCard } from '@app/components/ui'
import { formatMoney } from '@app/utilities/money'
import { idToText } from '@app/utilities/valueConvert'
import { DonorEventImageTile } from '../../components/DonorEventImageTile'
import type { DonorEventCard } from '../../types/DonorEvent.types'
import { percentLabel, raisedPercent } from '../../utils/donorEventUtils'
import { eventStatusLabel, eventStatusTone } from '../../utils/eventUtils'

interface DonorEventCardTileProps {
  event: DonorEventCard
  /** True while Interested of this card is being saved. */
  interestedLoading: boolean
  onView: (event: DonorEventCard) => void
  onDonate: (event: DonorEventCard) => void
  onInterested: (event: DonorEventCard) => void
  /** The event is in the donor's wishlist: the heart of Interested is filled. */
  inWishlist: boolean
  onShare: (event: DonorEventCard) => void
}

/**
 * One event card (legacy `events.js` card): the first image, the status, the name and description, Goal, and Raised with its percentage and bar
 * when the event shows it; View, Donate (only when the organisation can take the payment), Interested and Share.
 */
export function DonorEventCardTile({ event, interestedLoading, inWishlist, onView, onDonate, onInterested, onShare }: DonorEventCardTileProps) {
  //#region Functions
  const key = idToText(event.eventId)
  const percent = raisedPercent(event)
  //#endregion

  //#region Render
  return (
    <SecondaryCard id={`cardEvent${key}`} title={event.eventName} actions={<Badge tone={eventStatusTone(event.statusId)}>{eventStatusLabel(event.statusId)}</Badge>}>
      <Stack gap={3}>
        {event.firstImageId === null
          ? <ImagePreview id={`imgDonorEvent${key}None`} alt="No Image Available" />
          : <DonorEventImageTile eventId={event.eventId} imageId={event.firstImageId} caption={event.eventName} />}
        <Text id={`txtEventDescription${key}`} tone="muted">{event.description || '-'}</Text>
        <Text id={`txtEventGoal${key}`} weight="semibold">{`Goal: ${formatMoney(event.goalAmount)}`}</Text>
        <Show when={event.isRaisedShown}>
          <Stack gap={1}>
            <Row justify="between">
              <Text id={`txtEventRaised${key}`}>{`Raised: ${formatMoney(event.raisedAmount)}`}</Text>
              <Text id={`txtEventPercent${key}`} tone="muted">{percentLabel(percent)}</Text>
            </Row>
            <ProgressBar value={percent} label="Raised" tone="success" />
          </Stack>
        </Show>
        <Row gap={2} wrap>
          <Button id={`btnViewEvent${key}`} size="sm" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { onView(event) }}>View</Button>
          <Show when={event.canPay}>
            <Button id={`btnDonateEvent${key}`} size="sm" variant="primary" startIcon={<Icon as={CreditCard} />} onClick={() => { onDonate(event) }}>Donate</Button>
          </Show>
          <Button id={`btnInterestedEvent${key}`} size="sm" variant="secondary" startIcon={<Icon as={Heart} filled={inWishlist} />} loading={interestedLoading} onClick={() => { onInterested(event) }}>Interested</Button>
          <Button id={`btnShareEvent${key}`} size="sm" variant="ghost" startIcon={<Icon as={Share2} />} onClick={() => { onShare(event) }}>Share</Button>
        </Row>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
