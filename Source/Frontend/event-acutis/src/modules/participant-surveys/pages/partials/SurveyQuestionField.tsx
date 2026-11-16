import type { Control } from 'react-hook-form'
import { FormCheckboxGroup, FormRadioGroup, FormTextarea } from '@app/components/form'
import type { SurveyFormValues, SurveyQuestion } from '../../types/ParticipantSurvey.types'
import { toAnswerOptions } from '../../utils/participantSurveyUtils'
import { SURVEY_ANSWER_LIMITS, SURVEY_QUESTION_TYPE } from '../../validators/ParticipantSurvey.validator'

export interface SurveyQuestionFieldProps {
  control: Control<SurveyFormValues>
  /** The position of the question in the survey, from 0 (the answers are in the same order). */
  index: number
  question: SurveyQuestion
  /** True once the survey is answered: the control is read only. */
  readOnly: boolean
}

/** The control of one question of the survey: a text box (text), a radio group (single choice) or a checkbox group (multiple choice). */
export function SurveyQuestionField({ control, index, question, readOnly }: SurveyQuestionFieldProps) {
  //#region Render
  if (question.questionType === SURVEY_QUESTION_TYPE.text) {
    return (
      <FormTextarea
        control={control}
        id={`txtaSurveyAnswer${String(question.id)}`}
        name={`answers.${index}.text`}
        label={question.text}
        required={question.isRequired}
        autoFocus={index === 0 && !readOnly}
        placeholder="Enter your answer"
        rows={3}
        maxLength={SURVEY_ANSWER_LIMITS.answerText}
        showCount
        disabled={readOnly}
      />
    )
  }
  if (question.questionType === SURVEY_QUESTION_TYPE.single) {
    return <FormRadioGroup control={control} id={`rdoSurveyAnswer${String(question.id)}`} name={`answers.${index}.single`} legend={question.text} required={question.isRequired} options={toAnswerOptions(question.options, readOnly)} />
  }
  return <FormCheckboxGroup control={control} id={`chkSurveyAnswer${String(question.id)}`} name={`answers.${index}.multiple`} legend={question.text} required={question.isRequired} options={toAnswerOptions(question.options, readOnly)} />
  //#endregion
}
