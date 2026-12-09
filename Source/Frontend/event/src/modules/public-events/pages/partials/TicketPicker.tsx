import { useState } from 'react'
import { ShoppingCart } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, EmptyState, Icon, PrimaryCard } from '@app/components/ui'
import { useParticipantSession } from '@modules/participant-session'
import { usePricePreviews } from '../../hooks/usePublicEvents'
import type { CheckoutLine, PublicTicketPage } from '../../types/PublicEvent.types'
import { moneyText, previewOf, previewTotal, quantityOf, toCheckoutLines } from '../../utils/publicEventUtils'
import { checkoutSchema, PUBLIC_EVENT_MESSAGES, validateQuantity } from '../../validators/PublicEvent.validator'
import { TicketRow } from './TicketRow'

export interface TicketPickerProps {
  /** The title of the page: the title of the invalid-order toast (rule F-11). */
  pageTitle: string
  eventId: number
  page: PublicTicketPage
  /** Called with the lines of a valid order (only tickets with a quantity above zero, at least one). */
  onCheckout: (lines: CheckoutLine[]) => void
}

/** The ticket picker: the tickets with their offers, a quantity per ticket, the server price of every line, the total and the Checkout button. */
export function TicketPicker({ pageTitle, eventId, page, onCheckout }: TicketPickerProps) {
  const signedIn = useParticipantSession((state) => state.token !== null)
  //#region States
  const [quantities, setQuantities] = useState<Record<number, string>>({})
  //#endregion

  //#region Functions
  const ticketIds = page.tickets.map((ticket) => ticket.id)
  const errorOf = (ticketId: number): string | undefined => {
    const ticket = page.tickets.find((item) => item.id === ticketId)
    const quantity = quantityOf(quantities[ticketId])
    if (!ticket) return undefined
    return quantity === undefined ? PUBLIC_EVENT_MESSAGES.quantityInvalid : validateQuantity(quantity, ticket)
  }
  const validLines = toCheckoutLines(ticketIds, quantities).filter((line) => errorOf(line.ticketId) === undefined)
  const previews = usePricePreviews(eventId, validLines)
  const paidSelected = toCheckoutLines(ticketIds, quantities).some((line) => page.tickets.some((ticket) => ticket.id === line.ticketId && ticket.isPaid))
  const paymentBlocked = paidSelected && !page.paymentReady
  //#endregion

  //#region Handlers
  const checkout = () => {
    const problems = ticketIds.map(errorOf).filter((text): text is string => text !== undefined)
    const parsed = checkoutSchema.safeParse({ eventId, lines: toCheckoutLines(ticketIds, quantities) })
    const messages = [...problems, ...(parsed.success ? [] : parsed.error.issues.map((issue) => issue.message))]
    if (messages.length > 0) {
      notify.error(pageTitle, [...new Set(messages)])
      return
    }
    onCheckout(toCheckoutLines(ticketIds, quantities))
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Tickets">
      <Show when={page.tickets.length === 0}>
        <EmptyState title="No Tickets Available" description="Tickets for this event are not on sale yet." />
      </Show>
      <Stack gap={4}>
        {page.tickets.map((ticket) => (
          <TicketRow
            key={ticket.id}
            ticket={ticket}
            currencyCode={page.currencyCode}
            registrationOpen={page.registrationOpen}
            quantity={quantities[ticket.id] ?? ''}
            quantityError={errorOf(ticket.id)}
            preview={previewOf(previews, ticket.id)}
            onQuantityChange={(value) => { setQuantities((current) => ({ ...current, [ticket.id]: value })) }}
          />
        ))}
        <Show when={page.tickets.length > 0}>
          <Row justify="between" wrap>
            <Stack gap={1}>
              <Text size="xs" tone="muted">Subtotal</Text>
              <Text id="txtOrderTotal" size="lg" weight="bold">{moneyText(previewTotal(previews), page.currencyCode)}</Text>
            </Stack>
            <Stack gap={1} align="end">
              <Button id="btnCheckout" startIcon={<Icon as={ShoppingCart} />} disabled={!page.registrationOpen || paymentBlocked} onClick={checkout}>Checkout Now</Button>
              <Show when={paymentBlocked}>
                <Text id="txtCheckoutPaymentNote" size="xs" tone="muted">Online payment is not set up for this event yet, so paid tickets cannot be checked out.</Text>
              </Show>
              <Show when={!signedIn}>
                <Text id="txtCheckoutSignInNote" size="xs" tone="muted">Next you sign in, or create a free account with your name, email and a password.</Text>
              </Show>
            </Stack>
          </Row>
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
