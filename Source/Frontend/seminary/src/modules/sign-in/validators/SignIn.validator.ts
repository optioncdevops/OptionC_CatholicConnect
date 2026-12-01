import { z } from 'zod'

/** Field sizes of the sign-in form (the account e-mail and the password limit of the platform); the API validator is authoritative. */
export const SIGN_IN_FIELD_LIMITS = Object.freeze({ email: 255, password: 40 } as const)

export const SIGN_IN_MESSAGES = Object.freeze({
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email.',
  passwordRequired: 'Password Is Required.',
  passwordTooLong: `Password Can Be At Most ${String(SIGN_IN_FIELD_LIMITS.password)} Characters.`,
} as const)

export const signInSchema = z.object({
  email: z.string().trim().min(1, SIGN_IN_MESSAGES.emailRequired).max(SIGN_IN_FIELD_LIMITS.email).pipe(z.email(SIGN_IN_MESSAGES.emailInvalid)),
  password: z.string().min(1, SIGN_IN_MESSAGES.passwordRequired).max(SIGN_IN_FIELD_LIMITS.password, SIGN_IN_MESSAGES.passwordTooLong),
})
