import { z } from 'zod'

/*
 * The invite / edit dialog of a Local Superior: a preview of the portal user validator (authoritative). Whether the e-mail is free and the house is of the
 * congregation is decided by the server.
 */

/** Column sizes of the user tables (`dbo.UserDetails`: first and last name 100, e-mail 255). */
export const USER_FIELD_LIMITS = Object.freeze({ name: 100, email: 255 } as const)

/** The texts of the rules, the same as the server's. */
export const USER_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  nameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  houseRequired: 'House Is Required.',
} as const)

/** The user dialog. */
export const portalUserSchema = z.object({
  firstName: z.string().trim().min(1, USER_MESSAGES.firstNameRequired).max(USER_FIELD_LIMITS.name, USER_MESSAGES.nameTooLong),
  lastName: z.string().trim().min(1, USER_MESSAGES.lastNameRequired).max(USER_FIELD_LIMITS.name, USER_MESSAGES.nameTooLong),
  email: z
    .string()
    .trim()
    .min(1, USER_MESSAGES.emailRequired)
    .max(USER_FIELD_LIMITS.email, USER_MESSAGES.emailInvalid)
    .refine((value) => z.email().safeParse(value).success, USER_MESSAGES.emailInvalid),
  houseId: z.string().min(1, USER_MESSAGES.houseRequired),
})
