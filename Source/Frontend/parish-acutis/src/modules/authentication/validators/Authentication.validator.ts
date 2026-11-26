import { z } from 'zod'

/** The limits of `SignInDTOValidator` (the e-mail column size and the longest password); the API is authoritative. */
export const AUTHENTICATION_FIELD_LIMITS = Object.freeze({ email: 255, passwordMax: 40 } as const)

/** The texts of the sign-in form: the same Title Case sentences the API sends. */
export const AUTHENTICATION_MESSAGES = Object.freeze({
  emailRequired: 'Email Is Required.',
  emailTooLong: 'Email Is Too Long.',
  emailInvalid: 'Enter A Valid Email Address.',
  passwordRequired: 'Password Is Required.',
  passwordTooLong: 'Password Is Too Long.',
} as const)

/**
 * A preview of the server rules: the password strength rule applies when a password is set, not at sign-in, so an account with an older
 * password can still sign in. An empty field shows only its "Is Required" message.
 */
export const signInSchema = z.object({
  email: z.string().trim().min(1, AUTHENTICATION_MESSAGES.emailRequired).max(AUTHENTICATION_FIELD_LIMITS.email, AUTHENTICATION_MESSAGES.emailTooLong).pipe(z.email(AUTHENTICATION_MESSAGES.emailInvalid)),
  password: z.string().min(1, AUTHENTICATION_MESSAGES.passwordRequired).max(AUTHENTICATION_FIELD_LIMITS.passwordMax, AUTHENTICATION_MESSAGES.passwordTooLong),
})

export type SignInFormValues = z.infer<typeof signInSchema>
