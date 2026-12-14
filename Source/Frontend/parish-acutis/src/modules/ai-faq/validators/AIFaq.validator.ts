import { z } from 'zod'

/*
 * Form rules of the add and edit AI FAQ screens: a preview of the API validators (`AIFaqDTOValidator`, `AIFaqUpdateDTOValidator`, `AIFaqBaseDTOValidator`) that shows the same rules, so a refused form
 * reads the same before and after the call. The server stays authoritative: it also screens the answer with the safety rules of the chat (422), refuses personal data in a question, and refuses a
 * question or phrase another entry of the same portal, page and language already uses (409).
 */

/** The limits of `AIFaqLimits` (the API) and of `AIAssistant.FaqEntry` / `FaqPhrase`. */
export const AI_FAQ_FIELD_LIMITS = Object.freeze({
  question: 300,
  answer: 4000,
  phrase: 300,
  phrases: 20,
  routePath: 200,
  estimatedTokensMax: 100000,
} as const)

/** What a new entry's token estimate starts at: about what a model answer of the chat costs. */
export const AI_FAQ_DEFAULT_TOKEN_ESTIMATE = 600

/** The portals that have a knowledge catalog, so a chat to answer for (the API accepts every portal code of `AIRuleLimits.Portals` and refuses an unknown portal with 422). */
export const AI_FAQ_PORTAL_VALUES: readonly string[] = Object.freeze(['diocese', 'parish'])

/** The languages of an entry (`AIFaqLimits.Languages`). */
export const AI_FAQ_LANGUAGE_VALUES: readonly string[] = Object.freeze(['en', 'es'])

/** The status values of an entry (`AIFaqStatus`): Draft, Active, Needs Review, Retired. */
export const AI_FAQ_STATUS = Object.freeze({ draft: 1, active: 2, needsReview: 3, retired: 4 } as const)

/** A control character (a line break, a tab ...): the API refuses it in a question, a phrase and a page route. */
const CONTROL_CHARACTER = /\p{Cc}/u

/** A control character other than a line break or a tab: the API refuses it in an answer. */
const ANSWER_CONTROL_CHARACTER = /(?![\n\r\t])\p{Cc}/u

/** White space anywhere: a page route has none. */
const WHITE_SPACE = /\s/u

/** The texts of the form rules: Title Case sentences that name the field (the same meaning as the API validator). */
export const AI_FAQ_MESSAGES = Object.freeze({
  portalInvalid: 'Portal Is Required.',
  languageInvalid: 'Language Is Required.',
  routePathInvalid: 'Page Must Start With / And Hold No Spaces.',
  routePathTooLong: 'Page Is Too Long.',
  questionRequired: 'Question Is Required.',
  questionTooLong: 'Question Is Too Long.',
  questionInvalidCharacters: 'Question Must Not Contain Line Breaks Or Other Control Characters.',
  answerRequired: 'Answer Is Required.',
  answerTooLong: 'Answer Is Too Long.',
  answerInvalidCharacters: 'Answer Contains Characters That Are Not Allowed.',
  estimateInvalid: 'Estimated Tokens Saved Must Be A Whole Number From 0 To 100000.',
  phrasesTooMany: 'At Most 20 Phrases Are Allowed.',
  phraseTooLong: 'Phrase Is Too Long.',
  phraseInvalidCharacters: 'Phrase Must Not Contain Line Breaks Or Other Control Characters.',
  phraseDuplicate: 'This Phrase Is Already In The List.',
  phraseRepeatsQuestion: 'This Phrase Is The Same As The Question.',
} as const)

/** A text as it is compared for a duplicate: trimmed, white space collapsed, case ignored. */
const comparable = (text: string): string => text.trim().replace(/\s+/gu, ' ').toLowerCase()

/** The schema of the FAQ form; the portal is checked on an add only (an edit never changes it). */
export const aiFaqSchema = (isEdit: boolean) =>
  z
    .object({
      portalCode: z.string(),
      routePath: z.string(),
      language: z.string().refine((value) => AI_FAQ_LANGUAGE_VALUES.includes(value), AI_FAQ_MESSAGES.languageInvalid),
      questionText: z.string(),
      answerText: z.string(),
      estimatedTokensSaved: z.number().optional(),
      phrases: z.array(z.object({ text: z.string() })),
    })
    .superRefine((v, ctx) => {
      if (!isEdit && !AI_FAQ_PORTAL_VALUES.includes(v.portalCode)) ctx.addIssue({ code: 'custom', path: ['portalCode'], message: AI_FAQ_MESSAGES.portalInvalid })

      const route = v.routePath.trim()
      if (route !== '') {
        if (route.length > AI_FAQ_FIELD_LIMITS.routePath) ctx.addIssue({ code: 'custom', path: ['routePath'], message: AI_FAQ_MESSAGES.routePathTooLong })
        else if (!route.startsWith('/') || WHITE_SPACE.test(route) || CONTROL_CHARACTER.test(route)) ctx.addIssue({ code: 'custom', path: ['routePath'], message: AI_FAQ_MESSAGES.routePathInvalid })
      }

      const question = v.questionText.trim()
      if (question === '') ctx.addIssue({ code: 'custom', path: ['questionText'], message: AI_FAQ_MESSAGES.questionRequired })
      else if (question.length > AI_FAQ_FIELD_LIMITS.question) ctx.addIssue({ code: 'custom', path: ['questionText'], message: AI_FAQ_MESSAGES.questionTooLong })
      else if (CONTROL_CHARACTER.test(v.questionText)) ctx.addIssue({ code: 'custom', path: ['questionText'], message: AI_FAQ_MESSAGES.questionInvalidCharacters })

      const answer = v.answerText.trim()
      if (answer === '') ctx.addIssue({ code: 'custom', path: ['answerText'], message: AI_FAQ_MESSAGES.answerRequired })
      else if (answer.length > AI_FAQ_FIELD_LIMITS.answer) ctx.addIssue({ code: 'custom', path: ['answerText'], message: AI_FAQ_MESSAGES.answerTooLong })
      else if (ANSWER_CONTROL_CHARACTER.test(v.answerText)) ctx.addIssue({ code: 'custom', path: ['answerText'], message: AI_FAQ_MESSAGES.answerInvalidCharacters })

      const estimate = v.estimatedTokensSaved
      if (estimate !== undefined && (!Number.isInteger(estimate) || estimate < 0 || estimate > AI_FAQ_FIELD_LIMITS.estimatedTokensMax)) {
        ctx.addIssue({ code: 'custom', path: ['estimatedTokensSaved'], message: AI_FAQ_MESSAGES.estimateInvalid })
      }

      if (v.phrases.length > AI_FAQ_FIELD_LIMITS.phrases) ctx.addIssue({ code: 'custom', path: ['phrases'], message: AI_FAQ_MESSAGES.phrasesTooMany })
      const seen = new Set<string>(question === '' ? [] : [comparable(question)])
      v.phrases.forEach((item, index) => {
        const phrase = item.text.trim()
        if (phrase === '') return
        const path = ['phrases', index, 'text']
        const key = comparable(phrase)
        if (phrase.length > AI_FAQ_FIELD_LIMITS.phrase) ctx.addIssue({ code: 'custom', path, message: AI_FAQ_MESSAGES.phraseTooLong })
        else if (CONTROL_CHARACTER.test(item.text)) ctx.addIssue({ code: 'custom', path, message: AI_FAQ_MESSAGES.phraseInvalidCharacters })
        else if (key === comparable(question)) ctx.addIssue({ code: 'custom', path, message: AI_FAQ_MESSAGES.phraseRepeatsQuestion })
        else if (seen.has(key)) ctx.addIssue({ code: 'custom', path, message: AI_FAQ_MESSAGES.phraseDuplicate })
        seen.add(key)
      })
    })
