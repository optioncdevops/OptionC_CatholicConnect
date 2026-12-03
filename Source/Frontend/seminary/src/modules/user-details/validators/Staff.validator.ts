import { z } from 'zod'

/** Field sizes of a staff member (`SetupLimits` and `AuthenticationLimits` of the Seminary API); the API validator is authoritative. */
export const STAFF_FIELD_LIMITS = Object.freeze({ name: 100, email: 255, phone: 30, passwordMin: 8, passwordMax: 40 } as const)

const PHONE_PATTERN = /^[0-9+()\-.\s]+$/
const PASSWORD_PATTERN = /^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

export const STAFF_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email.',
  phoneInvalid: 'Enter A Valid Phone Number.',
  passwordInvalid: 'Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  rolesRequired: 'Choose At Least One Role.',
  startRequired: 'Start Date Is Required.',
  endBeforeStart: 'End Date Cannot Be Before The Start Date.',
} as const)

export const staffSchema = z.object({
  firstName: z.string().trim().min(1, STAFF_MESSAGES.firstNameRequired).max(STAFF_FIELD_LIMITS.name),
  lastName: z.string().trim().min(1, STAFF_MESSAGES.lastNameRequired).max(STAFF_FIELD_LIMITS.name),
  email: z.string().trim().min(1, STAFF_MESSAGES.emailRequired).max(STAFF_FIELD_LIMITS.email).pipe(z.email(STAFF_MESSAGES.emailInvalid)),
  password: z.string().refine((value) => value === '' || (value.length >= STAFF_FIELD_LIMITS.passwordMin && value.length <= STAFF_FIELD_LIMITS.passwordMax && PASSWORD_PATTERN.test(value)), STAFF_MESSAGES.passwordInvalid),
  phone: z.string().trim().max(STAFF_FIELD_LIMITS.phone).refine((value) => value === '' || PHONE_PATTERN.test(value), STAFF_MESSAGES.phoneInvalid),
  roles: z.array(z.string()).min(1, STAFF_MESSAGES.rolesRequired),
  groups: z.array(z.string()),
  confidential: z.boolean(),
  startDate: z.string().min(1, STAFF_MESSAGES.startRequired),
  endDate: z.string(),
})
  .refine((values) => values.endDate === '' || values.startDate === '' || values.endDate >= values.startDate, { path: ['endDate'], message: STAFF_MESSAGES.endBeforeStart })
