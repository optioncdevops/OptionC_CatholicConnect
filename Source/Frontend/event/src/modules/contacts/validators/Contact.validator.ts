import { z } from 'zod'

/** The column sizes of Event.Contact (`ContactLimits` of the Event API); the API validator is authoritative. */
export const CONTACT_FIELD_LIMITS = Object.freeze({
  name: 50,
  company: 50,
  jobTitle: 50,
  email: 255,
  phone: 20,
  phoneDigitsMin: 10,
  phoneDigitsMax: 15,
  notes: 500,
} as const)

/** The texts of the form rules: the same as the API validator (`ContactDTOValidator`) and its result codes. */
export const CONTACT_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required And Must Be At Most 50 Characters.',
  lastNameTooLong: 'Last Name Must Be At Most 50 Characters.',
  nameInvalid: 'Names Can Contain Letters, Spaces, Apostrophes, Hyphens And Dots Only.',
  eventRequired: 'Event Is Required.',
  categoryRequired: 'Category Is Required.',
  companyRequired: 'Company Is Required And Must Be At Most 50 Characters.',
  jobTitleRequired: 'Job Title Is Required And Must Be At Most 50 Characters.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Email Must Be A Valid Email Address Of At Most 255 Characters.',
  phoneRequired: 'Phone Number Is Required.',
  phoneInvalid: 'Phone Number Must Have 10 To 15 Digits.',
  notesTooLong: 'Notes Must Be At Most 500 Characters.',
} as const)

/** Letters, spaces, apostrophes, hyphens and dots (`ContactLimits.NamePattern`). */
const NAME_PATTERN = /^[\p{L} .'-]*$/u
/** The e-mail pattern of the API (`EventLimits.EmailPattern`). */
const EMAIL_PATTERN = /^[A-Za-z0-9._%+-]+@([A-Za-z0-9-]+\.)+[A-Za-z]{2,}$/
/** Digits, spaces, parentheses, hyphens, dots and a leading plus (`ContactLimits.PhonePattern`). */
const PHONE_PATTERN = /^\+?[0-9 ().-]+$/
const NON_DIGITS = /\D/g

/** True when the text holds 10 to 15 digits. */
const hasPhoneDigits = (phone: string): boolean => {
  const digits = phone.replace(NON_DIGITS, '').length
  return digits >= CONTACT_FIELD_LIMITS.phoneDigitsMin && digits <= CONTACT_FIELD_LIMITS.phoneDigitsMax
}

/** Form rules of the contact form, a preview of the API validator with the same texts; the API also checks the category and the e-mail already used. */
export const contactSchema = z.object({
  eventId: z.string().min(1, CONTACT_MESSAGES.eventRequired),
  firstName: z.string().trim().min(1, CONTACT_MESSAGES.firstNameRequired).max(CONTACT_FIELD_LIMITS.name, CONTACT_MESSAGES.firstNameRequired).regex(NAME_PATTERN, CONTACT_MESSAGES.nameInvalid),
  lastName: z.string().trim().max(CONTACT_FIELD_LIMITS.name, CONTACT_MESSAGES.lastNameTooLong).regex(NAME_PATTERN, CONTACT_MESSAGES.nameInvalid),
  categoryId: z.string().min(1, CONTACT_MESSAGES.categoryRequired),
  company: z.string().trim().min(1, CONTACT_MESSAGES.companyRequired).max(CONTACT_FIELD_LIMITS.company, CONTACT_MESSAGES.companyRequired),
  jobTitle: z.string().trim().min(1, CONTACT_MESSAGES.jobTitleRequired).max(CONTACT_FIELD_LIMITS.jobTitle, CONTACT_MESSAGES.jobTitleRequired),
  email: z.string().trim().min(1, CONTACT_MESSAGES.emailRequired).max(CONTACT_FIELD_LIMITS.email, CONTACT_MESSAGES.emailInvalid).regex(EMAIL_PATTERN, CONTACT_MESSAGES.emailInvalid),
  phone: z
    .string()
    .trim()
    .min(1, CONTACT_MESSAGES.phoneRequired)
    .max(CONTACT_FIELD_LIMITS.phone, CONTACT_MESSAGES.phoneInvalid)
    .regex(PHONE_PATTERN, CONTACT_MESSAGES.phoneInvalid)
    .refine(hasPhoneDigits, CONTACT_MESSAGES.phoneInvalid),
  notes: z.string().max(CONTACT_FIELD_LIMITS.notes, CONTACT_MESSAGES.notesTooLong),
})

/** The page size of the event select of the contact form and the filter. */
export const CONTACT_EVENT_PICK_PAGE_SIZE = 20
