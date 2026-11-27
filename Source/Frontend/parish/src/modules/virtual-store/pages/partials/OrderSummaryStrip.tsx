import type { ReactNode } from 'react'
import { CalendarClock, CalendarDays, Hash, MapPin, Phone, UserRound } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Icon, PrimaryCard } from '@app/components/ui'
import type { BadgeTone } from '@app/components/ui'

export interface OrderSummaryStripProps {
  /** The status of the order, as the badge shows it. */
  statusLabel: string
  statusTone: BadgeTone
  /** A second badge after the status (Paid Online). */
  extraBadge?: ReactNode
  /** Who the order is for (the office view); empty for the member's own order. */
  name?: string
  /** The phone number (the office view). */
  phone?: string | null
  /** When the order was placed, already as text. */
  placedOn: string
  /** The end of the hold, already as text; empty when the order has no hold. */
  heldUntil?: string
  /** How the order is collected or delivered, as text (Pickup or Delivery). */
  fulfilmentLabel?: string
  /** The receipt number once the order is completed. */
  receiptNumber?: string | null
}

/**
 * The summary row at the top of an order dialog: one tile for each of the status, the customer with the phone, when the order was placed, until when the stock is held, how it is collected
 * or delivered and the receipt number. The tiles share the width of the dialog, a label over its value, so the row reads like the total cards under the items.
 */
export function OrderSummaryStrip({ statusLabel, statusTone, extraBadge, name, phone, placedOn, heldUntil, fulfilmentLabel, receiptNumber }: OrderSummaryStripProps) {
  //#region Render
  return (
    <Grid cols={4} gap={4}>
      <PrimaryCard id="cardOrderStatus">
        <Stack gap={1}>
          <Text size="xs" tone="muted" weight="medium">Status</Text>
          <Row gap={2} wrap>
            <Badge tone={statusTone}>{statusLabel}</Badge>
            {extraBadge}
          </Row>
        </Stack>
      </PrimaryCard>
      <Show when={name}>
        <PrimaryCard id="cardOrderCustomer">
          <Row gap={3}>
            <Icon as={UserRound} />
            <Stack gap={1}>
              <Text id="txtOrderMember" weight="semibold">{name}</Text>
              <Show when={phone}>
                <Row gap={2}>
                  <Icon as={Phone} />
                  <Text id="txtOrderMemberContact" tone="muted">{phone}</Text>
                </Row>
              </Show>
            </Stack>
          </Row>
        </PrimaryCard>
      </Show>
      <PrimaryCard id="cardOrderPlaced">
        <Row gap={3}>
          <Icon as={CalendarDays} />
          <Fact id="txtOrderPlaced" label="Placed On" value={placedOn} />
        </Row>
      </PrimaryCard>
      <Show when={heldUntil}>
        <PrimaryCard id="cardOrderHeldUntil">
          <Row gap={3}>
            <Icon as={CalendarClock} />
            <Fact id="txtOrderExpires" label="Held Until" value={heldUntil} />
          </Row>
        </PrimaryCard>
      </Show>
      <Show when={fulfilmentLabel}>
        <PrimaryCard id="cardOrderFulfilment">
          <Row gap={3}>
            <Icon as={MapPin} />
            <Fact id="txtOrderFulfilment" label="Fulfilment" value={fulfilmentLabel} />
          </Row>
        </PrimaryCard>
      </Show>
      <Show when={receiptNumber}>
        <PrimaryCard id="cardOrderReceipt">
          <Row gap={3}>
            <Icon as={Hash} />
            <Fact id="txtOrderReceipt" label="Receipt" value={receiptNumber} />
          </Row>
        </PrimaryCard>
      </Show>
    </Grid>
  )
  //#endregion
}
