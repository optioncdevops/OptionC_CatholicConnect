export type { MyProfile, MyProfileInput } from '@prototype'

export interface MyProfileValues {
  firstName: string
  lastName: string
  phone: string
}

export interface ChangePasswordValues {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}
