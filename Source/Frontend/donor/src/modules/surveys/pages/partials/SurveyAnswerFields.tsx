import type { Control } from 'react-hook-form'
import { FormCheckboxGroup, FormRadioGroup, FormTextField } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { Badge, SecondaryCard } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import type { AnswerQuestion, SurveyAnswerFormValues } from '../../types/Survey.types'
import { answerOptions, questionLabel } from '../../utils/surveyUtils'
import { SURVEY_FIELD_LIMITS, SURVEY_QUESTION_TYPES } from '../../validators/Survey.validator'

interface SurveyAnswerFieldsProps {
  control: Control<SurveyAnswerFormValues>
  questions: readonly AnswerQuestion[]
  /** Shows the saved answers without changing them. */
  readOnly: boolean
}

/**
 * The questions of a survey to answer or to read (legacy `donor-survey`): a text input (at most 100 characters) for a Textbox, radios for a
 * Single Choice, checkboxes for a Multiple Choice; a question the Admin removed after it was answered carries a "Removed" badge.
 */
export function SurveyAnswerFields({ control, questions, readOnly }: SurveyAnswerFieldsProps) {
  //#region Render
  return (
    <Stack gap={4}>
      {questions.map((question, index) => {
        const key = idToText(question.questionId)
        return (
          <SecondaryCard
            key={question.questionId}
            id={`cardAnswerQuestion${key}`}
            title={questionLabel(index)}
            actions={question.isRemoved ? <Badge tone="warning">Removed</Badge> : undefined}
          >
            <Stack gap={3}>
              <Text id={`txtAnswerQuestion${key}`} weight="medium">{question.questionText}</Text>
              <Show when={question.questionType === SURVEY_QUESTION_TYPES.textbox}>
                <FormTextField
                  id={`txtAnswer${key}`}
                  control={control}
                  name={`answers.${index}.answerText`}
                  label="Answer"
                  hideLabel
                  autoFocus={index === 0 && !readOnly}
                  disabled={readOnly}
                  placeholder="Enter answer"
                  maxLength={SURVEY_FIELD_LIMITS.answerText}
                />
              </Show>
              <Show when={question.questionType === SURVEY_QUESTION_TYPES.singleChoice}>
                <FormRadioGroup id={`rdoAnswer${key}`} control={control} name={`answers.${index}.optionId`} legend="Answer" hideLegend options={answerOptions(question, readOnly)} />
              </Show>
              <Show when={question.questionType === SURVEY_QUESTION_TYPES.multipleChoice}>
                <FormCheckboxGroup id={`chkAnswer${key}`} control={control} name={`answers.${index}.optionIds`} legend="Answer" hideLegend options={answerOptions(question, readOnly)} />
              </Show>
            </Stack>
          </SecondaryCard>
        )
      })}
    </Stack>
  )
  //#endregion
}
