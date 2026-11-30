import { z } from 'zod'
import type { EvaluationQuestion } from '../types/Evaluation.types'

/** The limits of an evaluation answer (`SurveyLimits` of the Event API, script 102); the API validator is authoritative. */
export const EVALUATION_FIELD_LIMITS = Object.freeze({
  answerText: 1000,
} as const)

/** The question types of the API: 1 Text, 2 Single Choice, 3 Multiple Choice. */
export const EVALUATION_QUESTION_TYPE = Object.freeze({ text: 1, single: 2, multiple: 3 } as const)

/** The texts of the form rules: the same as the API validator. */
export const EVALUATION_MESSAGES = Object.freeze({
  answerTooLong: 'An Answer Must Be At Most 1000 Characters.',
  required: 'Answer Every Required Question.',
  optionInvalid: 'An Answer Is Not One Of The Allowed Options.',
} as const)

/**
 * The rules of the evaluation answer form, a preview of the API validator with the same texts: a required question is answered, a text answer is
 * at most 1000 characters, a single choice is one option of its question and every multiple choice is an option of its question. The error sits
 * on the field of the question (`text`, `single` or `multiple`).
 */
export const evaluationSchema = (questions: readonly EvaluationQuestion[]) =>
  z
    .object({
      answers: z.array(z.object({ questionId: z.number(), single: z.string(), multiple: z.array(z.string()), text: z.string() })),
    })
    .superRefine((value, ctx) => {
      questions.forEach((question, index) => {
        const answer = value.answers[index]
        if (!answer) return
        const allowed = question.options.map((option) => String(option.id))
        if (question.questionType === EVALUATION_QUESTION_TYPE.text) {
          const text = answer.text.trim()
          if (text === '' && question.isRequired) ctx.addIssue({ code: 'custom', path: ['answers', index, 'text'], message: EVALUATION_MESSAGES.required })
          else if (answer.text.length > EVALUATION_FIELD_LIMITS.answerText) ctx.addIssue({ code: 'custom', path: ['answers', index, 'text'], message: EVALUATION_MESSAGES.answerTooLong })
        } else if (question.questionType === EVALUATION_QUESTION_TYPE.single) {
          if (answer.single === '' && question.isRequired) ctx.addIssue({ code: 'custom', path: ['answers', index, 'single'], message: EVALUATION_MESSAGES.required })
          else if (answer.single !== '' && !allowed.includes(answer.single)) ctx.addIssue({ code: 'custom', path: ['answers', index, 'single'], message: EVALUATION_MESSAGES.optionInvalid })
        } else {
          if (answer.multiple.length === 0 && question.isRequired) ctx.addIssue({ code: 'custom', path: ['answers', index, 'multiple'], message: EVALUATION_MESSAGES.required })
          else if (answer.multiple.some((optionId) => !allowed.includes(optionId))) ctx.addIssue({ code: 'custom', path: ['answers', index, 'multiple'], message: EVALUATION_MESSAGES.optionInvalid })
        }
      })
    })
