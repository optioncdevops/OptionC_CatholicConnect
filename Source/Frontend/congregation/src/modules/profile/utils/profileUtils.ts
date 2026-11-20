import { joinFilled } from '@app/utilities/valueConvert'
import type { ChangePasswordFormValues, ProfileDetails } from '../types/Profile.types'

/** An empty change password form. */
export const emptyChangePassword = (): ChangePasswordFormValues => ({ currentPassword: '', newPassword: '', confirmPassword: '' })

/** The full name of the profile ("First Last"). */
export const profileFullName = (details: ProfileDetails): string => joinFilled([details.firstName, details.lastName], ' ')

/** The congregation type as text (1 Men, 2 Women; '' when unknown). */
export const congregationTypeText = (type: number | undefined): string => (type === 1 ? 'Men' : type === 2 ? 'Women' : '')
