import { useMemo, useState } from 'react'
import { CheckCircle2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote } from '@app/components/form'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { AttendeeFields } from '../../components/AttendeeFields'
import { useSaveBooking } from '../../hooks/useBookings'
import type { BookingFormValues, BookingProfile, BookingState, CheckoutLine, PricePreview, RegistrationQuestion } from '../../types/Booking.types'
import { toBookingInput, toCheckoutValues } from '../../utils/bookingUtils'
import { landingPath } from '@modules/public-events'
import { attendeesSchema } from '../../validators/Booking.validator'
import { OrderSummary } from './OrderSummary'

export interface CheckoutFormProps {
  eventId: number
  lines: readonly CheckoutLine[]
  /** The name of every line's ticket, in the order of the lines. */
  ticketNames: readonly string[]
  /** The server price of every line, in the order of the lines. */
  previews: readonly (PricePreview | undefined)[]
  questions: readonly RegistrationQuestion[]
  /** The answers given on the landing page, by the question id as text: they fill the first attendee. */
  answers: Readonly<Record<string, string>>
  /** The profile of the participant: the first attendee is pre-filled from it. */
  profile: BookingProfile | undefined
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The checkout form: one attendee block per ticket bought (names, e-mail and the answers to the event's questions) and the order summary. Complete
 * Registration sends only the ticket lines and the attendees; the server prices the order. A booked order opens the confirmation.
 */
export function CheckoutForm({ eventId, lines, ticketNames, previews, questions, answers, profile, pageTitle }: CheckoutFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const save = useSaveBooking()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => attendeesSchema(questions), [questions])
  const defaults = useMemo(() => toCheckoutValues(lines, ticketNames, questions, profile, answers), [lines, ticketNames, questions, profile, answers])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<BookingFormValues>({ resolver: zodResolver(schema), defaultValues: defaults })
  //#endregion

  //#region Handlers
  const onValid = async (values: BookingFormValues) => {
    setFormError(undefined)
    try {
      const result = await save.mutateAsync({ eventId, input: toBookingInput(lines, values, questions) })
      notify.result(pageTitle, result)
      const state: BookingState = { id: result.data.id }
      void navigate('/booking-confirmation', { state, replace: true })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<BookingFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formCheckout" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtCheckoutRequiredNote" />
      {defaults.attendees.map((attendee, index) => (
        <AttendeeFields key={`${String(attendee.ticketId)}-${String(index)}`} control={control} index={index} ticketName={attendee.ticketName} questions={questions} autoFocus={index === 0} />
      ))}
      <OrderSummary
        lines={lines}
        previews={previews}
        ticketNames={ticketNames}
        footer={(
          <FormActions variant="footer">
            <Button startIcon={<Icon as={CheckCircle2} />} id="btnCompleteRegistration" type="submit" variant="primary" loading={isSubmitting}>Complete Registration</Button>
            <Button startIcon={<Icon as={X} />} id="btnCancelCheckout" variant="outline" onClick={() => { void navigate(landingPath(eventId)) }} disabled={isSubmitting}>Cancel</Button>
          </FormActions>
        )}
      />
    </Form>
  )
  //#endregion
}
