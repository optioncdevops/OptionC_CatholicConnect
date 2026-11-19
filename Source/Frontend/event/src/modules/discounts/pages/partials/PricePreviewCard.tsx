import { useState } from 'react'
import { Calculator } from 'lucide-react'
import { notify } from '@app/components/feedback'
import { Select, TextField } from '@app/components/form'
import { Fact, Grid, Row, Show, Stack } from '@app/components/layout'
import { Button, PrimaryCard, Icon } from '@app/components/ui'
import { formatAmount } from '@app/utilities/format'
import { useDiscountTickets, usePricePreview } from '../../hooks/useDiscounts'
import type { PricePreview } from '../../types/Discount.types'
import { toDiscountTicketOptions, toPreviewQuantity, toPreviewQuery } from '../../utils/discountUtils'
import { DISCOUNT_FIELD_LIMITS, validatePricePreview, type PricePreviewProblems } from '../../validators/Discount.validator'

export interface PricePreviewCardProps {
  eventId: number
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * The staff price preview of an order: the ticket and the quantity are chosen, the API computes the amount, the discount and the total (the discounts
 * valid today, the order's ticket numbers being 1 to the quantity). Nothing is saved. The API checks the quantity against the tickets per order.
 */
export function PricePreviewCard({ eventId, pageTitle }: PricePreviewCardProps) {
  //#region Hooks
  const tickets = useDiscountTickets(eventId)
  const preview = usePricePreview()
  //#endregion

  //#region States
  const [ticketId, setTicketId] = useState<string | null>(null)
  const [quantityText, setQuantityText] = useState('')
  const [problems, setProblems] = useState<PricePreviewProblems>({})
  const [shown, setShown] = useState<PricePreview>()
  //#endregion

  //#region Handlers
  const onPreview = () => {
    const quantity = toPreviewQuantity(quantityText)
    const found = validatePricePreview(ticketId, quantity)
    setProblems(found)
    const query = quantity === undefined ? undefined : toPreviewQuery(eventId, ticketId, quantity)
    if (found.ticket ?? found.quantity) {
      notify.error(pageTitle, [found.ticket, found.quantity].filter((message): message is string => message !== undefined))
      return
    }
    if (!query) return
    preview.mutate(query, {
      onSuccess: (result) => { setShown(result.data) },
      onError: (e) => { setShown(undefined); notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Price Preview" description="See what an order costs with the discounts that apply today. Only paid tickets can be previewed.">
      <Stack gap={4}>
        <Grid cols={3}>
          <Select
            id="ddlPreviewTicket"
            label="Ticket"
            placeholder="Select ticket"
            value={ticketId}
            clearable={false}
            options={toDiscountTicketOptions(tickets.data)}
            loading={tickets.isFetching}
            error={problems.ticket}
            onChange={setTicketId}
          />
          <TextField
            id="txtPreviewQuantity"
            label="Quantity"
            type="number"
            placeholder="Enter quantity"
            min={DISCOUNT_FIELD_LIMITS.previewQuantityMin}
            max={DISCOUNT_FIELD_LIMITS.previewQuantityMax}
            step={DISCOUNT_FIELD_LIMITS.previewQuantityStep}
            value={quantityText}
            error={problems.quantity}
            onChange={(e) => { setQuantityText(e.target.value) }}
          />
        </Grid>
        <Row>
          <Button id="btnPreviewPrice" variant="outline" startIcon={<Icon as={Calculator} />} loading={preview.isPending} onClick={onPreview}>Preview Price</Button>
        </Row>
        <Show when={shown}>
          <Grid cols={4}>
            <Fact id="txtPreviewTicket" label="Ticket" value={shown?.ticketName} />
            <Fact id="txtPreviewTicketAmount" label="Ticket Amount" value={shown ? formatAmount(shown.ticketAmount) : ''} />
            <Fact id="txtPreviewDiscountAmount" label="Discount Amount" value={shown ? formatAmount(shown.discountAmount) : ''} />
            <Fact id="txtPreviewTotalAmount" label="Total Amount" value={shown ? formatAmount(shown.totalAmount) : ''} />
            <Fact id="txtPreviewDiscountCodes" label="Discount Codes" value={shown?.discountCodes} />
          </Grid>
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
