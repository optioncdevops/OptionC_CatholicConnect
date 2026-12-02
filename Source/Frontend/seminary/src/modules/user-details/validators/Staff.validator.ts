import { z } from 'zod'

/** Field sizes of a staff member (the platform's person columns); the API validator is authoritative. */
export const STAFF_FIELD_LIMITS = Object.freeze({ name: 100, email: 255 } as const)

const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/

export const STAFF_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email.',
  phoneInvalid: 'Enter A Valid Phone Number.',
  rolesRequired: 'Choose At Least One Role.',
  groupsRequired: 'An Admin Needs At Least One Permission Group.',
  startRequired: 'Start Date Is Required.',
  endBeforeStart: 'End Date Cannot Be Before The Start Date.',
} as const)

export const staffSchema = z.object({
  directoryId: z.string(),
  title: z.string(),
  firstName: z.string().trim().min(1, STAFF_MESSAGES.firstNameRequired).max(STAFF_FIELD_LIMITS.name),
  lastName: z.string().trim().min(1, STAFF_MESSAGES.lastNameRequired).max(STAFF_FIELD_LIMITS.name),
  email: z.string().trim().min(1, STAFF_MESSAGES.emailRequired).max(STAFF_FIELD_LIMITS.email).pipe(z.email(STAFF_MESSAGES.emailInvalid)),
  phone: z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), STAFF_MESSAGES.phoneInvalid),
  roles: z.array(z.string()).min(1, STAFF_MESSAGES.rolesRequired),
  groups: z.array(z.string()),
  confidential: z.boolean(),
  startDate: z.string().min(1, STAFF_MESSAGES.startRequired),
  endDate: z.string(),
})
  .refine((values) => !values.roles.includes('Admin') || values.groups.length > 0, { path: ['groups'], message: STAFF_MESSAGES.groupsRequired })
  .refine((values) => values.endDate === '' || values.startDate === '' || values.endDate >= values.startDate, { path: ['endDate'], message: STAFF_MESSAGES.endBeforeStart })
