import type { Option } from '@app/components/formControls'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { toPhoneDigits } from '@app/utilities/phoneFormat'
import type { CheckEmailFormValues, CheckEmailInput, CheckedEmail, RegistrationOrganization, SignUpFormValues, SignUpInput } from '../types/SignUp.types'

/** The routes the sign-up page links to. */
export const SIGN_UP_PATHS = Object.freeze({ login: '/login' } as const)

/** A new first step. */
export const emptyCheckEmail = (): CheckEmailFormValues => ({ organizationId: '', email: '' })

/** A new second step. */
export const emptySignUp = (): SignUpFormValues => ({ firstName: '', lastName: '', phoneNumber: '', password: '', confirmPassword: '' })

/** The organisations as select options (value = the id as text). */
export const toOrganizationOptions = (organizations: readonly RegistrationOrganization[]): Option[] =>
  organizations.map((organization) => ({ value: idToText(organization.organizationId), label: organization.organizationName }))

/** The body of the e-mail check. */
export const toCheckEmailInput = (values: CheckEmailFormValues): CheckEmailInput => ({ email: values.email.trim(), organizationId: toPositiveInt(values.organizationId) ?? 0 })

/** The name of the checked organisation, for the second step. */
export const organizationNameOf = (organizations: readonly RegistrationOrganization[], organizationId: number): string =>
  organizations.find((organization) => organization.organizationId === organizationId)?.organizationName ?? ''

/** The body of the sign-up: the checked organisation and e-mail; an existing account sends no names and no phone number (the API keeps its own) and the password as typed. */
export const toSignUpInput = (checked: CheckedEmail, values: SignUpFormValues): SignUpInput => ({
  organizationId: checked.organizationId,
  email: checked.email,
  firstName: checked.status === 'Existing' ? '' : values.firstName.trim(),
  lastName: checked.status === 'Existing' ? '' : values.lastName.trim(),
  phoneNumber: checked.status === 'Existing' ? '' : toPhoneDigits(values.phoneNumber),
  password: values.password,
})
