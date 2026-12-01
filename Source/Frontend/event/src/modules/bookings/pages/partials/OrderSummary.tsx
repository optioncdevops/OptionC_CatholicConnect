import type { ReactNode } from 'react'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { PrimaryCard } from '@app/components/ui'
import type { CheckoutLine, PricePreview } from '../../types/Booking.types'
import { amountText, sumPreviews } from '../../utils/bookingUtils'

export interface OrderSummaryProps {
  /** The last part of the card: the Complete Registration bar of the page (rule F-21). */
  footer?: ReactNode
  lines: readonly CheckoutLine[]
  /** The server price of every line, in the order of the lines. */
  previews: readonly (PricePreview | undefined)[]
  /** The name of every line's ticket, in the order of the lines. */
  ticketNames: readonly string[]
  /** The currency of the prices (ISO code), or blank. */
  currencyCode: string
}

/** A price as the summary shows it: `Free` for nothing to pay, else the amount. */
const priceText = (amount: number): string => (amount === 0 ? 'Free' : amountText(amount))

/** The order summary of the checkout: every line with its server price preview, the discounts that applied and the total to pay. */
export function OrderSummary({ footer, lines, previews, ticketNames, currencyCode }: OrderSummaryProps) {
  //#region Render
  const totals = sumPreviews(previews)
  return (
    <PrimaryCard title="Order Summary" footer={footer}>
      <Stack gap={4}>
        {lines.map((line, index) => {
          const preview = previews[index]
          return (
            <Row key={line.ticketId} justify="between" align="start" gap={4}>
              <Stack gap={1}>
                <Text id={`txtOrderLine${String(line.ticketId)}Name`} weight="medium">{`${ticketNames[index] ?? ''} x ${String(line.quantity)}`}</Text>
                <Show when={preview}>
                  <Text id={`txtOrderLine${String(line.ticketId)}Price`} size="xs" tone="muted">{preview?.unitPrice === 0 ? 'Free' : `${amountText(preview?.unitPrice ?? 0)} Each`}</Text>
                </Show>
                <Show when={preview?.discountCodes}>
                  <Text id={`txtOrderLine${String(line.ticketId)}Discount`} size="xs" tone="success">{`Discount ${preview?.discountCodes ?? ''}: -${amountText(preview?.discountAmount ?? 0)}`}</Text>
                </Show>
              </Stack>
              <Text id={`txtOrderLine${String(line.ticketId)}Total`} weight="semibold">{priceText(preview?.totalAmount ?? 0)}</Text>
            </Row>
          )
        })}
        <Row justify="between" gap={4}>
          <Text weight="semibold">Total</Text>
          <Text id="txtOrderTotal" size="lg" weight="bold">{totals.totalAmount === 0 ? 'Free' : currencyCode === '' ? amountText(totals.totalAmount) : `${amountText(totals.totalAmount)} ${currencyCode}`}</Text>
        </Row>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
