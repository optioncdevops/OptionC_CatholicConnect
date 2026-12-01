import { errorMessage } from '@app/api/unwrapEnvelope'
import { TextField } from '@app/components/form'
import { Fact, Grid, Heading, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, TicketStub } from '@app/components/ui'
import { PUBLIC_EVENT_LIMITS } from '../../validators/PublicEvent.validator'
import type { LinePreview, PublicTicket } from '../../types/PublicEvent.types'
import { moneyText, offerText, perOrderText, remainingText, ticketPriceText } from '../../utils/publicEventUtils'

export interface TicketRowProps {
  ticket: PublicTicket
  currencyCode: string
  /** Whether registration is open today; a closed registration sells nothing. */
  registrationOpen: boolean
  /** The typed quantity (text). */
  quantity: string
  /** The problem of the typed quantity, from the validator, or `undefined`. */
  quantityError: string | undefined
  /** The server price of this line, when it has one. */
  preview: LinePreview | undefined
  onQuantityChange: (value: string) => void
}

/** One ticket of the picker: price, what is left, the limits, the offers, the quantity and the server price of the line. */
export function TicketRow({ ticket, currencyCode, registrationOpen, quantity, quantityError, preview, onQuantityChange }: TicketRowProps) {
  //#region Functions
  const soldOut = ticket.remaining === 0
  const canBuy = registrationOpen && ticket.isOnSale && !soldOut
  const problem = quantityError ?? (preview?.error ? errorMessage(preview.error) : undefined)
  //#endregion

  //#region Render
  return (
    <TicketStub
      id={`cardTicket${String(ticket.id)}`}
      aside={(
        <>
          <Heading id={`txtTicketPrice${String(ticket.id)}`} level={2}>{ticketPriceText(ticket.isPaid, ticket.price, currencyCode)}</Heading>
          <Show when={canBuy}>
            <TextField
              id={`txtQuantity${String(ticket.id)}`}
              label="Quantity"
              type="number"
              inputMode="numeric"
              min={0}
              max={PUBLIC_EVENT_LIMITS.perOrderMax}
              placeholder="Enter quantity"
              value={quantity}
              error={problem}
              onChange={(event) => { onQuantityChange(event.target.value) }}
            />
            <Show when={preview?.data}>
              <Stack gap={1}>
                <Text id={`txtLineTotal${String(ticket.id)}`} weight="semibold">{moneyText(preview?.data?.totalAmount ?? 0, currencyCode)}</Text>
                <Show when={(preview?.data?.discountAmount ?? 0) > 0}>
                  <Text id={`txtLineDiscount${String(ticket.id)}`} tone="success" size="xs">{`Discount ${moneyText(preview?.data?.discountAmount ?? 0, currencyCode)} (${preview?.data?.discountCodes ?? ''})`}</Text>
                </Show>
              </Stack>
            </Show>
          </Show>
        </>
      )}
    >
      <Stack gap={3}>
        <Row justify="between" wrap>
          <Heading id={`txtTicketName${String(ticket.id)}`} level={2}>{ticket.name}</Heading>
          <Row gap={2} wrap>
            <Show when={soldOut}>
              <Badge tone="danger">Sold Out</Badge>
            </Show>
            <Show when={!soldOut && !ticket.isOnSale}>
              <Badge tone="warning">Not On Sale</Badge>
            </Show>
          </Row>
        </Row>
        <Show when={ticket.description}>
          <Text id={`txtTicketDescription${String(ticket.id)}`} tone="muted">{ticket.description}</Text>
        </Show>
        <Grid cols={2}>
          <Fact strongLabel id={`txtTicketRemaining${String(ticket.id)}`} label="Availability" value={remainingText(ticket.remaining)} />
          <Fact strongLabel id={`txtTicketPerOrder${String(ticket.id)}`} label="Tickets Per Order" value={perOrderText(ticket.minPerOrder, ticket.maxPerOrder)} />
        </Grid>
        <Show when={ticket.offers.length > 0}>
          <Row gap={2} wrap>
            {ticket.offers.map((offer) => (
              <Badge key={offer.code} tone="info">{offerText(offer, currencyCode)}</Badge>
            ))}
          </Row>
        </Show>
      </Stack>
    </TicketStub>
  )
  //#endregion
}
