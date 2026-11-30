import type { ChangePasswordValues, MyProfile, MyProfileValues } from '../types/MyProfile.types'

export const toMyProfileValues = (profile: MyProfile | undefined): MyProfileValues => ({ firstName: profile?.firstName ?? '', lastName: profile?.lastName ?? '', phone: profile?.phone ?? '' })

export const EMPTY_PASSWORD_VALUES: ChangePasswordValues = { currentPassword: '', newPassword: '', confirmPassword: '' }
