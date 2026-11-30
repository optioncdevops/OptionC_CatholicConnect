import type { Control } from 'react-hook-form'
import { FormCheckboxGroup, FormRadioGroup, FormTextarea } from '@app/components/form'
import type { EvaluationFormValues, EvaluationQuestion } from '../../types/Evaluation.types'
import { toAnswerOptions } from '../../utils/evaluationUtils'
import { EVALUATION_FIELD_LIMITS, EVALUATION_QUESTION_TYPE } from '../../validators/Evaluation.validator'

export interface EvaluationQuestionFieldProps {
  control: Control<EvaluationFormValues>
  /** The position of the question in the form, from 0 (the answers are in the same order). */
  index: number
  question: EvaluationQuestion
  /** False for a Read Only role: the control is read only. */
  canChange: boolean
}

/** The control of one question of the evaluation form: a text box (text), a radio group (single choice) or a checkbox group (multiple choice). */
export function EvaluationQuestionField({ control, index, question, canChange }: EvaluationQuestionFieldProps) {
  //#region Render
  if (question.questionType === EVALUATION_QUESTION_TYPE.text) {
    return (
      <FormTextarea
        control={control}
        id={`txtaEvaluationAnswer${String(question.id)}`}
        name={`answers.${index}.text`}
        label={question.text}
        required={question.isRequired}
        autoFocus={index === 0}
        placeholder="Enter your answer"
        rows={3}
        maxLength={EVALUATION_FIELD_LIMITS.answerText}
        showCount
        disabled={!canChange}
      />
    )
  }
  if (question.questionType === EVALUATION_QUESTION_TYPE.single) {
    return <FormRadioGroup control={control} id={`rdoEvaluationAnswer${String(question.id)}`} name={`answers.${index}.single`} legend={question.text} required={question.isRequired} options={toAnswerOptions(question.options, !canChange)} />
  }
  return <FormCheckboxGroup control={control} id={`chkEvaluationAnswer${String(question.id)}`} name={`answers.${index}.multiple`} legend={question.text} required={question.isRequired} options={toAnswerOptions(question.options, !canChange)} />
  //#endregion
}
