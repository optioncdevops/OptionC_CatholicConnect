import { useMemo, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRadioGroup, FormNativeSelect, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { Fact, Show } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDateTime, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useEventCurrency, useUnsavedChangesGuard } from '@modules/event-context'
import { useCreateTicket, useUpdateTicket } from '../../hooks/useTickets'
import type { Ticket, TicketFormValues, TicketPage, TicketType } from '../../types/Ticket.types'
import { TICKET_PRICING_CHOICES, emptyTicket, ticketListPath, toFormValues, toInput, toTicketTypeOptions } from '../../utils/ticketUtils'
import { TICKET_FIELD_LIMITS, TICKET_PRICING, ticketSchema, ticketWarnings } from '../../validators/Ticket.validator'

export interface TicketFormProps {
  eventId: number
  /** The event header of the list answer: the end of the event bounds the sales dates, the time zone is named in the hint. */
  event: TicketPage
  /** The places of the event the other tickets leave for this ticket: the participants minus the other limited quantities, never below 0. */
  placesLeft: number
  /** The ticket to edit; undefined for an add. */
  ticket?: Ticket
  /** The ticket types of the parish. */
  types: TicketType[]
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The ticket form, one for an add and an edit: the ticket type, Free or Paid with the price, the available quantity (0 is unlimited), the
 * description, the sales period in the time zone of the event and the tickets per order. A saved ticket returns to the list. The API checks every
 * rule again (one ticket per type, the sales end in the future and not after the end of the event, the quantities against the participants).
 */
export function TicketForm({ eventId, event, placesLeft, ticket, types, canChange, pageTitle }: TicketFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateTicket()
  const update = useUpdateTicket()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<TicketFormValues>({
    resolver: zodResolver(ticketSchema),
    defaultValues: ticket ? toFormValues(ticket) : emptyTicket(event),
  })
  const [pricing, quantity, salesEndDate, salesEndTime] = useWatch({ control, name: ['isPaid', 'quantity', 'salesEndDate', 'salesEndTime'] })
  const isPaid = pricing === TICKET_PRICING.paid
  //#endregion

  //#region Functions
  const pricingOptions = useMemo(() => TICKET_PRICING_CHOICES.map((option) => ({ ...option, disabled: !canChange })), [canChange])
  const currency = useEventCurrency(eventId)
  const goToList = () => { void navigate(ticketListPath(eventId)) }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  const warnings = ticketWarnings({ quantity, salesEndDate, salesEndTime }, event, placesLeft)
  //#endregion

  //#region Handlers
  const onValid = async (values: TicketFormValues) => {
    setFormError(undefined)
    try {
      if (ticket) notify.result(pageTitle, await update.mutateAsync({ eventId, id: ticket.id, input: toInput(values) }))
      else notify.result(pageTitle, await create.mutateAsync({ eventId, input: toInput(values) }))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<TicketFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formTicket" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtTicketRequiredNote" />
      <FormSection id="sectionTicketEvent" title="Event">
        <FormGrid cols={4}>
          <Fact id="txtTicketEventEnds" label="Event Ends" value={formatDateTime(`${event.eventEndDate}T${event.eventEndTime}`)} />
          <Fact id="txtTicketEventTimeZone" label="Time Zone" value={event.timeZoneId} />
          <Fact id="txtTicketEventParticipants" label="Number Of Participants" value={String(event.numberOfParticipants)} />
          <Fact id="txtTicketPlacesLeft" label="Places Left For This Ticket" value={String(placesLeft)} />
        </FormGrid>
      </FormSection>
      <FormSection id="sectionTicket" title="Ticket">
        <FormGrid cols={4}>
          <FormNativeSelect control={control} id="ddlTicketType" name="ticketTypeId" label="Ticket Type" required autoFocus placeholder="Select ticket type" options={toTicketTypeOptions(types)} disabled={!canChange} />
          <FormRadioGroup control={control} id="rdoTicketPricing" name="isPaid" legend="Free Or Paid" required inline options={pricingOptions} />
          <Show when={isPaid}>
            <FormTextField
              control={control}
              id="txtTicketPrice"
              name="price"
              label="Ticket Price"
              type="number"
              required
              placeholder="Enter ticket price"
              endSymbol={currency}
              min={TICKET_FIELD_LIMITS.priceMin}
              max={TICKET_FIELD_LIMITS.priceMax}
              step={TICKET_FIELD_LIMITS.priceStep}
              disabled={!canChange}
            />
          </Show>
          <FormTextField
            control={control}
            id="txtTicketQuantity"
            name="quantity"
            label="Available Quantity"
            type="number"
            required
            placeholder="Enter available quantity"
            hint={`Zero is unlimited. The event has ${String(event.numberOfParticipants)} participants, ${String(placesLeft)} left for this ticket.`}
            min={TICKET_FIELD_LIMITS.quantityMin}
            max={TICKET_FIELD_LIMITS.quantityMax}
            step={TICKET_FIELD_LIMITS.quantityStep}
            disabled={!canChange}
          />
          <FormSpan>
            <FormTextarea control={control} id="txtaTicketDescription" name="description" label="Description" placeholder="Enter description" maxLength={TICKET_FIELD_LIMITS.description} showCount rows={3} disabled={!canChange} />
          </FormSpan>
        </FormGrid>
      </FormSection>

      <FormSection id="sectionTicketSales" title="Sales Period">
        <FormGrid cols={4}>
          <FormTextField control={control} id="dtpTicketSalesStartDate" name="salesStartDate" label="Sales Start Date" type="date" required placeholder="Select sales start date" min={ticket ? undefined : todayIsoDate()} max={event.eventEndDate} disabled={!canChange} />
          <FormTextField control={control} id="dtpTicketSalesStartTime" name="salesStartTime" label="Sales Start Time" type="time" required placeholder="Select sales start time" disabled={!canChange} />
          <FormTextField control={control} id="dtpTicketSalesEndDate" name="salesEndDate" label="Sales End Date" type="date" required placeholder="Select sales end date" min={todayIsoDate()} max={event.eventEndDate} disabled={!canChange} />
          <FormTextField control={control} id="dtpTicketSalesEndTime" name="salesEndTime" label="Sales End Time" type="time" required placeholder="Select sales end time" disabled={!canChange} />
        </FormGrid>
      </FormSection>

      <Show when={warnings.length > 0}>
        <Alert tone="warning" title="Check The Ticket">{warnings.join(' ')}</Alert>
      </Show>

      <FormSection id="sectionTicketOrder" title="Tickets Per Order">
        <FormGrid>
          <FormTextField
            control={control}
            id="txtTicketMinPerOrder"
            name="minPerOrder"
            label="Minimum Tickets Per Order"
            type="number"
            required
            placeholder="Enter minimum tickets per order"
            min={TICKET_FIELD_LIMITS.perOrderMin}
            max={TICKET_FIELD_LIMITS.perOrderMax}
            step={TICKET_FIELD_LIMITS.perOrderStep}
            disabled={!canChange}
          />
          <FormTextField
            control={control}
            id="txtTicketMaxPerOrder"
            name="maxPerOrder"
            label="Maximum Tickets Per Order"
            type="number"
            required
            placeholder="Enter maximum tickets per order"
            min={TICKET_FIELD_LIMITS.perOrderMin}
            max={TICKET_FIELD_LIMITS.perOrderMax}
            step={TICKET_FIELD_LIMITS.perOrderStep}
            disabled={!canChange}
          />
        </FormGrid>
      </FormSection>

      <FormActions>
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveTicket" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelTicket" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardTicket" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
