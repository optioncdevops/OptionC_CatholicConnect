import { z } from 'zod'

/*
 * Form rules of the Users tab of the congregation form: a preview of the API validators (`CongregationUserDTOValidator`, `CongregationUserUpdateDTOValidator`,
 * `CongregationUserPasswordDTOValidator`) with the same texts. The server stays authoritative: it also checks that the e-mail is free, and that the province is given
 * when the congregation has provinces and belongs to the congregation.
 */

/** Column sizes of dbo.UserDetails and the password rule of the API. */
export const CONGREGATION_USER_LIMITS = Object.freeze({
  name: 100,
  email: 255,
  passwordMin: 8,
  passwordMax: 40,
} as const)

const PASSWORD_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

/** The texts of the form rules: Title Case sentences that name the field (the same words as the API validators). */
export const CONGREGATION_USER_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: 'First Name Is Too Long.',
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: 'Last Name Is Too Long.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  emailTooLong: 'Email Is Too Long.',
  passwordRequired: 'Password Is Required.',
  passwordTooShort: 'Password Must Be At Least 8 Characters.',
  passwordTooLong: 'Password Is Too Long.',
  passwordWeak: 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  passwordMismatch: 'Password And Confirm Password Do Not Match.',
  newPasswordTooShort: 'New Password Must Be At Least 8 Characters.',
  newPasswordWeak: 'New Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  newPasswordMismatch: 'New Password And Confirm Password Do Not Match.',
} as const)

/** The password rules shared by the add form and the reset dialog; `reset` picks the reset wording ("New Password ..."). */
const checkPassword = (password: string, confirm: string, path: string, ctx: z.RefinementCtx, reset: boolean) => {
  if (password === '') ctx.addIssue({ code: 'custom', path: [path], message: CONGREGATION_USER_MESSAGES.passwordRequired })
  else if (password.length < CONGREGATION_USER_LIMITS.passwordMin) ctx.addIssue({ code: 'custom', path: [path], message: reset ? CONGREGATION_USER_MESSAGES.newPasswordTooShort : CONGREGATION_USER_MESSAGES.passwordTooShort })
  else if (password.length > CONGREGATION_USER_LIMITS.passwordMax) ctx.addIssue({ code: 'custom', path: [path], message: CONGREGATION_USER_MESSAGES.passwordTooLong })
  else if (!PASSWORD_PATTERN.test(password)) ctx.addIssue({ code: 'custom', path: [path], message: reset ? CONGREGATION_USER_MESSAGES.newPasswordWeak : CONGREGATION_USER_MESSAGES.passwordWeak })
  if (confirm !== password) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: reset ? CONGREGATION_USER_MESSAGES.newPasswordMismatch : CONGREGATION_USER_MESSAGES.passwordMismatch })
}

/** The schema of the Add / Edit User dialog; the password is checked only on an add (`isAdd`). */
export const congregationUserSchema = (isAdd: boolean) =>
  z
    .object({
      firstName: z.string().trim().min(1, CONGREGATION_USER_MESSAGES.firstNameRequired).max(CONGREGATION_USER_LIMITS.name, CONGREGATION_USER_MESSAGES.firstNameTooLong),
      lastName: z.string().trim().min(1, CONGREGATION_USER_MESSAGES.lastNameRequired).max(CONGREGATION_USER_LIMITS.name, CONGREGATION_USER_MESSAGES.lastNameTooLong),
      email: z.string().trim().min(1, CONGREGATION_USER_MESSAGES.emailRequired).max(CONGREGATION_USER_LIMITS.email, CONGREGATION_USER_MESSAGES.emailTooLong).refine((value) => z.email().safeParse(value).success, CONGREGATION_USER_MESSAGES.emailInvalid),
      provinceId: z.string(),
      password: z.string(),
      confirmPassword: z.string(),
      isActive: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (isAdd) checkPassword(v.password, v.confirmPassword, 'password', ctx, false)
    })

/** The schema of the Reset Password dialog. */
export const congregationUserPasswordSchema = z
  .object({ newPassword: z.string(), confirmPassword: z.string() })
  .superRefine((v, ctx) => { checkPassword(v.newPassword, v.confirmPassword, 'newPassword', ctx, true) })
