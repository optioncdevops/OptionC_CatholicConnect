import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes and counts of the surveys (`SurveyLimits` of the Event API, script 102); the API validator is authoritative. */
export const SURVEY_FIELD_LIMITS = Object.freeze({
  title: 100,
  questionText: 200,
  optionText: 100,
  questionsMin: 1,
  questionsMax: 50,
  optionsMin: 2,
  optionsMax: 20,
  subject: 150,
  message: 2000,
  shareMin: 1,
  shareMax: 200,
} as const)

/** The codes of the fixed lists of the API: audience, status, question type and the two tabs of the list. */
export const SURVEY_CODES = Object.freeze({
  audienceParticipants: '1',
  audienceStaff: '3',
  statusDraft: '1',
  statusPublished: '2',
  statusClosed: '3',
  questionText: '1',
  questionSingle: '2',
  questionMultiple: '3',
  scopeEvent: 1,
  scopeDefault: 2,
  /** The value of the event select that means "no event": a default survey of the parish. */
  defaultEvent: '0',
} as const)

/** The numeric status values the status change sends (`Survey/SetSurveyStatus`): the same statuses as the codes above. */
export const SURVEY_STATUS_VALUES = Object.freeze({ draft: 1, published: 2, closed: 3 } as const)

/** The cover image rules of the API (`Survey/UploadSurveyImage`): PNG or JPEG, at most 1 MB, a declared name of at most 100 characters. */
export const SURVEY_FILE_LIMITS = Object.freeze({
  imageMaxSizeMb: 1,
  maxFileNameLength: 100,
  extensions: ['png', 'jpg', 'jpeg'],
} as const)

/** The texts of the form rules: the same as the API validators where the API has one. */
export const SURVEY_MESSAGES = Object.freeze({
  titleInvalid: 'Survey Title Is Required And Must Be At Most 100 Characters.',
  audienceInvalid: 'Audience Must Be Participants Or Staff Evaluation.',
  statusInvalid: 'Status Must Be Draft, Published Or Closed.',
  questionsInvalid: 'Add Between 1 And 50 Questions.',
  questionTextInvalid: 'Question Text Is Required And Must Be At Most 200 Characters.',
  questionTypeInvalid: 'Question Type Must Be Text, Single Choice Or Multiple Choice.',
  optionsInvalid: 'A Choice Question Needs Between 2 And 20 Options.',
  optionTextInvalid: 'Option Text Is Required And Must Be At Most 100 Characters.',
  optionExists: 'This Option Already Exists.',
  shareEventRequired: 'Select The Event Of The Attendees.',
  shareAttendeesInvalid: 'Select Between 1 And 200 Attendees, Each Once.',
  subjectInvalid: 'Subject Is Required And Must Be At Most 150 Characters.',
  messageInvalid: 'Message Is Required And Must Be At Most 2000 Characters.',
  imageType: 'Only PNG Or JPEG Images Are Allowed.',
  imageSize: 'The Survey Image Must Be At Most 1 MB.',
  fileNameTooLong: 'The File Name Must Be At Most 100 Characters.',
} as const)

/** True for a code of the list: the audience (Participants or Staff Evaluation). */
const isAudience = (value: string): boolean => value === SURVEY_CODES.audienceParticipants || value === SURVEY_CODES.audienceStaff

/** True for a code of the list: the status (Draft, Published or Closed). */
const isStatus = (value: string): boolean => value === SURVEY_CODES.statusDraft || value === SURVEY_CODES.statusPublished || value === SURVEY_CODES.statusClosed

/** True for a code of the list: the question type (Text, Single Choice or Multiple Choice). */
const isQuestionType = (value: string): boolean => value === SURVEY_CODES.questionText || value === SURVEY_CODES.questionSingle || value === SURVEY_CODES.questionMultiple

/**
 * Form rules of the survey builder, a preview of the API validator with the same texts: the title, the audience and status, 1 to 50 questions with
 * text, type and, for a choice question, 2 to 20 different options (any letter case). The event is not checked (a default survey has none).
 */
export const surveySchema = z
  .object({
    title: z.string().trim().min(1, SURVEY_MESSAGES.titleInvalid).max(SURVEY_FIELD_LIMITS.title, SURVEY_MESSAGES.titleInvalid),
    eventId: z.string(),
    audience: z.string().refine(isAudience, SURVEY_MESSAGES.audienceInvalid),
    status: z.string().refine(isStatus, SURVEY_MESSAGES.statusInvalid),
    questions: z
      .array(
        z.object({
          serverId: z.number(),
          text: z.string().trim().min(1, SURVEY_MESSAGES.questionTextInvalid).max(SURVEY_FIELD_LIMITS.questionText, SURVEY_MESSAGES.questionTextInvalid),
          questionType: z.string().refine(isQuestionType, SURVEY_MESSAGES.questionTypeInvalid),
          isRequired: z.boolean(),
          options: z.array(
            z.object({
              serverId: z.number(),
              text: z.string().trim().min(1, SURVEY_MESSAGES.optionTextInvalid).max(SURVEY_FIELD_LIMITS.optionText, SURVEY_MESSAGES.optionTextInvalid),
            }),
          ),
        }),
      )
      .min(SURVEY_FIELD_LIMITS.questionsMin, SURVEY_MESSAGES.questionsInvalid)
      .max(SURVEY_FIELD_LIMITS.questionsMax, SURVEY_MESSAGES.questionsInvalid),
  })
  .superRefine((value, ctx) => {
    value.questions.forEach((question, questionIndex) => {
      if (question.questionType === SURVEY_CODES.questionText) return
      const count = question.options.length
      if (count < SURVEY_FIELD_LIMITS.optionsMin || count > SURVEY_FIELD_LIMITS.optionsMax) {
        ctx.addIssue({ code: 'custom', path: ['questions', questionIndex, 'options'], message: SURVEY_MESSAGES.optionsInvalid })
      }
      const seen = new Set<string>()
      question.options.forEach((option, optionIndex) => {
        const key = option.text.trim().toLowerCase()
        if (key === '') return
        if (seen.has(key)) ctx.addIssue({ code: 'custom', path: ['questions', questionIndex, 'options', optionIndex, 'text'], message: SURVEY_MESSAGES.optionExists })
        seen.add(key)
      })
    })
  })

/**
 * Form rules of the share dialog, a preview of the API validator with the same texts: the event (a default survey is shared for one event), 1 to
 * 200 attendees each once, the subject (1 to 150) and the message (1 to 2000).
 */
export const shareSchema = z.object({
  eventId: z.string().refine((value) => value !== SURVEY_CODES.defaultEvent && value !== '', SURVEY_MESSAGES.shareEventRequired),
  attendeeIds: z
    .array(z.string())
    .min(SURVEY_FIELD_LIMITS.shareMin, SURVEY_MESSAGES.shareAttendeesInvalid)
    .max(SURVEY_FIELD_LIMITS.shareMax, SURVEY_MESSAGES.shareAttendeesInvalid)
    .refine((value) => new Set(value).size === value.length, SURVEY_MESSAGES.shareAttendeesInvalid),
  subject: z.string().trim().min(1, SURVEY_MESSAGES.subjectInvalid).max(SURVEY_FIELD_LIMITS.subject, SURVEY_MESSAGES.subjectInvalid),
  message: z.string().trim().min(1, SURVEY_MESSAGES.messageInvalid).max(SURVEY_FIELD_LIMITS.message, SURVEY_MESSAGES.messageInvalid),
})

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a survey cover image file (type, size, name length), or `undefined` when it is acceptable. The upload control uses the same limits. */
export const validateSurveyImage = (file: File): string | undefined => {
  const allowed: readonly string[] = SURVEY_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return SURVEY_MESSAGES.imageType
  if (file.size > megabytesToBytes(SURVEY_FILE_LIMITS.imageMaxSizeMb)) return SURVEY_MESSAGES.imageSize
  if (file.name.length > SURVEY_FILE_LIMITS.maxFileNameLength) return SURVEY_MESSAGES.fileNameTooLong
  return undefined
}
