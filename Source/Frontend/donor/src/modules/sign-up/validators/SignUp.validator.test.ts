import { describe, expect, it } from 'vitest'
import { checkEmailSchema, SIGN_UP_FIELD_LIMITS, SIGN_UP_MESSAGES, signUpSchema } from './SignUp.validator'

const STRONG_PASSWORD = 'Abcdef1!'

const newAccount = (overrides: Partial<Record<'firstName' | 'lastName' | 'password' | 'confirmPassword', string>> = {}) => ({
  firstName: 'Anna',
  lastName: 'Joseph',
  password: STRONG_PASSWORD,
  confirmPassword: STRONG_PASSWORD,
  ...overrides,
})

const messagesOf = (result: { success: boolean; error?: { issues: { message: string }[] } }) => result.error?.issues.map((issue) => issue.message) ?? []

describe('SignUp.validator', () => {
  it('uses the Donor API limits (dbo.UserDetails varchar(50), password 8 to 50)', () => {
    expect(SIGN_UP_FIELD_LIMITS).toEqual({ email: 50, firstName: 50, lastName: 50, passwordMin: 8, passwordMax: 50 })
  })

  it('accepts an e-mail of 50 characters and refuses 51', () => {
    const schema = checkEmailSchema(['7'])
    const email50 = `${'a'.repeat(38)}@example.com`
    expect(schema.safeParse({ organizationId: '7', email: email50 }).success).toBe(true)
    expect(messagesOf(schema.safeParse({ organizationId: '7', email: `a${email50}` }))).toContain(SIGN_UP_MESSAGES.emailTooLong)
  })

  it('refuses an organisation that is not in the list', () => {
    expect(messagesOf(checkEmailSchema(['7']).safeParse({ organizationId: '8', email: 'a@example.com' }))).toContain(SIGN_UP_MESSAGES.organizationRequired)
  })

  it('accepts names of 50 characters and refuses 51', () => {
    const schema = signUpSchema('New')
    expect(schema.safeParse(newAccount({ firstName: 'a'.repeat(50), lastName: 'b'.repeat(50) })).success).toBe(true)
    const messages = messagesOf(schema.safeParse(newAccount({ firstName: 'a'.repeat(51), lastName: 'b'.repeat(51) })))
    expect(messages).toContain(SIGN_UP_MESSAGES.firstNameTooLong)
    expect(messages).toContain(SIGN_UP_MESSAGES.lastNameTooLong)
  })

  it('refuses a weak new password and a mismatched confirmation', () => {
    const schema = signUpSchema('New')
    expect(messagesOf(schema.safeParse(newAccount({ password: 'abcdefgh', confirmPassword: 'abcdefgh' })))).toContain(SIGN_UP_MESSAGES.passwordWeak)
    expect(messagesOf(schema.safeParse(newAccount({ confirmPassword: 'Other1!x' })))).toContain(SIGN_UP_MESSAGES.confirmPasswordMismatch)
  })

  it('asks an existing account for its password only, without the strength rule', () => {
    const schema = signUpSchema('Existing')
    expect(schema.safeParse({ firstName: '', lastName: '', password: 'short', confirmPassword: '' }).success).toBe(true)
    expect(messagesOf(schema.safeParse({ firstName: '', lastName: '', password: '', confirmPassword: '' }))).toContain(SIGN_UP_MESSAGES.passwordRequired)
  })
})
