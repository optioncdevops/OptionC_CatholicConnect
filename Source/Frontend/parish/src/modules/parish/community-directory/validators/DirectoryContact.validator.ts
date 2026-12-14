import { z } from 'zod'

/** The column sizes of Parish.DirectoryContact (script 868) and the rules of the API validator (`CommunityDirectoryLimits`, `DirectoryContactDTOValidator`); the API is authoritative. */
export const DIRECTORY_CONTACT_FIELD_LIMITS = Object.freeze({ topic: 100, contactName: 150, phone: 50, email: 255, sortOrderDigits: 3, sortOrderMax: 999 } as const)

/** The texts of the form rules (the same as the API validator, `ParishMessages`). */
export const DIRECTORY_CONTACT_MESSAGES = Object.freeze({
  topicRequired: 'Topic Is Required.',
  topicTooLong: 'Topic Must Be At Most 100 Characters.',
  contactNameRequired: 'Contact Name Is Required.',
  contactNameTooLong: 'Contact Name Must Be At Most 150 Characters.',
  phoneTooLong: 'Phone Must Be At Most 50 Characters.',
  emailTooLong: 'Email Must Be At Most 255 Characters.',
  emailInvalid: 'Enter A Valid Email Address.',
  sortOrderInvalid: 'Display Order Must Be Between 0 And 999.',
} as const)

/** A whole number of up to three digits (the display order). */
const SORT_ORDER_PATTERN = /^\d{1,3}$/

/**
 * The schema of the topic form: a preview of the API validator with the same texts. The server checks again, and also that the topic is free in the
 * parish, that the list holds at most 50 topics and that the message person is a priest or staff member of the parish who signs in.
 */
export const directoryContactSchema = z.object({
  topic: z.string().trim().min(1, DIRECTORY_CONTACT_MESSAGES.topicRequired).max(DIRECTORY_CONTACT_FIELD_LIMITS.topic, DIRECTORY_CONTACT_MESSAGES.topicTooLong),
  contactName: z.string().trim().min(1, DIRECTORY_CONTACT_MESSAGES.contactNameRequired).max(DIRECTORY_CONTACT_FIELD_LIMITS.contactName, DIRECTORY_CONTACT_MESSAGES.contactNameTooLong),
  phone: z.string().trim().max(DIRECTORY_CONTACT_FIELD_LIMITS.phone, DIRECTORY_CONTACT_MESSAGES.phoneTooLong),
  email: z.string().trim()
    .max(DIRECTORY_CONTACT_FIELD_LIMITS.email, DIRECTORY_CONTACT_MESSAGES.emailTooLong)
    .refine((value) => value === '' || z.email().safeParse(value).success, DIRECTORY_CONTACT_MESSAGES.emailInvalid),
  messageUserId: z.string(),
  sortOrder: z.string().trim().refine((value) => SORT_ORDER_PATTERN.test(value), DIRECTORY_CONTACT_MESSAGES.sortOrderInvalid),
})
