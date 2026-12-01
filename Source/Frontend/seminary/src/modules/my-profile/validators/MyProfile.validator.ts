import { z } from 'zod'

/** Field sizes of the person's own details (the platform's person columns); the API validator is authoritative. */
export const MY_PROFILE_FIELD_LIMITS = Object.freeze({ name: 100, phone: 14, password: 40, passwordMin: 8 } as const)

/** A US phone as the masked field types it: (999) 999-9999. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
/** A password needs a letter and a digit. */
const PASSWORD_PATTERN = /^(?=.*[A-Za-z])(?=.*\d).+$/

export const MY_PROFILE_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  phoneInvalid: 'Enter A Valid Phone Number.',
  currentRequired: 'Current Password Is Required.',
  newRequired: 'New Password Is Required.',
  newWeak: `New Password Needs At Least ${String(MY_PROFILE_FIELD_LIMITS.passwordMin)} Characters With A Letter And A Number.`,
  confirmRequired: 'Confirm Password Is Required.',
  confirmMismatch: 'Confirm Password Must Match The New Password.',
} as const)

export const myProfileSchema = z.object({
  firstName: z.string().trim().min(1, MY_PROFILE_MESSAGES.firstNameRequired).max(MY_PROFILE_FIELD_LIMITS.name),
  lastName: z.string().trim().min(1, MY_PROFILE_MESSAGES.lastNameRequired).max(MY_PROFILE_FIELD_LIMITS.name),
  phone: z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), MY_PROFILE_MESSAGES.phoneInvalid),
})

export const changePasswordSchema = z.object({
  currentPassword: z.string().min(1, MY_PROFILE_MESSAGES.currentRequired).max(MY_PROFILE_FIELD_LIMITS.password),
  newPassword: z.string().min(1, MY_PROFILE_MESSAGES.newRequired).max(MY_PROFILE_FIELD_LIMITS.password)
    .refine((value) => value.length >= MY_PROFILE_FIELD_LIMITS.passwordMin && PASSWORD_PATTERN.test(value), MY_PROFILE_MESSAGES.newWeak),
  confirmPassword: z.string().min(1, MY_PROFILE_MESSAGES.confirmRequired),
}).refine((values) => values.confirmPassword === '' || values.confirmPassword === values.newPassword, { path: ['confirmPassword'], message: MY_PROFILE_MESSAGES.confirmMismatch })
