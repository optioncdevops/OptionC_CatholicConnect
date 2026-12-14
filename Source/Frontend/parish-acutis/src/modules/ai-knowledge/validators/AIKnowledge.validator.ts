import { z } from 'zod'

/*
 * Form rules of the AI Knowledge screens: a preview of the API validators (`AIKnowledgeDraftDTOValidator`, `AIKnowledgePageUpdateDTOValidator`, `AIKnowledgeFieldSensitivityDTOValidator`,
 * `AIKnowledgeTermDTOValidator`) that shows the same rules, so a refused form reads the same before and after the call. The server stays authoritative: it also checks that the version is a Draft,
 * that the portal is active and that the page and field exist.
 */

/** The limits of `AIKnowledgeLimits` (the API) and of the `AIAssistant.Knowledge*` columns. */
export const AI_KNOWLEDGE_FIELD_LIMITS = Object.freeze({
  buildLabel: 100,
  title: 200,
  purpose: 1000,
  term: 200,
  meaning: 500,
  synonyms: 400,
} as const)

/** The portals the knowledge catalog holds today (`AIAssistant.KnowledgePortal`: `diocese` and `parish` are active, the others exist inactive; the API refuses an inactive portal). */
export const AI_KNOWLEDGE_PORTAL_VALUES: readonly string[] = Object.freeze(['diocese', 'parish'])

/** The values the API accepts for the new draft (1 copy the Published version, 0 start empty) and for a sensitivity (0 to 3). */
const COPY_VALUES: readonly string[] = ['0', '1']
const SENSITIVITY_VALUES: readonly string[] = ['0', '1', '2', '3']

/** The copy value of a draft that starts from the Published version. */
export const AI_KNOWLEDGE_COPY_PUBLISHED = '1'

/** A control character (a line break, a tab ...): the API refuses it in a title and in a purpose. */
const CONTROL_CHARACTER = /\p{Cc}/u

/** The texts of the form rules: Title Case sentences that name the field (the same meaning as the API validator). */
export const AI_KNOWLEDGE_MESSAGES = Object.freeze({
  portalInvalid: 'Select A Portal.',
  copyInvalid: 'Select How The Draft Starts.',
  buildLabelTooLong: 'Build Label Is Too Long.',
  titleEsRequired: 'Spanish Title Is Required.',
  titleEsTooLong: 'Spanish Title Is Too Long.',
  purposeTooLong: 'Purpose Is Too Long.',
  invalidCharacters: 'Text Must Not Contain Line Breaks Or Other Control Characters.',
  sensitivityInvalid: 'Select A Sensitivity From None To Restricted.',
  termEnRequired: 'English Term Is Required.',
  termEsRequired: 'Spanish Term Is Required.',
  termTooLong: 'Term Is Too Long.',
  meaningTooLong: 'Meaning Is Too Long.',
  synonymsTooLong: 'Synonyms Are Too Long.',
} as const)

/** The schema of the new draft form. */
export const aiKnowledgeDraftSchema = z.object({
  buildLabel: z.string().trim().max(AI_KNOWLEDGE_FIELD_LIMITS.buildLabel, AI_KNOWLEDGE_MESSAGES.buildLabelTooLong),
  copyPublished: z.string().refine((value) => COPY_VALUES.includes(value), AI_KNOWLEDGE_MESSAGES.copyInvalid),
})

/** Adds the issue of a text that is too long or holds a control character to a field. */
const checkText = (value: string, field: string, max: number, tooLong: string, ctx: z.RefinementCtx) => {
  const text = value.trim()
  if (text.length > max) ctx.addIssue({ code: 'custom', path: [field], message: tooLong })
  else if (CONTROL_CHARACTER.test(text)) ctx.addIssue({ code: 'custom', path: [field], message: AI_KNOWLEDGE_MESSAGES.invalidCharacters })
}

/** The schema of the page text form: the Spanish title is required, the purposes are optional; none may hold a line break. */
export const aiKnowledgePageSchema = z
  .object({ titleEs: z.string(), purposeEn: z.string(), purposeEs: z.string() })
  .superRefine((v, ctx) => {
    if (v.titleEs.trim() === '') ctx.addIssue({ code: 'custom', path: ['titleEs'], message: AI_KNOWLEDGE_MESSAGES.titleEsRequired })
    else checkText(v.titleEs, 'titleEs', AI_KNOWLEDGE_FIELD_LIMITS.title, AI_KNOWLEDGE_MESSAGES.titleEsTooLong, ctx)
    checkText(v.purposeEn, 'purposeEn', AI_KNOWLEDGE_FIELD_LIMITS.purpose, AI_KNOWLEDGE_MESSAGES.purposeTooLong, ctx)
    checkText(v.purposeEs, 'purposeEs', AI_KNOWLEDGE_FIELD_LIMITS.purpose, AI_KNOWLEDGE_MESSAGES.purposeTooLong, ctx)
  })

/** The schema of the field sensitivity form. */
export const aiKnowledgeSensitivitySchema = z.object({
  sensitivity: z.string().refine((value) => SENSITIVITY_VALUES.includes(value), AI_KNOWLEDGE_MESSAGES.sensitivityInvalid),
})

/** The schema of the glossary term form: both terms are required; the meanings and the synonyms are optional. */
export const aiKnowledgeTermSchema = z.object({
  termEn: z.string().trim().min(1, AI_KNOWLEDGE_MESSAGES.termEnRequired).max(AI_KNOWLEDGE_FIELD_LIMITS.term, AI_KNOWLEDGE_MESSAGES.termTooLong),
  termEs: z.string().trim().min(1, AI_KNOWLEDGE_MESSAGES.termEsRequired).max(AI_KNOWLEDGE_FIELD_LIMITS.term, AI_KNOWLEDGE_MESSAGES.termTooLong),
  meaningEn: z.string().trim().max(AI_KNOWLEDGE_FIELD_LIMITS.meaning, AI_KNOWLEDGE_MESSAGES.meaningTooLong),
  meaningEs: z.string().trim().max(AI_KNOWLEDGE_FIELD_LIMITS.meaning, AI_KNOWLEDGE_MESSAGES.meaningTooLong),
  synonyms: z.string().trim().max(AI_KNOWLEDGE_FIELD_LIMITS.synonyms, AI_KNOWLEDGE_MESSAGES.synonymsTooLong),
})
