import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { AccountSection, ChangePasswordFormValues, ContactFormValues, ContactInput, DirectoryListing, DirectoryListingInput, DirectoryListingOption, Profile } from '../types/Profile.types'

/** The Member role of the Parish API (`PrimaryRoleId` 10): a member has no signature (the API answers 403), so My Profile hides the signature card. */
export const PROFILE_MEMBER_ROLE_ID = 10

/** An empty change password form. */
export const emptyChangePassword = (): ChangePasswordFormValues => ({ currentPassword: '', newPassword: '', confirmPassword: '' })

/** The full name of the user. */
export const profileFullName = (profile: Pick<Profile, 'firstName' | 'lastName'>): string => `${profile.firstName} ${profile.lastName ?? ''}`.trim()

/** An address as one line for the read-only card: the filled parts joined with commas, or `-` when nothing is filled. */
export const addressLine = (parts: (string | null | undefined)[]): string => joinFilled(parts)

/** A new Contact Details form: nothing typed, the physical address the same as the mailing one. */
export const emptyContact = (): ContactFormValues => ({
  mobile: '',
  mailingAddressLine1: '',
  mailingAddressLine2: '',
  mailingCity: '',
  mailingStateId: '',
  mailingCountryId: '',
  mailingZipCode: '',
  isPhysicalSameAsMailing: true,
  physicalAddressLine1: '',
  physicalAddressLine2: '',
  physicalCity: '',
  physicalStateId: '',
  physicalCountryId: '',
  physicalZipCode: '',
})

/** Fills the Contact Details form from the profile (a missing value is an empty field; the ids become text for the selects). */
export const toContactFormValues = (profile: Profile): ContactFormValues => ({
  mobile: formatUsPhone(profile.mobile),
  mailingAddressLine1: profile.mailingAddressLine1 ?? '',
  mailingAddressLine2: profile.mailingAddressLine2 ?? '',
  mailingCity: profile.mailingCity ?? '',
  mailingStateId: idToText(profile.mailingStateId),
  mailingCountryId: idToText(profile.mailingCountryId),
  mailingZipCode: formatUsZip(profile.mailingZipCode),
  isPhysicalSameAsMailing: profile.isPhysicalSameAsMailing,
  physicalAddressLine1: profile.physicalAddressLine1 ?? '',
  physicalAddressLine2: profile.physicalAddressLine2 ?? '',
  physicalCity: profile.physicalCity ?? '',
  physicalStateId: idToText(profile.physicalStateId),
  physicalCountryId: idToText(profile.physicalCountryId),
  physicalZipCode: formatUsZip(profile.physicalZipCode),
})

/** The body of a contact save: the trimmed texts, the ids as numbers (a blank select is left out), the physical fields only when they differ. */
export const toContactInput = (values: ContactFormValues): ContactInput => {
  const input: ContactInput = {
    mobile: values.mobile.trim(),
    mailingAddressLine1: values.mailingAddressLine1.trim(),
    mailingAddressLine2: values.mailingAddressLine2.trim() || undefined,
    mailingCity: values.mailingCity.trim(),
    mailingStateId: toPositiveInt(values.mailingStateId),
    mailingCountryId: toPositiveInt(values.mailingCountryId) ?? 0,
    mailingZipCode: values.mailingZipCode.trim(),
    isPhysicalSameAsMailing: values.isPhysicalSameAsMailing,
  }
  if (!values.isPhysicalSameAsMailing) {
    input.physicalAddressLine1 = values.physicalAddressLine1.trim()
    input.physicalAddressLine2 = values.physicalAddressLine2.trim() || undefined
    input.physicalCity = values.physicalCity.trim()
    input.physicalStateId = toPositiveInt(values.physicalStateId)
    input.physicalCountryId = toPositiveInt(values.physicalCountryId)
    input.physicalZipCode = values.physicalZipCode.trim()
  }
  return input
}

/** The route of Account & Security (opened from My Profile). */
export const ACCOUNT_SECURITY_PATH = '/account-security'

/** The route of My Profile (Account & Security links back to it). */
export const PROFILE_PATH = '/profile'

/** The sections of Account & Security in the order of the design; `built` is false for a section whose API does not exist yet. */
export const ACCOUNT_SECTIONS: readonly { key: AccountSection; id: string; label: string; built: boolean }[] = [
  { key: 'preferences', id: 'tabAccountPreferences', label: 'User Preferences', built: false },
  { key: 'password', id: 'tabAccountPassword', label: 'Change Password', built: true },
  { key: 'mfa', id: 'tabAccountMfa', label: 'Multi-Factor Authentication', built: false },
  { key: 'privacy', id: 'tabAccountPrivacy', label: 'Privacy Settings', built: true },
  { key: 'communication', id: 'tabAccountCommunication', label: 'Communication Preferences', built: false },
  { key: 'language', id: 'tabAccountLanguage', label: 'Language Settings', built: false },
  { key: 'history', id: 'tabAccountHistory', label: 'Login History', built: false },
  { key: 'devices', id: 'tabAccountDevices', label: 'Device Management', built: false },
]

/** The Community Directory switches under "List My Household", in the order of the design. */
export const DIRECTORY_LISTING_OPTIONS: readonly { key: DirectoryListingOption; id: string; label: string }[] = [
  { key: 'showChildren', id: 'chkListingShowChildren', label: "Children's First Names" },
  { key: 'showPhone', id: 'chkListingShowPhone', label: 'Phone Number' },
  { key: 'showEmail', id: 'chkListingShowEmail', label: 'Email Address' },
  { key: 'showAddress', id: 'chkListingShowAddress', label: 'Street Address' },
  { key: 'showMinistries', id: 'chkListingShowMinistries', label: 'My Ministries' },
  { key: 'allowMessages', id: 'chkListingAllowMessages', label: 'Portal Messages' },
]

/** The body of a listing save: the stored choices with one switch changed. */
export const withListingChange = (listing: DirectoryListing, key: keyof DirectoryListingInput, value: boolean): DirectoryListingInput => ({
  isListed: listing.isListed,
  showChildren: listing.showChildren,
  showPhone: listing.showPhone,
  showEmail: listing.showEmail,
  showAddress: listing.showAddress,
  showMinistries: listing.showMinistries,
  allowMessages: listing.allowMessages,
  [key]: value,
})
