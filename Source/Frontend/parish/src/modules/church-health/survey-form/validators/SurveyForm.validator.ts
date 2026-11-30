import { z } from 'zod'
import type { SurveyFormQuestion } from '../types/SurveyForm.types'

/** The column size of Parish.SurveyAnswer.AnswerText (script 103) and the rule of `SurveyAnswerDTOValidator`; the API is authoritative. */
export const SURVEY_ANSWER_LIMITS = Object.freeze({ text: 1000 } as const)

/** The field types of a question (the API's `SurveyFieldType`). */
export const SURVEY_FORM_FIELD_TYPE = Object.freeze({ text: 1, single: 2, multiple: 3 } as const)

/** The texts of the form rules (the same as the API, `ParishMessages`, where the API has one). */
export const SURVEY_ANSWER_MESSAGES = Object.freeze({
  answerRequired: 'Answer Is Required.',
  answerTooLong: 'Answer Must Be 1000 Characters Or Fewer.',
  noAnswer: 'Answer At Least One Question.',
} as const)

/**
 * The schema of the answers of one survey: a required question needs an answer of its type, a text answer is within its column, and at least one question is
 * answered. A preview of the server: the procedure also checks that each option belongs to its question and that the caller answers once.
 */
export const surveyAnswerSchema = (questions: SurveyFormQuestion[]) =>
  z
    .object({
      text: z.record(z.string(), z.string()),
      single: z.record(z.string(), z.string()),
      multiple: z.record(z.string(), z.array(z.string())),
    })
    .superRefine((v, ctx) => {
      let answered = 0
      questions.forEach((question) => {
        const key = String(question.id)
        if (question.fieldType === SURVEY_FORM_FIELD_TYPE.text) {
          const value = (v.text[key] ?? '').trim()
          if (value.length > SURVEY_ANSWER_LIMITS.text) ctx.addIssue({ code: 'custom', path: ['text', key], message: SURVEY_ANSWER_MESSAGES.answerTooLong })
          if (value !== '') answered += 1
          else if (question.isRequired) ctx.addIssue({ code: 'custom', path: ['text', key], message: SURVEY_ANSWER_MESSAGES.answerRequired })
        } else if (question.fieldType === SURVEY_FORM_FIELD_TYPE.single) {
          if ((v.single[key] ?? '') !== '') answered += 1
          else if (question.isRequired) ctx.addIssue({ code: 'custom', path: ['single', key], message: SURVEY_ANSWER_MESSAGES.answerRequired })
        } else if ((v.multiple[key] ?? []).length > 0) answered += 1
        else if (question.isRequired) ctx.addIssue({ code: 'custom', path: ['multiple', key], message: SURVEY_ANSWER_MESSAGES.answerRequired })
      })
      if (answered === 0 && questions.length > 0) ctx.addIssue({ code: 'custom', path: ['text'], message: SURVEY_ANSWER_MESSAGES.noAnswer })
    })
