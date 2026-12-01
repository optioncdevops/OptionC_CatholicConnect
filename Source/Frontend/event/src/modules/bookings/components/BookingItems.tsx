import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { PrimaryCard } from '@app/components/ui'
import type { BookingItem } from '../types/Booking.types'
import { amountText } from '../utils/bookingUtils'

export interface BookingItemsProps {
  items: readonly BookingItem[]
  ticketAmount: number
  discountAmount: number
  totalAmount: number
}

/** The ticket lines of a booking with their server prices and the totals, read only (the confirmation and Edit My Details). */
export function BookingItems({ items, ticketAmount, discountAmount, totalAmount }: BookingItemsProps) {
  //#region Render
  return (
    <PrimaryCard title="Tickets">
      <Stack gap={4}>
        {items.map((item) => (
          <Row key={item.id} justify="between" align="start" gap={4}>
            <Stack gap={1}>
              <Text id={`txtBookingItem${String(item.ticketId)}Name`} weight="medium">{`${item.ticketName} x ${String(item.quantity)}`}</Text>
              <Text id={`txtBookingItem${String(item.ticketId)}Price`} size="xs" tone="muted">{`${amountText(item.unitPrice)} Each`}</Text>
              <Show when={item.discountCodes}>
                <Text id={`txtBookingItem${String(item.ticketId)}Discount`} size="xs" tone="success">{`Discount ${item.discountCodes ?? ''}: -${amountText(item.discountAmount)}`}</Text>
              </Show>
            </Stack>
            <Text id={`txtBookingItem${String(item.ticketId)}Total`} weight="semibold">{amountText(item.totalAmount)}</Text>
          </Row>
        ))}
        <Grid cols={3}>
          <Fact strongLabel id="txtBookingTicketAmount" label="Ticket Amount" value={amountText(ticketAmount)} />
          <Fact strongLabel id="txtBookingDiscountAmount" label="Discount" value={amountText(discountAmount)} />
          <Fact strongLabel id="txtBookingTotalAmount" label="Total" value={amountText(totalAmount)} />
        </Grid>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
