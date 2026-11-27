import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { toPositiveInt } from '@app/utilities/valueConvert'

/**
 * Column sizes of Survey.SurveyDetails / Survey.QuestionDetails / Donor.SurveyOption / Survey.DonorAnsweredDetails and the limits of the API's
 * `SurveyFormValidator` and `SurveyAnswerValidator` (phase 5 API contract, slice B); the API validators are authoritative.
 */
export const SURVEY_FIELD_LIMITS = Object.freeze({
  surveyTitle: 100,
  questionsMin: 1,
  questionsMax: 50,
  question: 200,
  optionsMin: 2,
  optionsMax: 4,
  option: 100,
  answerText: 100,
} as const)

/** The survey image the API accepts (`Survey/UploadImage`: PNG, JPG or GIF, at most 1 MB; the server also checks the content). */
export const SURVEY_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg', 'gif'] } as const)

/** The question types: 1 Textbox, 2 Single Choice, 3 Multiple Choice. */
export const SURVEY_QUESTION_TYPES = Object.freeze({ textbox: 1, singleChoice: 2, multipleChoice: 3 } as const)

/** The texts of the forms: the API's own texts, Title Case sentences that name the field. */
export const SURVEY_MESSAGES = Object.freeze({
  surveyTitleRequired: 'Survey Title Is Required.',
  surveyTitleTooLong: `Survey Title Must Be At Most ${String(SURVEY_FIELD_LIMITS.surveyTitle)} Characters.`,
  eventRequired: 'Event Is Required.',
  questionsRequired: 'Add At Least One Question.',
  questionsTooMany: `A Survey Can Have At Most ${String(SURVEY_FIELD_LIMITS.questionsMax)} Questions.`,
  questionRequired: 'Question Is Required.',
  questionTooLong: `Question Must Be At Most ${String(SURVEY_FIELD_LIMITS.question)} Characters.`,
  questionTypeInvalid: 'Select A Valid Question Type.',
  optionCount: `Enter Between ${String(SURVEY_FIELD_LIMITS.optionsMin)} And ${String(SURVEY_FIELD_LIMITS.optionsMax)} Options.`,
  optionRequired: 'Option Is Required.',
  optionTooLong: `Option Must Be At Most ${String(SURVEY_FIELD_LIMITS.option)} Characters.`,
  optionDuplicate: 'Each Option Can Be Entered Only Once.',
  imageType: 'Upload A PNG, JPG Or GIF Image.',
  imageTooLarge: `Image Must Be At Most ${String(SURVEY_FILE_LIMITS.maxSizeMb)} MB.`,
  settingExactlyOne: 'Enable Exactly One Survey Type.',
  answerAtLeastOne: 'Answer At Least One Question.',
  answerTooLong: `Answer Must Be At Most ${String(SURVEY_FIELD_LIMITS.answerText)} Characters.`,
} as const)

/** True when the type id is a choice (Single or Multiple Choice), which carries options. */
export const isChoiceType = (questionType: number | undefined): boolean =>
  questionType === SURVEY_QUESTION_TYPES.singleChoice || questionType === SURVEY_QUESTION_TYPES.multipleChoice

/** True when the text is a question type id the API accepts. */
export const isQuestionType = (text: string): boolean => {
  const id = toPositiveInt(text)
  return id !== undefined && id >= SURVEY_QUESTION_TYPES.textbox && id <= SURVEY_QUESTION_TYPES.multipleChoice
}

/** True when one more option may be added to a question that has `count`. */
export const canAddOption = (count: number): boolean => count < SURVEY_FIELD_LIMITS.optionsMax

/** True when the option at this position may be removed (the first two are required). */
export const canRemoveOption = (index: number): boolean => index >= SURVEY_FIELD_LIMITS.optionsMin

/** True when one more question may be added to a survey that has `count`. */
export const canAddQuestion = (count: number): boolean => count < SURVEY_FIELD_LIMITS.questionsMax

const extensionOf = (name: string) => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a chosen survey image (its type or its size), or `undefined` when the file is acceptable. */
export const validateSurveyImage = (file: File): string | undefined => {
  if (!SURVEY_FILE_LIMITS.extensions.some((extension) => extension === extensionOf(file.name))) return SURVEY_MESSAGES.imageType
  if (file.size > megabytesToBytes(SURVEY_FILE_LIMITS.maxSizeMb)) return SURVEY_MESSAGES.imageTooLarge
  return undefined
}

/** One question: the text 1 to 200 characters, a valid type; a choice has 2 to 4 options, each 1 to 100 characters and distinct ignoring case. */
const questionSchema = z.object({
  rowKey: z.string(),
  questionId: z.number(),
  hasAnswers: z.boolean(),
  questionText: z.string().trim().min(1, SURVEY_MESSAGES.questionRequired).max(SURVEY_FIELD_LIMITS.question, SURVEY_MESSAGES.questionTooLong),
  questionType: z.string().refine(isQuestionType, SURVEY_MESSAGES.questionTypeInvalid),
  options: z.array(z.object({ optionText: z.string() })),
}).superRefine((question, ctx) => {
  if (!isChoiceType(toPositiveInt(question.questionType))) return
  if (question.options.length < SURVEY_FIELD_LIMITS.optionsMin || question.options.length > SURVEY_FIELD_LIMITS.optionsMax) {
    ctx.addIssue({ code: 'custom', path: ['options'], message: SURVEY_MESSAGES.optionCount })
  }
  const seen = new Set<string>()
  question.options.forEach((option, index) => {
    const text = option.optionText.trim()
    const path = ['options', index, 'optionText']
    if (text === '') ctx.addIssue({ code: 'custom', path, message: SURVEY_MESSAGES.optionRequired })
    else if (text.length > SURVEY_FIELD_LIMITS.option) ctx.addIssue({ code: 'custom', path, message: SURVEY_MESSAGES.optionTooLong })
    else if (seen.has(text.toLowerCase())) ctx.addIssue({ code: 'custom', path, message: SURVEY_MESSAGES.optionDuplicate })
    else seen.add(text.toLowerCase())
  })
})

/** The schema of the survey editor: the title, the event (required for an Admin create only) and 1 to 50 questions. */
export const surveySchema = (eventRequired: boolean) => z.object({
  surveyTitle: z.string().trim().min(1, SURVEY_MESSAGES.surveyTitleRequired).max(SURVEY_FIELD_LIMITS.surveyTitle, SURVEY_MESSAGES.surveyTitleTooLong),
  eventId: z.string().refine((value) => !eventRequired || toPositiveInt(value) !== undefined, SURVEY_MESSAGES.eventRequired),
  questions: z.array(questionSchema).min(SURVEY_FIELD_LIMITS.questionsMin, SURVEY_MESSAGES.questionsRequired).max(SURVEY_FIELD_LIMITS.questionsMax, SURVEY_MESSAGES.questionsTooMany),
})

/** The schema of Survey Settings: exactly one of the two switches enabled. */
export const surveySettingSchema = z.object({ isDefaultEnabled: z.boolean(), isEventEnabled: z.boolean() })
  .refine((values) => values.isDefaultEnabled !== values.isEventEnabled, { message: SURVEY_MESSAGES.settingExactlyOne, path: ['isEventEnabled'] })

/** True when an answer line holds an answer (a text, a chosen option, or at least one chosen option). */
export const isAnswered = (line: { questionType: number; answerText: string; optionId: string; optionIds: string[] }): boolean => {
  if (line.questionType === SURVEY_QUESTION_TYPES.singleChoice) return line.optionId !== ''
  if (line.questionType === SURVEY_QUESTION_TYPES.multipleChoice) return line.optionIds.length > 0
  return line.answerText.trim() !== ''
}

/** The schema of the answer form: a text answer at most 100 characters, and at least one question answered. */
export const surveyAnswerSchema = z.object({
  answers: z.array(z.object({
    questionId: z.number(),
    questionType: z.number(),
    answerText: z.string().trim().max(SURVEY_FIELD_LIMITS.answerText, SURVEY_MESSAGES.answerTooLong),
    optionId: z.string(),
    optionIds: z.array(z.string()),
  })).refine((answers) => answers.some(isAnswered), SURVEY_MESSAGES.answerAtLeastOne),
})

/** The limits of `SurveyShare/Share` (phase 5 API contract, slice C; the API's `SurveyShareValidator` is authoritative). */
export const SURVEY_SHARE_LIMITS = Object.freeze({ donorsMax: 100, groupsMax: 50 } as const)

/** The texts of Send Survey: the API's own texts. */
export const SURVEY_SHARE_MESSAGES = Object.freeze({
  recipientRequired: 'Select At Least One Donor Or Group.',
  donorsTooMany: `Select At Most ${String(SURVEY_SHARE_LIMITS.donorsMax)} Donors.`,
  groupsTooMany: `Select At Most ${String(SURVEY_SHARE_LIMITS.groupsMax)} Groups.`,
} as const)

/** The problems of a Send Survey selection (none, at most 100 donors, at most 50 groups); an empty list when it may be sent. */
export const validateSurveyShare = (donorCount: number, groupCount: number): string[] => {
  if (donorCount === 0 && groupCount === 0) return [SURVEY_SHARE_MESSAGES.recipientRequired]
  const problems: string[] = []
  if (donorCount > SURVEY_SHARE_LIMITS.donorsMax) problems.push(SURVEY_SHARE_MESSAGES.donorsTooMany)
  if (groupCount > SURVEY_SHARE_LIMITS.groupsMax) problems.push(SURVEY_SHARE_MESSAGES.groupsTooMany)
  return problems
}

/**
 * True when the address carries a token to check. Whether it is a valid survey link is decided by the API only (`SurveyShare/Resolve` and
 * `Open` answer one generic message for any token that is unknown, malformed or no longer valid).
 */
export const hasSurveyToken = (token: string | undefined): token is string =>
  token !== undefined && token.trim().length > 0
