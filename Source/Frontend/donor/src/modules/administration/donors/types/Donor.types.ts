import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** The role ids the donor screens use: an Admin of the organisation (2) and a donor (3). */
export type DonorRoleId = 2 | 3

/** A row of the donor list (`Donor/GetList`): members of the token's organisation with access, Admins included. */
/** `Donor/GetDateRange`: the earliest and latest joined date (MemberSince) of the listed donors (the default of the Joined Date From / To filter), null when there is none. */
export interface DonorDateRange {
  dateFrom: string | null
  dateTo: string | null
}

export interface DonorSummary {
  userId: number
  firstName: string
  lastName: string
  gender: number | null
  email: string
  phoneNumber: string | null
  hasPhoto: boolean
  roleId: number
  isDmsRoleChanged: boolean
  joinedDate: string | null
}

/** The query of the donor list: the paged query plus the join-date range (`yyyy-MM-dd`). */
export interface DonorListQuery extends PageQuery {
  dateFrom?: string
  dateTo?: string
}

/** A donor's whole profile and My History (`Donor/GetById`, `Profile/Get`); state and country are ids with their names beside them. */
export interface DonorProfile {
  userId: number
  firstName: string
  lastName: string
  gender: number | null
  email: string
  phoneNumber: string | null
  hasPhoto: boolean
  homeNumber: string | null
  workNumber: string | null
  dateOfBirth: string | null
  physicalAddress1: string | null
  physicalAddress2: string | null
  physicalCity: string | null
  physicalState: number | null
  physicalStateName: string | null
  physicalZipCode: string | null
  physicalCountry: number | null
  physicalCountryName: string | null
  sameAsPhysicalAddress: boolean
  mailingAddress1: string | null
  mailingAddress2: string | null
  mailingCity: string | null
  mailingState: number | null
  mailingStateName: string | null
  mailingZipCode: string | null
  mailingCountry: number | null
  mailingCountryName: string | null
  educationLevel: string | null
  collegeAttended: string | null
  highSchoolAttended: string | null
  occupation: string | null
  interests: string | null
  referredBy: string | null
  referredOn: string | null
  referredThrough: string | null
  joinedOn: string | null
}

/** The profile fields of `Donor/Create`, `Donor/Update` and `Profile/Update` (JSON): ids for state and country, digits for the phones, dates `yyyy-MM-dd`. */
export interface DonorProfileInput {
  firstName: string
  lastName: string
  gender: number | null
  phoneNumber: string
  homeNumber: string | null
  workNumber: string | null
  dateOfBirth: string | null
  physicalAddress1: string | null
  physicalAddress2: string | null
  physicalCity: string | null
  physicalState: number | null
  physicalZipCode: string | null
  physicalCountry: number | null
  sameAsPhysicalAddress: boolean
  mailingAddress1: string | null
  mailingAddress2: string | null
  mailingCity: string | null
  mailingState: number | null
  mailingZipCode: string | null
  mailingCountry: number | null
  educationLevel: string | null
  collegeAttended: string | null
  highSchoolAttended: string | null
  occupation: string | null
  interests: string | null
}

/** The body of `Donor/Create`: the profile, the e-mail and the first password the Admin types. */
export interface DonorCreateInput extends DonorProfileInput {
  email: string
  password: string
}

/** The body of `Donor/Update`: no e-mail and no password. */
export interface DonorUpdateInput extends DonorProfileInput {
  donorId: number
}

/** The answer of `Donor/Create` (1 new account, 5 an existing account joined, 6 a deleted member restored). */
export interface DonorCreated {
  outcome: number
  userId: number
}

/** The body of `Donor/SetPassword`. */
export interface DonorPasswordInput {
  donorId: number
  newPassword: string
}

/** The body of `Donor/ChangeRole` (2 promote, 3 demote). */
export interface DonorRoleInput {
  donorId: number
  roleId: DonorRoleId
}

/** A row of `Donor/GetGroups` (the groups of the organisation). */
export interface DonorGroup {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
  createdDate: string | null
  purpose: string | null
  activeMemberCount: number
}

/** A donation made for a group (`Donation/GetGroupDonations`): online paid, cash, gifts with their estimate and approved checks. */
export interface GroupDonation {
  sourceId: number
  recordId: number
  lineId: number | null
  donorId: number
  donorName: string
  email: string
  eventId: number
  eventName: string
  isOrgDonation: boolean
  categoryName: string
  donatedOn: string | null
  donationTypeId: number
  donationTypeName: string
  isInKind: boolean
  giftName: string
  quantity: number | null
  amount: number
}

/** A page of the group donations with the sum of `amount` over every donation of the group. */
export interface GroupDonationPage extends PagedResult<GroupDonation> {
  totalAmount: number
}

/** The query of `Donation/GetGroupDonations` (sorted by `date`, newest first by default). */
export interface GroupDonationQuery extends PageQuery {
  groupId: number
}

/** A member of a group (`Donor/GetGroupMembers`); `name` is "Last, First", empty for an invitation of an unknown e-mail. */
export interface DonorGroupMember {
  name: string
  email: string
  statusName: string
  joinedOn: string | null
  isGroupAdmin: boolean
}

/** A row of `Donor/GetRights` (role-3 members who have signed in once). */
export interface DonorRight {
  userId: number
  name: string
  email: string
  isDmsAccess: boolean
}

/** One changed row of the Donor Rights page. */
export interface DonorRightItem {
  userId: number
  isDmsAccess: boolean
}

/** The body of `Donor/SaveRights`. */
export interface DonorRightsInput {
  items: DonorRightItem[]
}

/** An entry of a look-up list (`Lookup/GetStates`, `Lookup/GetCountries`). */
export interface LookupItem {
  id: number
  name: string
  code: string
}

/** What the edit route receives in `location.state` (rule F-22). */
export interface DonorRouteState {
  id: number
}

/** The values of the profile form: everything as text (ids and gender as their text, phones as digits), the photo as the chosen files (none or one). */
export interface DonorFormValues {
  firstName: string
  lastName: string
  email: string
  gender: string
  phoneNumber: string
  homeNumber: string
  workNumber: string
  dateOfBirth: string
  physicalAddress1: string
  physicalAddress2: string
  physicalCity: string
  physicalState: string
  physicalZipCode: string
  physicalCountry: string
  sameAsPhysicalAddress: boolean
  mailingAddress1: string
  mailingAddress2: string
  mailingCity: string
  mailingState: string
  mailingZipCode: string
  mailingCountry: string
  educationLevel: string
  collegeAttended: string
  highSchoolAttended: string
  occupation: string
  interests: string
  password: string
  confirmPassword: string
  photo: File[]
}

/** The values of the Set Password dialog. */
export interface DonorPasswordFormValues {
  newPassword: string
  confirmPassword: string
}

/** The 19 columns of an import row as text (`DonorImport/Validate` answers them normalised: dates MM/dd/yyyy, gender M / F / O, numbers as digits, state code in upper case). */
export interface DonorImportFields {
  firstName: string
  lastName: string
  gender: string
  email: string
  dateOfBirth: string
  phoneNumber: string
  joinDate: string
  physicalAddress1: string
  physicalAddress2: string
  physicalCity: string
  physicalState: string
  physicalZipCode: string
  homeNumber: string
  workNumber: string
  educationLevel: string
  collegeAttended: string
  highSchoolAttended: string
  occupation: string
  interests: string
}

/** A row of the import as `DonorImport/Commit` takes it: the worksheet row and the 19 columns. */
export interface DonorImportRow extends DonorImportFields {
  rowNumber: number
}

/** An error of an import row (`field` is the camelCase column name). */
export interface DonorImportFieldError {
  field: string
  message: string
}

/** A row of the preview: the row, the status of its e-mail (New, Member, Existing, Deleted, Unavailable, or empty) and its errors. */
export interface DonorImportPreviewRow extends DonorImportRow {
  emailStatus: string
  errors: DonorImportFieldError[]
}

/** The answer of `DonorImport/Validate`, and the body of a Commit refused for row errors (422). */
export interface DonorImportPreview {
  rows: DonorImportPreviewRow[]
  validCount: number
  errorCount: number
}

/** The body of `DonorImport/Commit`: the edited preview rows. */
export interface DonorImportCommitInput {
  rows: DonorImportRow[]
}

/** The answer of `DonorImport/Commit`. */
export interface DonorImportCommitted {
  outcome: number
  createdCount: number
  joinedCount: number
  skippedCount: number
}

/** A row of the Revert Last Import list (`DonorImport/GetRevertList`). */
export interface DonorRevertItem {
  userId: number
  name: string
  email: string
}

/** The answer of `DonorImport/Revert`. */
export interface DonorImportReverted {
  outcome: number
  revertedCount: number
}
