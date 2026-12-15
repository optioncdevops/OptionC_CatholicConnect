import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { BadgeTone } from '@app/components/ui'
import type { AccountSection, ChangePasswordFormValues, ContactFormValues, ContactInput, DirectoryListing, DirectoryListingInput, DirectoryListingOption, MemberContactFormValues, MemberContactInput, MemberProfile, Profile } from '../types/Profile.types'

/** The Member role of the Parish API (`PrimaryRoleId` 10): a member has no signature (the API answers 403), so My Profile hides the signature card. */
export const PROFILE_MEMBER_ROLE_ID = 10

/** The genders of a member by their number (0 male, 1 female). */
const GENDERS: readonly { value: number; label: string }[] = Object.freeze([{ value: 0, label: 'Male' }, { value: 1, label: 'Female' }])

/** The marital statuses of a member by their number (1 single, 2 married). */
const MARITAL_STATUSES: readonly { value: number; label: string }[] = Object.freeze([{ value: 1, label: 'Single' }, { value: 2, label: 'Married' }])

/** The gender of a member as text, or '' when none is stored. */
export const memberGenderName = (gender: number | null): string => GENDERS.find((item) => item.value === gender)?.label ?? ''

/** The marital status of a member as text, or '' when none is stored. */
export const memberMaritalStatusName = (maritalStatus: number | null): string => MARITAL_STATUSES.find((item) => item.value === maritalStatus)?.label ?? ''

/** The full name of a member with the prefix and the middle name. */
export const memberFullName = (member: Pick<MemberProfile, 'prefixName' | 'firstName' | 'middleName' | 'lastName'>): string =>
  joinFilled([member.prefixName, member.firstName, member.middleName, member.lastName], ' ')

/** The tone of a member status badge: green when active, grey when inactive. */
export const memberStatusTone = (isActive: boolean): BadgeTone => (isActive ? 'success' : 'neutral')

/** Fills the member's Edit Contact dialog from the member (a missing value is an empty field). */
export const toMemberContactFormValues = (member: MemberProfile): MemberContactFormValues => ({ mobile: formatUsPhone(member.mobile), email: member.email ?? '' })

/** The body of the member's contact save: the trimmed mobile number and the e-mail (left out when blank, which clears it). */
export const toMemberContactInput = (values: MemberContactFormValues): MemberContactInput => ({ mobile: values.mobile.trim(), email: emptyToUndefined(values.email) })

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
