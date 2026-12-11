import type { Control } from 'react-hook-form'
import { FormCheckboxGroup, FormFileDropzone, FormRadioGroup, FormTextField, FormTextarea } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import type { ApplyFormValues, ApplyQuestion } from '../../types/Application.types'
import { answerMaxLength, isSingleChoice, questionOptions } from '../../utils/applicationUtils'
import { ANSWER_KIND, APPLY_FILE_LIMITS, APPLY_HINTS, answerKey } from '../../validators/Application.validator'

export interface ApplyQuestionFieldProps {
  control: Control<ApplyFormValues>
  question: ApplyQuestion
  /** The question's number on the form, from 1. */
  number: number
  autoFocus?: boolean
}

/**
 * One question of the job's application form, drawn by its kind: Short Text (a text field), Long Text (a text area), Yes / No and Single Choice (radio
 * buttons), Multiple Choice (check boxes), Number, Date (the date picker), File (one PDF, DOC or DOCX) or Link (an https address). The question text is the
 * poster's; its help text shows under it.
 */
export function ApplyQuestionField({ control, question, number, autoFocus }: ApplyQuestionFieldProps) {
  //#region Functions
  const key = answerKey(question.id)
  const id = `Question${String(question.id)}`
  const label = `${String(number)}. ${question.text}`
  const maxLength = answerMaxLength(question.kind)
  //#endregion

  //#region Render
  const field = (() => {
    if (isSingleChoice(question)) {
      return <FormRadioGroup control={control} id={`rdo${id}`} name={`answers.${key}.choice`} legend={label} options={questionOptions(question)} required={question.isRequired} inline={question.kind === ANSWER_KIND.yesNo} />
    }
    if (question.kind === ANSWER_KIND.multipleChoice) {
      return <FormCheckboxGroup control={control} id={`chk${id}`} name={`answers.${key}.optionIds`} legend={label} options={questionOptions(question)} required={question.isRequired} />
    }
    if (question.kind === ANSWER_KIND.file) {
      return (
        <FormFileDropzone control={control} id={`file${id}`} name={`answers.${key}.files`} label={label} hint={APPLY_HINTS.file} required={question.isRequired}
          extensions={APPLY_FILE_LIMITS.extensions} maxSizeMb={APPLY_FILE_LIMITS.maxSizeMb} />
      )
    }
    if (question.kind === ANSWER_KIND.longText) {
      return <FormTextarea control={control} id={`txta${id}`} name={`answers.${key}.text`} label={label} placeholder="Enter your answer" required={question.isRequired} maxLength={maxLength} showCount />
    }
    if (question.kind === ANSWER_KIND.date) {
      return <FormTextField control={control} id={`dtp${id}`} name={`answers.${key}.text`} label={label} type="date" placeholder="Select date" required={question.isRequired} />
    }
    const type = question.kind === ANSWER_KIND.link ? 'url' : 'text'
    const placeholder = question.kind === ANSWER_KIND.link ? 'Enter https address' : question.kind === ANSWER_KIND.number ? 'Enter number' : 'Enter your answer'
    return (
      <FormTextField control={control} id={`txt${id}`} name={`answers.${key}.text`} label={label} type={type} placeholder={placeholder} required={question.isRequired}
        maxLength={maxLength} inputMode={question.kind === ANSWER_KIND.number ? 'decimal' : undefined} autoFocus={autoFocus} />
    )
  })()
  return (
    <Stack gap={1}>
      {field}
      {question.helpText ? <Text id={`txt${id}Help`} tone="muted">{question.helpText}</Text> : null}
    </Stack>
  )
  //#endregion
}
