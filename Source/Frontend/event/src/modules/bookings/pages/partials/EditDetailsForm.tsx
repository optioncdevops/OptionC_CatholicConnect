import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote } from '@app/components/form'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { AttendeeFields } from '../../components/AttendeeFields'
import { useUpdateAttendees } from '../../hooks/useBookings'
import type { BookingDetail, BookingFormValues, BookingState } from '../../types/Booking.types'
import { toAttendeesInput, toEditValues } from '../../utils/bookingUtils'
import { attendeesSchema } from '../../validators/Booking.validator'

export interface EditDetailsFormProps {
  booking: BookingDetail
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The Edit My Details form: every attendee of the booking with the name, e-mail and answers to edit; tickets and amounts are not part of it. A saved
 * change returns to the booking. The API checks every rule again (the event must not be Completed).
 */
export function EditDetailsForm({ booking, pageTitle }: EditDetailsFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const update = useUpdateAttendees()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => attendeesSchema(booking.questions), [booking.questions])
  const defaults = useMemo(() => toEditValues(booking), [booking])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<BookingFormValues>({ resolver: zodResolver(schema), defaultValues: defaults })
  //#endregion

  //#region Functions
  const goToBooking = () => {
    const state: BookingState = { id: booking.id }
    void navigate('/booking-confirmation', { state })
  }
  //#endregion

  //#region Handlers
  const onValid = async (values: BookingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync({ id: booking.id, input: toAttendeesInput(values, booking.questions) }))
      goToBooking()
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
    <Form id="formEditMyDetails" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtEditMyDetailsRequiredNote" />
      {defaults.attendees.map((attendee, index) => (
        <AttendeeFields key={attendee.attendeeId} control={control} index={index} ticketName={attendee.ticketName} questions={booking.questions} autoFocus={index === 0}
          footer={index === defaults.attendees.length - 1 ? (
            <FormActions variant="footer">
              <Button startIcon={<Icon as={Save} />} id="btnSaveEditMyDetails" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
              <Button startIcon={<Icon as={X} />} id="btnCancelEditMyDetails" variant="outline" onClick={goToBooking} disabled={isSubmitting}>Cancel</Button>
            </FormActions>
          ) : undefined}
         />
      ))}
    </Form>
  )
  //#endregion
}
