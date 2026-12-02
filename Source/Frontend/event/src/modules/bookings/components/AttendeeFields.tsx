import type { ReactNode } from 'react'
import type { Control } from 'react-hook-form'
import { FormGrid, FormNativeSelect, FormRadioGroup, FormSection, FormSpan, FormTextField } from '@app/components/form'
import type { BookingFormValues, RegistrationQuestion } from '../types/Booking.types'
import { toQuestionOptions } from '../utils/bookingUtils'
import { BOOKING_FIELD_LIMITS, BOOKING_QUESTION_TYPE } from '../validators/Booking.validator'

export interface AttendeeFieldsProps {
  /** The last part of this attendee's card: the Save bar of the page when this is the last attendee (rule F-21). */
  footer?: ReactNode
  control: Control<BookingFormValues>
  /** The place of the attendee in the form, from 0; its ids and heading are numbered from 1. */
  index: number
  /** The name of the attendee's ticket, or blank. */
  ticketName: string
  /** The questions of the event's registration form, in their order; the answers follow the same order. */
  questions: readonly RegistrationQuestion[]
  /** True for the first control of the whole form. */
  autoFocus?: boolean
}

/**
 * One attendee of a booking: first name, last name, optional e-mail and one control per registration question (text, radio buttons, dropdown or date,
 * per the question's input type). Used by the checkout and by Edit My Details.
 */
export function AttendeeFields({ control, index, ticketName, questions, autoFocus, footer }: AttendeeFieldsProps) {
  //#region Render
  const number = index + 1
  const prefix = `Attendee${String(number)}`
  const title = ticketName === '' ? `Attendee ${String(number)}` : `Attendee ${String(number)} (${ticketName})`
  return (
    <FormSection id={`section${prefix}`} title={title} footer={footer}>
      <FormGrid>
        <FormTextField control={control} id={`txt${prefix}FirstName`} name={`attendees.${index}.firstName`} label="First Name" required autoFocus={autoFocus} placeholder="Enter first name" maxLength={BOOKING_FIELD_LIMITS.name} />
        <FormTextField control={control} id={`txt${prefix}LastName`} name={`attendees.${index}.lastName`} label="Last Name" required placeholder="Enter last name" maxLength={BOOKING_FIELD_LIMITS.name} />
        <FormSpan>
          <FormTextField control={control} id={`txt${prefix}Email`} name={`attendees.${index}.email`} label="Email" type="email" placeholder="Enter email" maxLength={BOOKING_FIELD_LIMITS.email} />
        </FormSpan>
        {questions.map((question, questionIndex) => {
          const name = `attendees.${index}.answers.${questionIndex}` as const
          const id = String(question.id)
          if (question.inputType === BOOKING_QUESTION_TYPE.radio) {
            return (
              <FormSpan key={question.id}>
                <FormRadioGroup control={control} id={`rdo${prefix}Question${id}`} name={name} legend={question.label} required={question.isRequired} inline options={toQuestionOptions(question)} />
              </FormSpan>
            )
          }
          if (question.inputType === BOOKING_QUESTION_TYPE.dropdown) {
            return <FormNativeSelect key={question.id} control={control} id={`ddl${prefix}Question${id}`} name={name} label={question.label} required={question.isRequired} placeholder="Select answer" options={toQuestionOptions(question)} />
          }
          if (question.inputType === BOOKING_QUESTION_TYPE.date) {
            return <FormTextField key={question.id} control={control} id={`dtp${prefix}Question${id}`} name={name} label={question.label} type="date" required={question.isRequired} placeholder="Select date" />
          }
          if (question.inputType === BOOKING_QUESTION_TYPE.email) {
            return <FormTextField key={question.id} control={control} id={`txt${prefix}Question${id}`} name={name} label={question.label} type="email" required={question.isRequired} placeholder="Enter email" maxLength={BOOKING_FIELD_LIMITS.answer} />
          }
          if (question.inputType === BOOKING_QUESTION_TYPE.phone) {
            return <FormTextField key={question.id} control={control} id={`txt${prefix}Question${id}`} name={name} label={question.label} type="tel" required={question.isRequired} placeholder="Enter phone number" maxLength={BOOKING_FIELD_LIMITS.answer} />
          }
          if (question.inputType === BOOKING_QUESTION_TYPE.number) {
            return <FormTextField key={question.id} control={control} id={`txt${prefix}Question${id}`} name={name} label={question.label} inputMode="decimal" required={question.isRequired} placeholder="Enter number" maxLength={BOOKING_FIELD_LIMITS.answer} />
          }
          return <FormTextField key={question.id} control={control} id={`txt${prefix}Question${id}`} name={name} label={question.label} required={question.isRequired} placeholder="Enter answer" maxLength={BOOKING_FIELD_LIMITS.answer} />
        })}
      </FormGrid>
    </FormSection>
  )
  //#endregion
}
