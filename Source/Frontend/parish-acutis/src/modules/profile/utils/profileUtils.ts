import type { ChangePasswordFormValues, ProfileDetails } from '../types/Profile.types'

/** An empty change password form. */
export const emptyChangePassword = (): ChangePasswordFormValues => ({ currentPassword: '', newPassword: '', confirmPassword: '' })

/** The gender of the profile as text: Male for 0, Female for 1, empty when it is not set (the details card then shows a dash). */
export const profileGenderText = (gender: ProfileDetails['gender']): string => (gender === 0 ? 'Male' : gender === 1 ? 'Female' : '')

/** The full name of the profile: first, middle and last name without the empty parts. */
export const profileFullName = (details: ProfileDetails): string => [details.firstName, details.middleName, details.lastName].filter((part) => part).join(' ')
