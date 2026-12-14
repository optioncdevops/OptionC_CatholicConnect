import { z } from 'zod'
import { todayIsoDate } from '@app/utilities/dateFormat'

/** Column sizes of Parish.Conversation, Parish.ConversationMessage and Parish.PrayerRequest (script 698); the API validators are authoritative. */
export const COMMUNICATION_FIELD_LIMITS = Object.freeze({ subject: 150, message: 2000, reply: 2000, prayFor: 100, intention: 400, search: 100 } as const)

/** Validator messages of the Communication Center (the same texts as the API, ParishMessages). */
export const COMMUNICATION_MESSAGES = Object.freeze({
  recipientRequired: 'Choose Who Should Receive It.',
  subjectRequired: 'Subject Is Required.',
  subjectTooLong: 'Subject Must Be At Most 150 Characters.',
  messageRequired: 'Message Is Required.',
  messageTooLong: 'Message Must Be At Most 2000 Characters.',
  prayForTooLong: 'Pray For Must Be At Most 100 Characters.',
  intentionRequired: 'Your Intention Is Required.',
  intentionTooLong: 'Your Intention Must Be At Most 400 Characters.',
  categoryRequired: 'Category Is Required.',
  validUntilRequired: 'Valid Until Is Required.',
  validUntilPast: 'Valid Until Cannot Be Before Today.',
  quietHoursIncomplete: 'Enter Both Quiet Hours Or Neither.',
} as const)

/** The New Message form. */
export const newMessageSchema = z.object({
  to: z.string().regex(/^(office|[1-9]\d*)$/, COMMUNICATION_MESSAGES.recipientRequired),
  subject: z.string().trim().min(1, COMMUNICATION_MESSAGES.subjectRequired).max(COMMUNICATION_FIELD_LIMITS.subject, COMMUNICATION_MESSAGES.subjectTooLong),
  message: z.string().trim().min(1, COMMUNICATION_MESSAGES.messageRequired).max(COMMUNICATION_FIELD_LIMITS.message, COMMUNICATION_MESSAGES.messageTooLong),
})

/** The Submit A Prayer Request form. */
export const prayerRequestSchema = z.object({
  prayFor: z.string().trim().max(COMMUNICATION_FIELD_LIMITS.prayFor, COMMUNICATION_MESSAGES.prayForTooLong),
  category: z.string().min(1, COMMUNICATION_MESSAGES.categoryRequired),
  intention: z.string().trim().min(1, COMMUNICATION_MESSAGES.intentionRequired).max(COMMUNICATION_FIELD_LIMITS.intention, COMMUNICATION_MESSAGES.intentionTooLong),
  visibility: z.enum(['all', 'wall', 'chain', 'clergy']),
  validUntil: z.string().min(1, COMMUNICATION_MESSAGES.validUntilRequired).refine((value) => value >= todayIsoDate(), COMMUNICATION_MESSAGES.validUntilPast),
  includeAtMass: z.boolean(),
  priestContact: z.boolean(),
})

/** The quiet hours: both blank (no quiet hours) or both set. */
export const quietHoursSchema = z.object({ quietFrom: z.string(), quietUntil: z.string() })
  .refine((value) => (value.quietFrom === '') === (value.quietUntil === ''), { message: COMMUNICATION_MESSAGES.quietHoursIncomplete, path: ['quietUntil'] })

/** Column sizes of Parish.PastorPost (script 861). */
export const PASTOR_POST_LIMITS = Object.freeze({ title: 150, summary: 300, body: 4000 } as const)

/** The Publish form of the Pastor And Bulletin tab (the same texts as the API, ParishMessages). */
export const pastorPostSchema = z.object({
  postType: z.enum(['1', '2'], { message: 'Choose A Pastor Letter Or A Parish Bulletin.' }),
  title: z.string().trim().min(1, 'Enter A Title.').max(PASTOR_POST_LIMITS.title, 'The Title Must Be At Most 150 Characters.'),
  summary: z.string().trim().max(PASTOR_POST_LIMITS.summary, 'The Summary Must Be At Most 300 Characters.'),
  body: z.string().trim().min(1, 'Enter The Text.').max(PASTOR_POST_LIMITS.body, 'The Text Must Be At Most 4000 Characters.'),
})

/** Largest file attached to a message (`CommunicationCenterLimits.AttachmentMaxBytes`, 10 MB). */
export const ATTACHMENT_MAX_BYTES = 10 * 1024 * 1024

/** Most files attached to one message (`CommunicationCenterLimits.AttachmentMaxCount`). */
export const ATTACHMENT_MAX_COUNT = 5

/** The file chooser's filter: the types the server accepts (it checks the content again). */
export const ATTACHMENT_ACCEPT = '.pdf,.png,.jpg,.jpeg,.webp,application/pdf,image/png,image/jpeg,image/webp'

/** A reply is sent only when it holds text within the limit. */
export const isSendableReply = (text: string) => text.trim().length > 0 && text.length <= COMMUNICATION_FIELD_LIMITS.reply
