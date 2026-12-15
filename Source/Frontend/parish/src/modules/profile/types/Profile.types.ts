/**
 * The profile of the signed-in user (`Profile/GetProfile`): the account (read only on the page), the contact details (null fields until the user saves
 * them) with the state and country names, and whether a photo is stored.
 */
export interface Profile {
  userId: number
  firstName: string
  lastName: string | null
  email: string
  roleName: string
  parishName: string | null
  mobile: string | null
  mailingAddressLine1: string | null
  mailingAddressLine2: string | null
  mailingCity: string | null
  mailingStateId: number | null
  mailingStateName: string | null
  mailingCountryId: number | null
  mailingCountryName: string | null
  mailingZipCode: string | null
  isPhysicalSameAsMailing: boolean
  physicalAddressLine1: string | null
  physicalAddressLine2: string | null
  physicalCity: string | null
  physicalStateId: number | null
  physicalStateName: string | null
  physicalCountryId: number | null
  physicalCountryName: string | null
  physicalZipCode: string | null
  hasPhoto: boolean
}

/** A country of the Contact Details dialog (`Profile/GetProfileOptions`); `hasStates` says a state is required. */
export interface ProfileCountryOption {
  countryId: number
  countryName: string
  hasStates: boolean
}

/** A state of the Contact Details dialog with its country (`Profile/GetProfileOptions`). */
export interface ProfileStateOption {
  stateId: number
  countryId: number
  stateName: string
}

/** The answer of `Profile/GetProfileOptions`: the countries and the states in one call. */
export interface ProfileOptions {
  countries: ProfileCountryOption[]
  states: ProfileStateOption[]
}

/** The body of `Profile/UpdateContact`: the mobile number, the mailing address and, unless it is the same, the physical address. The API knows the user. */
export interface ContactInput {
  mobile: string
  mailingAddressLine1: string
  mailingAddressLine2?: string
  mailingCity: string
  mailingStateId?: number
  mailingCountryId: number
  mailingZipCode: string
  isPhysicalSameAsMailing: boolean
  physicalAddressLine1?: string
  physicalAddressLine2?: string
  physicalCity?: string
  physicalStateId?: number
  physicalCountryId?: number
  physicalZipCode?: string
}

/** The values of the Contact Details dialog: every text as text, the selects as the id text (empty when none), the switch as a boolean. */
export interface ContactFormValues {
  mobile: string
  mailingAddressLine1: string
  mailingAddressLine2: string
  mailingCity: string
  mailingStateId: string
  mailingCountryId: string
  mailingZipCode: string
  isPhysicalSameAsMailing: boolean
  physicalAddressLine1: string
  physicalAddressLine2: string
  physicalCity: string
  physicalStateId: string
  physicalCountryId: string
  physicalZipCode: string
}

/**
 * The member linked to the signed-in account (`MemberProfile/GetMyMemberProfile`, `member`, script 885): the personal details kept by the parish office,
 * the contact the member may update, the family, household and parish, whether the parish lets the member update the contact and photo, and whether a
 * photo is stored. Gender 0 male / 1 female; marital status 1 single / 2 married.
 */
export interface MemberProfile {
  id: number
  code: string
  prefixName: string | null
  firstName: string
  middleName: string | null
  lastName: string
  /** ISO date. */
  dateOfBirth: string | null
  gender: number | null
  maritalStatus: number | null
  bloodGroupName: string | null
  ethnicityName: string | null
  relationshipName: string
  email: string | null
  mobile: string | null
  isActive: boolean
  /** ISO date the member was registered. */
  memberSince: string
  familyCode: string
  familyName: string
  /** ISO date. */
  familyRegisteredOn: string | null
  isHead: boolean
  parishName: string
  missionParishName: string | null
  householdCode: string | null
  householdName: string | null
  /** The parish lets a member update their own mobile number, e-mail and photo (General Settings); otherwise the member view is read only. */
  canEditContact: boolean
  hasPhoto: boolean
}

/** One member of the signed-in member's family (`MemberProfile/GetMyMemberProfile`, `members`, the head first): the name, relationship, flags and status only (owner decision F16). */
export interface MemberProfileFamilyMember {
  id: number
  fullName: string
  relationshipName: string
  isHead: boolean
  isSelf: boolean
  isActive: boolean
  hasPhoto: boolean
}

/** The answer of `MemberProfile/GetMyMemberProfile`: the member (null when the account has no live member) and the family's members. */
export interface MyMemberProfile {
  member: MemberProfile | null
  members: MemberProfileFamilyMember[]
}

/** The body of `MemberProfile/UpdateMyMemberContact`: the member's own mobile number and e-mail (an empty e-mail clears it; the sign-in e-mail never changes). */
export interface MemberContactInput {
  mobile: string
  email?: string
}

/** The values of the Edit Contact dialog of the member view. */
export interface MemberContactFormValues {
  mobile: string
  email: string
}

/** The change password form (`Authentication/ChangePassword`). */
export interface ChangePasswordInput {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}

/** The values of the change password form: the same three texts the API receives. */
export type ChangePasswordFormValues = ChangePasswordInput

/** The body of `Profile/SendEmailChangeCode`: the new sign-in email the six-digit code is mailed to. An email another account uses is a 409, a resend within a minute a 422. */
export interface SendEmailChangeCodeInput {
  email: string
}

/** The body of `Profile/ChangeEmail`: the new sign-in email and the code mailed to it. A wrong, expired or exhausted code is a 422, an email another account uses a 409. */
export interface ChangeEmailInput extends SendEmailChangeCodeInput {
  code: string
}

/** The values of the Change Email dialog: the same two texts the API receives. */
export type ChangeEmailFormValues = ChangeEmailInput

/** The body of `Profile/UpdateMobile`: only the mobile number; the addresses are left as they are. */
export interface MobileInput {
  mobile: string
}

/** The value of the Change Number dialog. */
export type MobileFormValues = MobileInput

/** The sections of Account & Security, in the order of the design. */
export type AccountSection = 'preferences' | 'password' | 'mfa' | 'privacy' | 'communication' | 'language' | 'history' | 'devices'

/** The Community Directory listing choices of the user's household (the body of `CommunityDirectory/SaveMyDirectoryListing`): the API applies them for every viewer. */
export interface DirectoryListingInput {
  isListed: boolean
  showChildren: boolean
  showPhone: boolean
  showEmail: boolean
  showAddress: boolean
  showMinistries: boolean
  allowMessages: boolean
}

/** The listing of the signed-in user's household (`CommunityDirectory/GetMyDirectoryListing`; null when the user belongs to no family of the parish). */
export interface DirectoryListing extends DirectoryListingInput {
  familyId: number
  familyName: string
}

/** A listing switch other than "List My Household". */
export type DirectoryListingOption = Exclude<keyof DirectoryListingInput, 'isListed'>
