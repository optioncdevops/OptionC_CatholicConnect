import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { ApiError } from '@app/config/httpClient'
import { isoDatePart } from '@app/utilities/dateFormat'
import { formatUsZip } from '@app/utilities/inputFormat'
import { toPhoneDigits } from '@app/utilities/phoneFormat'
import { emptyToUndefined, idToText, joinFilled, toFileNamePart, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  GroupDonation,
  DonorCreateInput, DonorFormValues, DonorImportFields, DonorImportPreview, DonorImportPreviewRow, DonorImportRow, DonorProfile, DonorProfileInput,
  DonorRoleId, DonorRouteState, DonorSummary, DonorUpdateInput, LookupItem,
} from '../types/Donor.types'

/** The paths of the donor screens (rule F-22): the list, the add and edit forms (the id travels in `location.state`), Import Donors and My Profile. */
export const DONOR_PATHS = Object.freeze({
  list: '/donors',
  add: '/donors/add',
  edit: '/donors/edit',
  import: '/donors/import',
  profile: '/profile',
  /** The single donor view of the donation screens (the donor id in `location.state` as `{ donorId }`). */
  donations: '/donations/donor',
} as const)

/** The roles a donor row can hold (`roleId`). */
export const DONOR_ROLE = Object.freeze({ admin: 2, donor: 3 } as const)

/** The country a new profile starts with: the United States, id 1, the first of `Lookup/GetCountries`. */
export const DEFAULT_COUNTRY_ID = 1

/** The Gender choices (legacy: Male, Female, Others; the value is the id the API stores). */
export const GENDER_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Male' },
  { value: '2', label: 'Female' },
  { value: '3', label: 'Others' },
])

/** The label of a gender id, or `undefined` when there is none. */
export const genderLabel = (gender: number | null | undefined): string | undefined => GENDER_OPTIONS.find((option) => option.value === idToText(gender))?.label

/** The label of a row's role. */
export const roleLabel = (roleId: number): string => (roleId === DONOR_ROLE.admin ? 'Admin' : 'Donor')

/** The Role choices of Add Donor (the value is the role id the API stores; legacy roles 2 Admin and 3 Donor). */
export const ROLE_OPTIONS: readonly Option[] = Object.freeze([
  { value: idToText(DONOR_ROLE.donor), label: 'Donor' },
  { value: idToText(DONOR_ROLE.admin), label: 'Admin' },
])

/** The role id of the Role choice; Donor for anything else (the validator refuses it first). */
const toRoleId = (text: string): DonorRoleId => (toPositiveInt(text) === DONOR_ROLE.admin ? DONOR_ROLE.admin : DONOR_ROLE.donor)

/** The label of a row's status (Active, or Inactive for a member who cannot sign in). */
export const statusLabel = (isActive: boolean): string => (isActive ? 'Active' : 'Inactive')

/** "Last, First" as the legacy lists show a person. */
/** The gift-type id of a donation (`donationTypeId` 2). */
const GIFT_DONATION_TYPE = 2

/** The stable row key of a group donation (its source, record and line). */
export const groupDonationRowKey = (row: GroupDonation): string => `${String(row.sourceId)}-${String(row.recordId)}-${idToText(row.lineId)}`

/** The event of a group donation, or its category for an organisation donation (legacy EventName / CategoryName). */
export const groupDonationFor = (row: GroupDonation): string => (row.isOrgDonation ? row.categoryName : row.eventName) || '-'

/** The legacy Gift Type of a group donation: the item or gift text of a gift, else "By Cash", "By Check", "By CC" or "By eCheck". */
export const groupDonationGiftType = (row: GroupDonation): string =>
  (row.donationTypeId === GIFT_DONATION_TYPE ? row.giftName || row.donationTypeName : row.donationTypeName || row.giftName) || '-'

export const donorName = (donor: Pick<DonorSummary, 'firstName' | 'lastName'>): string => joinFilled([donor.lastName, donor.firstName])

/** The legacy row rules of the donor list (the server enforces them again): only a donor can be deleted, promoted, activated or deactivated. */
export const canDeleteDonor = (row: DonorSummary): boolean => row.roleId === DONOR_ROLE.donor
export const canPromoteDonor = (row: DonorSummary): boolean => row.roleId === DONOR_ROLE.donor
export const canChangeDonorStatus = (row: DonorSummary): boolean => row.roleId === DONOR_ROLE.donor

/** Only an Admin promoted from donor can be demoted, and never the signed-in user. */
export const canDemoteDonor = (row: DonorSummary, currentUserId: number | undefined): boolean =>
  row.roleId === DONOR_ROLE.admin && row.isDmsRoleChanged && row.userId !== currentUserId

/** The donor an edit was opened for, from `location.state`; `undefined` when the state is missing or holds no id. */
export const donorIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state as DonorRouteState
  return typeof id === 'number' && id > 0 ? id : undefined
}

/** The paged query of a server-bound table (rule F-14). */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The State and Country selects: the profile stores the id, so the value is the id as text. */
export const lookupOptions = (items: readonly LookupItem[]): Option[] => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** A new form: the United States as both countries, the role Donor, everything else empty. */
export const emptyDonor = (): DonorFormValues => ({
  firstName: '', lastName: '', email: '', gender: '', phoneNumber: '', homeNumber: '', workNumber: '', dateOfBirth: '',
  physicalAddress1: '', physicalAddress2: '', physicalCity: '', physicalState: '', physicalZipCode: '', physicalCountry: idToText(DEFAULT_COUNTRY_ID),
  sameAsPhysicalAddress: false,
  mailingAddress1: '', mailingAddress2: '', mailingCity: '', mailingState: '', mailingZipCode: '', mailingCountry: idToText(DEFAULT_COUNTRY_ID),
  educationLevel: '', collegeAttended: '', highSchoolAttended: '', occupation: '', interests: '',
  password: '', confirmPassword: '', roleId: idToText(DONOR_ROLE.donor), photo: [],
})

/** Fills the form from the API record (dates as `yyyy-MM-dd`, phones as digits, ids as text). */
export const toFormValues = (donor: DonorProfile): DonorFormValues => ({
  firstName: donor.firstName,
  lastName: donor.lastName,
  email: donor.email,
  gender: idToText(donor.gender),
  phoneNumber: toPhoneDigits(donor.phoneNumber),
  homeNumber: toPhoneDigits(donor.homeNumber),
  workNumber: toPhoneDigits(donor.workNumber),
  dateOfBirth: isoDatePart(donor.dateOfBirth),
  physicalAddress1: donor.physicalAddress1 ?? '',
  physicalAddress2: donor.physicalAddress2 ?? '',
  physicalCity: donor.physicalCity ?? '',
  physicalState: idToText(donor.physicalState),
  physicalZipCode: formatUsZip(donor.physicalZipCode),
  physicalCountry: idToText(donor.physicalCountry),
  sameAsPhysicalAddress: donor.sameAsPhysicalAddress,
  mailingAddress1: donor.mailingAddress1 ?? '',
  mailingAddress2: donor.mailingAddress2 ?? '',
  mailingCity: donor.mailingCity ?? '',
  mailingState: idToText(donor.mailingState),
  mailingZipCode: formatUsZip(donor.mailingZipCode),
  mailingCountry: idToText(donor.mailingCountry),
  educationLevel: donor.educationLevel ?? '',
  collegeAttended: donor.collegeAttended ?? '',
  highSchoolAttended: donor.highSchoolAttended ?? '',
  occupation: donor.occupation ?? '',
  interests: donor.interests ?? '',
  password: '',
  confirmPassword: '',
  roleId: '',
  photo: [],
})

const textOrNull = (text: string): string | null => emptyToUndefined(text) ?? null
const idOrNull = (text: string): number | null => toPositiveInt(text) ?? null

/** The profile fields of a save: blanks as `null`; with Same As Physical Address the server copies the physical address. */
export const toProfileInput = (values: DonorFormValues): DonorProfileInput => ({
  firstName: values.firstName.trim(),
  lastName: values.lastName.trim(),
  gender: idOrNull(values.gender),
  phoneNumber: values.phoneNumber,
  homeNumber: textOrNull(values.homeNumber),
  workNumber: textOrNull(values.workNumber),
  dateOfBirth: textOrNull(values.dateOfBirth),
  physicalAddress1: textOrNull(values.physicalAddress1),
  physicalAddress2: textOrNull(values.physicalAddress2),
  physicalCity: textOrNull(values.physicalCity),
  physicalState: idOrNull(values.physicalState),
  physicalZipCode: textOrNull(values.physicalZipCode),
  physicalCountry: idOrNull(values.physicalCountry),
  sameAsPhysicalAddress: values.sameAsPhysicalAddress,
  mailingAddress1: textOrNull(values.mailingAddress1),
  mailingAddress2: textOrNull(values.mailingAddress2),
  mailingCity: textOrNull(values.mailingCity),
  mailingState: idOrNull(values.mailingState),
  mailingZipCode: textOrNull(values.mailingZipCode),
  mailingCountry: idOrNull(values.mailingCountry),
  educationLevel: textOrNull(values.educationLevel),
  collegeAttended: textOrNull(values.collegeAttended),
  highSchoolAttended: textOrNull(values.highSchoolAttended),
  occupation: textOrNull(values.occupation),
  interests: textOrNull(values.interests),
})

/** The body of an add: the profile, the e-mail, the first password and the role. */
export const toCreateInput = (values: DonorFormValues): DonorCreateInput => ({ ...toProfileInput(values), email: values.email.trim(), password: values.password, roleId: toRoleId(values.roleId) })

/** The body of an update: no e-mail and no password. */
export const toUpdateInput = (donorId: number, values: DonorFormValues): DonorUpdateInput => ({ ...toProfileInput(values), donorId })

/** The steps of the Import Donors wizard (PHASE.md 2.3). */
export const DONOR_IMPORT_STEPS = Object.freeze(['Download Template', 'Upload', 'Preview', 'Save'] as const)

/** The name the downloaded import template is saved under: the organisation's name and id and the time of the download (`St Mary_1040_20261201_143005.xlsx`, review 2026-12-01). */
export const importTemplateFileName = (organizationName: string | undefined, organizationId: number | undefined, stamp: string): string =>
  `${[toFileNamePart(organizationName), idToText(organizationId), stamp].filter((part) => part !== '').join('_') || 'DonorImport'}.xlsx`

/** The Gender choices of an import row (the letters the template asks for). */
export const IMPORT_GENDER_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'M', label: 'Male' },
  { value: 'F', label: 'Female' },
  { value: 'O', label: 'Others' },
])

/** The badge tone of an e-mail status of the preview: a new account, a member that will be skipped, an existing account that joins, a deleted member restored. */
export const importStatusTone = (status: string): BadgeTone => {
  switch (status) {
    case 'New': return 'success'
    case 'Existing': return 'info'
    case 'Deleted': return 'warning'
    case 'Member': return 'neutral'
    default: return 'danger'
  }
}

/** The Country choices of an import row: the value is the country name the template holds (the Countries sheet). */
export const toCountryNameOptions = (countries: readonly LookupItem[] | undefined): Option[] =>
  (countries ?? []).map((country) => ({ value: country.name, label: country.name }))

/** The State choices of an import row: the value is the state code the template holds. */
export const toStateCodeOptions = (states: readonly LookupItem[] | undefined): Option[] =>
  (states ?? []).map((state) => ({ value: state.code, label: `${state.name} (${state.code})` }))

/** The values of the Edit Row dialog from a preview row. */
export const toImportFormValues = (row: DonorImportPreviewRow): DonorImportFields => ({
  firstName: row.firstName, lastName: row.lastName, gender: row.gender, email: row.email, dateOfBirth: row.dateOfBirth, phoneNumber: toPhoneDigits(row.phoneNumber),
  joinDate: row.joinDate, physicalAddress1: row.physicalAddress1, physicalAddress2: row.physicalAddress2, physicalCity: row.physicalCity, physicalState: row.physicalState,
  physicalZipCode: formatUsZip(row.physicalZipCode), physicalCountry: row.physicalCountry, homeNumber: toPhoneDigits(row.homeNumber), workNumber: toPhoneDigits(row.workNumber), educationLevel: row.educationLevel, collegeAttended: row.collegeAttended,
  highSchoolAttended: row.highSchoolAttended, occupation: row.occupation, interests: row.interests,
})

/** A preview row after the Edit Row dialog: the new values, no error (the server checks it again on Save), and the e-mail status only while the e-mail is unchanged. */
export const applyImportEdit = (row: DonorImportPreviewRow, values: DonorImportFields): DonorImportPreviewRow => ({
  ...row,
  ...values,
  emailStatus: values.email.trim() === row.email ? row.emailStatus : '',
  errors: [],
})

/** The rows of the body of `DonorImport/Commit` (the preview rows without their status and errors). */
export const toImportRows = (rows: readonly DonorImportPreviewRow[]): DonorImportRow[] =>
  rows.map((row) => ({ rowNumber: row.rowNumber, ...toImportFormValues(row) }))

/** The e-mails of every other row of the preview (the Edit Row dialog refuses one of them). */
export const otherImportEmails = (rows: readonly DonorImportPreviewRow[], rowNumber: number): string[] =>
  rows.filter((row) => row.rowNumber !== rowNumber).map((row) => row.email)

/** The errors of a row as one line. */
export const importErrorText = (row: DonorImportPreviewRow): string => row.errors.map((error) => error.message).join(' ')

/** The preview a refused Commit carries (a 422 holds the same shape as `Validate` in its `resultData`), or `undefined` when the failure holds none. */
export const importPreviewFromError = (error: unknown): DonorImportPreview | undefined => {
  if (!(error instanceof ApiError) || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  const { resultData } = error.body
  if (typeof resultData !== 'object' || resultData === null || !('rows' in resultData)) return undefined
  return Array.isArray(resultData.rows) ? (resultData as DonorImportPreview) : undefined
}
