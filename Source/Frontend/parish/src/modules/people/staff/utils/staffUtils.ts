import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { isoDatePart } from '@app/utilities/dateFormat'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  StaffDetail, StaffFormValues, StaffInput, StaffNote, StaffNoteFormValues, StaffNoteInput, StaffNoteUpdateInput, StaffQuery, StaffUpdateInput,
} from '../types/Staff.types'

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const staffIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid from the table state: the page, the sort and the search. */
export const toStaffQuery = (state: TableState): StaffQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The tone of the status badge: green when active, grey when disabled. */
export const staffStatusTone = (isActive: boolean): BadgeTone => (isActive ? 'success' : 'neutral')

/** The id of the Staff role (dbo.Role 7) as the selects hold it. */
export const STAFF_ROLE_ID = '7'

/** A new staff form: nothing typed, the Staff role preselected when it is offered, active, not locked, the physical address the mailing one, no photo. */
export const emptyStaff = (staffRoleOffered: boolean): StaffFormValues => ({
  code: '', prefixId: '', firstName: '', middleName: '', lastName: '', gender: '', dateOfBirth: '', bloodGroupId: '', missionParishId: '',
  primaryRoleId: staffRoleOffered ? STAFF_ROLE_ID : '', roleIds: staffRoleOffered ? [STAFF_ROLE_ID] : [], email: '', mobile: '',
  mailingAddressLine1: '', mailingAddressLine2: '', mailingCity: '', mailingStateId: '', mailingCountryId: '', mailingZipCode: '',
  isPhysicalSameAsMailing: true, physicalAddressLine1: '', physicalAddressLine2: '', physicalCity: '', physicalStateId: '', physicalCountryId: '', physicalZipCode: '',
  loginEmail: '', password: '', confirmPassword: '', isActive: true, isLocked: false, photo: [], removePhoto: false,
})

/** Fills the edit form from the API row: a missing text is an empty field, the ids become text for the selects, the date `yyyy-MM-dd`, the password fields empty (empty keeps the current one). */
export const toStaffFormValues = (detail: StaffDetail): StaffFormValues => ({
  code: detail.staff.code,
  prefixId: idToText(detail.staff.prefixId),
  firstName: detail.staff.firstName,
  middleName: detail.staff.middleName ?? '',
  lastName: detail.staff.lastName ?? '',
  gender: detail.staff.gender === null ? '' : String(detail.staff.gender),
  dateOfBirth: isoDatePart(detail.staff.dateOfBirth),
  bloodGroupId: idToText(detail.staff.bloodGroupId),
  missionParishId: idToText(detail.staff.missionParishId),
  primaryRoleId: idToText(detail.staff.primaryRoleId),
  roleIds: detail.roleIds.map((roleId) => idToText(roleId)),
  email: detail.staff.email ?? '',
  mobile: formatUsPhone(detail.staff.mobile),
  mailingAddressLine1: detail.staff.mailingAddressLine1 ?? '',
  mailingAddressLine2: detail.staff.mailingAddressLine2 ?? '',
  mailingCity: detail.staff.mailingCity ?? '',
  mailingStateId: idToText(detail.staff.mailingStateId),
  mailingCountryId: idToText(detail.staff.mailingCountryId),
  mailingZipCode: formatUsZip(detail.staff.mailingZipCode),
  isPhysicalSameAsMailing: detail.staff.isPhysicalSameAsMailing,
  physicalAddressLine1: detail.staff.physicalAddressLine1 ?? '',
  physicalAddressLine2: detail.staff.physicalAddressLine2 ?? '',
  physicalCity: detail.staff.physicalCity ?? '',
  physicalStateId: idToText(detail.staff.physicalStateId),
  physicalCountryId: idToText(detail.staff.physicalCountryId),
  physicalZipCode: formatUsZip(detail.staff.physicalZipCode),
  loginEmail: detail.staff.loginEmail,
  password: '',
  confirmPassword: '',
  isActive: detail.staff.isActive,
  isLocked: detail.staff.isLocked,
  photo: [],
  removePhoto: false,
})

/** The staff fields both calls send: the trimmed texts, the selects as numbers (a blank one is left out), the roles with the primary one, the physical address only when it differs, the photo file when one was chosen. */
const toStaffBaseInput = (v: StaffFormValues) => {
  const primaryRoleId = toPositiveInt(v.primaryRoleId) ?? 0
  const roleIds = [...new Set([primaryRoleId, ...v.roleIds.map((roleId) => toPositiveInt(roleId) ?? 0)])].filter((roleId) => roleId > 0)
  const separate = !v.isPhysicalSameAsMailing
  return {
    prefixId: toPositiveInt(v.prefixId),
    firstName: v.firstName.trim(),
    middleName: emptyToUndefined(v.middleName),
    lastName: v.lastName.trim(),
    gender: Number(v.gender),
    dateOfBirth: v.dateOfBirth,
    bloodGroupId: toPositiveInt(v.bloodGroupId) ?? 0,
    missionParishId: toPositiveInt(v.missionParishId),
    primaryRoleId,
    roleIds,
    email: emptyToUndefined(v.email),
    mobile: v.mobile.trim(),
    mailingAddressLine1: v.mailingAddressLine1.trim(),
    mailingAddressLine2: emptyToUndefined(v.mailingAddressLine2),
    mailingCity: v.mailingCity.trim(),
    mailingStateId: toPositiveInt(v.mailingStateId),
    mailingCountryId: toPositiveInt(v.mailingCountryId) ?? 0,
    mailingZipCode: v.mailingZipCode.trim(),
    isPhysicalSameAsMailing: v.isPhysicalSameAsMailing,
    physicalAddressLine1: separate ? emptyToUndefined(v.physicalAddressLine1) : undefined,
    physicalAddressLine2: separate ? emptyToUndefined(v.physicalAddressLine2) : undefined,
    physicalCity: separate ? emptyToUndefined(v.physicalCity) : undefined,
    physicalStateId: separate ? toPositiveInt(v.physicalStateId) : undefined,
    physicalCountryId: separate ? toPositiveInt(v.physicalCountryId) : undefined,
    physicalZipCode: separate ? emptyToUndefined(v.physicalZipCode) : undefined,
    loginEmail: v.loginEmail.trim(),
    password: emptyToUndefined(v.password),
    confirmPassword: emptyToUndefined(v.confirmPassword),
    isActive: v.isActive,
    isLocked: v.isLocked,
    photo: v.photo[0],
  }
}

/** The body of an add: the staff fields and the typed code (left out when blank; the API generates one when the parish does). */
export const toStaffInput = (v: StaffFormValues): StaffInput => ({ ...toStaffBaseInput(v), code: emptyToUndefined(v.code) })

/** The body of an update: the staff fields plus the id and the photo removal switch (ignored when a new photo is uploaded; the code never changes). */
export const toStaffUpdateInput = (id: number, v: StaffFormValues): StaffUpdateInput => ({ ...toStaffBaseInput(v), id, removePhoto: v.photo.length === 0 && v.removePhoto })

/** A new note dialog: nothing is preset. */
export const emptyStaffNote = (): StaffNoteFormValues => ({ noteDate: '', title: '', notes: '' })

/** Fills the edit dialog from the API row: the date `yyyy-MM-dd`, a missing title an empty field. */
export const toStaffNoteFormValues = (note: StaffNote): StaffNoteFormValues => ({ noteDate: isoDatePart(note.noteDate), title: note.title ?? '', notes: note.notes })

/** The body of an add: the staff member of the form and the dialog values (a blank title is left out). */
export const toStaffNoteInput = (staffId: number, v: StaffNoteFormValues): StaffNoteInput => ({ staffId, noteDate: v.noteDate, title: emptyToUndefined(v.title), notes: v.notes.trim() })

/** The body of an update: the add body plus the id (the staff member never changes). */
export const toStaffNoteUpdateInput = (id: number, staffId: number, v: StaffNoteFormValues): StaffNoteUpdateInput => ({ ...toStaffNoteInput(staffId, v), id })
