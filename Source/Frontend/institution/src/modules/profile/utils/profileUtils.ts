import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import type { ChangePasswordFormValues, ProfileDetails, ProfileFormValues, ProfileInput } from '../types/Profile.types'

/** An empty My Profile form (before the details have loaded). */
export const emptyProfile = (): ProfileFormValues => ({ firstName: '', lastName: '', email: '' })

/** The form values of the loaded details. */
export const toProfileFormValues = (details: ProfileDetails): ProfileFormValues => ({ firstName: details.firstName, lastName: details.lastName, email: details.email })

/** The body of a save: the names without the spaces around them (the e-mail is not sent). */
export const toProfileInput = (values: ProfileFormValues): ProfileInput => ({ firstName: values.firstName.trim(), lastName: values.lastName.trim() })

/** The full name the header shows after a save ("First Last"). */
export const profileFullName = (input: ProfileInput): string => joinFilled([input.firstName, input.lastName], ' ')

/** The last sign-in (a UTC time from the API) as display text in the browser's time zone; `-` when the account has none yet. */
export const lastSignInText = (details: ProfileDetails | undefined): string => formatUtcDateTime(details?.lastSignInAt)

/** An empty change password form. */
export const emptyChangePassword = (): ChangePasswordFormValues => ({ currentPassword: '', newPassword: '', confirmPassword: '' })
