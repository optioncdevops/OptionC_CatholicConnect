import type { Control } from 'react-hook-form'
import { FormNativeSelect, FormRadioGroup, FormTextField } from '@app/components/form'
import { todayIsoDate } from '@app/utilities/dateFormat'
import type { AttendeeFormValues, AttendeeQuestion } from '../../types/Attendee.types'
import { answerControlId, answerName, toQuestionOptions } from '../../utils/attendeeUtils'
import { ATTENDEE_FIELD_LIMITS, ATTENDEE_QUESTION_TYPE } from '../../validators/Attendee.validator'

export interface AttendeeQuestionFieldProps {
  control: Control<AttendeeFormValues>
  question: AttendeeQuestion
  /** The position of the question in the form: the answer is `answers.{index}`. */
  index: number
  /** False for a Completed event or a Read Only role: the control is read only. */
  canChange: boolean
}

/** The control of one registration question by its type: Text (1), Radio Button (2), Dropdown (3), Date (4), Email (5), Phone (6) or Number (7). */
export function AttendeeQuestionField({ control, question, index, canChange }: AttendeeQuestionFieldProps) {
  //#region Render
  const name = answerName(index)
  if (question.inputType === ATTENDEE_QUESTION_TYPE.radio) {
    const options = toQuestionOptions(question).map((option) => ({ ...option, disabled: !canChange }))
    return <FormRadioGroup control={control} id={answerControlId('rdo', question)} name={name} legend={question.label} required={question.isRequired} inline options={options} />
  }
  if (question.inputType === ATTENDEE_QUESTION_TYPE.dropdown) {
    return <FormNativeSelect control={control} id={answerControlId('ddl', question)} name={name} label={question.label} required={question.isRequired} placeholder="Select answer" options={toQuestionOptions(question)} disabled={!canChange} />
  }
  if (question.inputType === ATTENDEE_QUESTION_TYPE.date) {
    return <FormTextField control={control} id={answerControlId('dtp', question)} name={name} label={question.label} type="date" required={question.isRequired} placeholder="Select answer" max={todayIsoDate()} disabled={!canChange} />
  }
  if (question.inputType === ATTENDEE_QUESTION_TYPE.email) {
    return <FormTextField control={control} id={answerControlId('txt', question)} name={name} label={question.label} type="email" required={question.isRequired} placeholder="Enter email" maxLength={ATTENDEE_FIELD_LIMITS.answer} disabled={!canChange} />
  }
  if (question.inputType === ATTENDEE_QUESTION_TYPE.phone) {
    return <FormTextField control={control} id={answerControlId('txt', question)} name={name} label={question.label} type="tel" required={question.isRequired} placeholder="Enter phone number" maxLength={ATTENDEE_FIELD_LIMITS.answer} disabled={!canChange} />
  }
  if (question.inputType === ATTENDEE_QUESTION_TYPE.number) {
    return <FormTextField control={control} id={answerControlId('txt', question)} name={name} label={question.label} inputMode="decimal" required={question.isRequired} placeholder="Enter number" maxLength={ATTENDEE_FIELD_LIMITS.answer} disabled={!canChange} />
  }
  return <FormTextField control={control} id={answerControlId('txt', question)} name={name} label={question.label} required={question.isRequired} placeholder="Enter answer" maxLength={ATTENDEE_FIELD_LIMITS.answer} disabled={!canChange} />
  //#endregion
}
