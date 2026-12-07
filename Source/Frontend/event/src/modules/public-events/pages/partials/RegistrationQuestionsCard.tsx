import { NativeSelect, RadioGroup, TextField } from '@app/components/form'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { PrimaryCard } from '@app/components/ui'
import type { PublicRegistrationForm } from '../../types/PublicEvent.types'
import { QUESTION_TYPE, questionOptionValues } from '../../utils/publicEventUtils'

export interface RegistrationQuestionsCardProps {
  /** The registration form of the event: its title, description and extra questions. */
  form: PublicRegistrationForm
  /** What the visitor answered so far, by the question id as text. */
  answers: Readonly<Record<string, string>>
  /** The refusal of each unanswered required question, by the question id as text (shown under the control). */
  errors: Readonly<Record<string, string>>
  /** Called with a question id and its new answer. */
  onChange: (questionId: string, value: string) => void
}

/**
 * The registration questions of the event, answered on the landing page before a ticket is chosen: the extra questions the organiser added (First Name, Last Name and Email are asked at
 * the checkout). The answers travel with the order and fill the first attendee of the checkout, who can still change them. The card is left out when the event has no extra question.
 */
export function RegistrationQuestionsCard({ form, answers, errors, onChange }: RegistrationQuestionsCardProps) {
  //#region Render
  if (form.questions.length === 0) return null
  return (
    <PrimaryCard title={form.title?.trim() ? form.title : 'Registration Questions'}>
      <Stack gap={3}>
        <Show when={form.description}>
          <Text id="txtRegistrationFormDescription" tone="muted">{form.description}</Text>
        </Show>
        <Grid cols={2}>
          {form.questions.map((question) => {
            const key = String(question.id)
            const value = answers[key] ?? ''
            const error = errors[key]
            if (question.inputType === QUESTION_TYPE.radio) {
              const options = questionOptionValues(question.options).map((option) => ({ value: option, label: option }))
              return <RadioGroup key={key} id={`rdoRegistrationQuestion${key}`} name={`question${key}`} legend={question.label} required={question.isRequired} inline options={options} value={value === '' ? null : value} onChange={(next) => { onChange(key, next) }} error={error} />
            }
            if (question.inputType === QUESTION_TYPE.dropdown) {
              const options = questionOptionValues(question.options).map((option) => ({ value: option, label: option }))
              return <NativeSelect key={key} id={`ddlRegistrationQuestion${key}`} label={question.label} required={question.isRequired} placeholder="Select answer" options={options} value={value} onChange={(e) => { onChange(key, e.target.value) }} error={error} />
            }
            const type = question.inputType === QUESTION_TYPE.date ? 'date' : question.inputType === QUESTION_TYPE.email ? 'email' : question.inputType === QUESTION_TYPE.phone ? 'tel' : 'text'
            return (
              <TextField
                key={key}
                id={`txtRegistrationQuestion${key}`}
                label={question.label}
                type={type}
                inputMode={question.inputType === QUESTION_TYPE.number ? 'decimal' : undefined}
                required={question.isRequired}
                placeholder="Enter answer"
                value={value}
                onChange={(e) => { onChange(key, e.target.value) }}
                error={error}
                autoComplete="off"
              />
            )
          })}
        </Grid>
        <Text id="txtRegistrationQuestionsNote" tone="muted" size="sm">Your answers go with your order and fill the first attendee at the checkout, where you can still change them.</Text>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
