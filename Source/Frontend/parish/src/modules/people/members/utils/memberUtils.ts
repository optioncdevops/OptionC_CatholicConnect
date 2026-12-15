import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { isoDatePart } from '@app/utilities/dateFormat'
import { formatUsPhone } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  MemberDetail, MemberFormValues, MemberInput, MemberNote, MemberNoteFormValues, MemberNoteInput, MemberNoteUpdateInput, MemberProgramQuickAddValues, MemberQuery, MemberQuickAddList, MemberSacramentTab,
  MemberSupportDataInput, MemberUpdateInput,
} from '../types/Member.types'

/** A list of the member form that a + adds to: its Data Acquisition list (`SupportData` id of the Parish API) and the ids and texts of its button and dialog. */
export interface MemberQuickAdd {
  supportDataId: number
  buttonId: string
  dialogId: string
  title: string
  label: string
  placeholder: string
}

/** The three lists of the Education And Work section with a +: Study Level (3), Program (4) and Occupation (5). */
export const MEMBER_QUICK_ADDS: Readonly<Record<MemberQuickAddList, MemberQuickAdd>> = Object.freeze({
  studyLevelId: { supportDataId: 3, buttonId: 'ibtnAddStudyLevel', dialogId: 'dlgAddStudyLevel', title: 'Add Study Level', label: 'Study Level', placeholder: 'Enter study level' },
  programId: { supportDataId: 4, buttonId: 'ibtnAddProgram', dialogId: 'dlgAddProgram', title: 'Add Program', label: 'Program', placeholder: 'Enter program' },
  occupationId: { supportDataId: 5, buttonId: 'ibtnAddOccupation', dialogId: 'dlgAddOccupation', title: 'Add Occupation', label: 'Occupation', placeholder: 'Enter occupation' },
})

/** The body of the quick add of a list that takes only a name (Study Level, Occupation). */
export const toMemberSupportDataInput = (list: MemberQuickAddList, name: string): MemberSupportDataInput => ({ supportDataId: MEMBER_QUICK_ADDS[list].supportDataId, name })

/** The body of Add Program: the name and the study level chosen in the dialog. */
export const toMemberProgramInput = (values: MemberProgramQuickAddValues): MemberSupportDataInput =>
  ({ supportDataId: MEMBER_QUICK_ADDS.programId.supportDataId, name: values.name.trim(), studyLevelId: toPositiveInt(values.studyLevelId) })

/** The tabs of the Sacraments section of the member form, in order, with their ids and the start of the names of the fields each one holds. */
export const MEMBER_SACRAMENT_TABS: readonly { key: MemberSacramentTab; id: string; label: string; fields: readonly string[] }[] = Object.freeze([
  { key: 'baptism', id: 'tabBaptism', label: 'Baptism', fields: ['baptism'] },
  { key: 'eucharist', id: 'tabEucharist', label: 'Holy Eucharist', fields: ['eucharist'] },
  { key: 'confirmation', id: 'tabConfirmation', label: 'Confirmation', fields: ['confirmation'] },
  { key: 'matrimony', id: 'tabMatrimony', label: 'Matrimony', fields: ['matrimony'] },
  { key: 'anointing', id: 'tabAnointing', label: 'Anointing Of The Sick', fields: ['anointing', 'burial'] },
])

/** The first sacrament tab that holds a field with an error (the form opens it when a save is refused), or `undefined` when no sacrament field has one. */
export const sacramentTabWithError = (fieldNames: readonly string[]): MemberSacramentTab | undefined =>
  MEMBER_SACRAMENT_TABS.find((tab) => fieldNames.some((name) => tab.fields.some((start) => name.startsWith(start))))?.key

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const memberIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid from the table state: the page, the sort and the search. */
export const toMemberQuery = (state: TableState): MemberQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The tone of the status badge: green when active, grey when inactive. */
export const memberStatusTone = (isActive: boolean): BadgeTone => (isActive ? 'success' : 'neutral')

/** A new member form: nothing typed, active, no sign-in access, no photo. */
export const emptyMember = (): MemberFormValues => ({
  code: '', familyId: '', prefixId: '', firstName: '', middleName: '', lastName: '', dateOfBirth: '', gender: '', isHispanic: '',
  ethnicityId: '', relationshipTypeId: '', email: '', mobile: '', bloodGroupId: '', maritalStatus: '',
  studyLevelId: '', programId: '', occupationId: '', annualIncome: undefined,
  isActive: true, hasPortalAccess: false, loginEmail: '', password: '', confirmPassword: '',
  photo: [], removePhoto: false,
  baptismDate: '', baptismGodfather: '', baptismGodmother: '', baptismParish: '', baptismPastor: '', baptismPlace: '',
  eucharistDate: '', eucharistParish: '', eucharistPastor: '', eucharistPlace: '',
  confirmationDate: '', confirmationParish: '', confirmationPastor: '', confirmationPlace: '', confirmationSponsor: '',
  matrimonyDate: '', matrimonyHusband: '', matrimonyWife: '', matrimonyParish: '', matrimonyPastor: '', matrimonyPlace: '', matrimonyWitness1: '', matrimonyWitness2: '',
  anointingDate: '', anointingPlace: '', anointingParish: '', anointingPastor: '', burialPlace: '', burialRites: '',
})

/** Fills the edit form from the API row: a missing text is an empty field, the ids become text for the selects, the dates `yyyy-MM-dd`, the password fields empty (empty keeps the current one). */
export const toMemberFormValues = (detail: MemberDetail): MemberFormValues => ({
  code: detail.member.code,
  familyId: idToText(detail.member.familyId),
  prefixId: idToText(detail.member.prefixId),
  firstName: detail.member.firstName,
  middleName: detail.member.middleName ?? '',
  lastName: detail.member.lastName,
  dateOfBirth: isoDatePart(detail.member.dateOfBirth),
  gender: String(detail.member.gender),
  isHispanic: detail.member.isHispanic === null ? '' : detail.member.isHispanic ? '1' : '0',
  ethnicityId: idToText(detail.member.ethnicityId),
  relationshipTypeId: idToText(detail.member.relationshipTypeId),
  email: detail.member.email ?? '',
  mobile: formatUsPhone(detail.member.mobile),
  bloodGroupId: idToText(detail.member.bloodGroupId),
  maritalStatus: detail.member.maritalStatus === null ? '' : String(detail.member.maritalStatus),
  studyLevelId: idToText(detail.member.studyLevelId),
  programId: idToText(detail.member.programId),
  occupationId: idToText(detail.member.occupationId),
  annualIncome: detail.member.annualIncome ?? undefined,
  isActive: detail.member.isActive,
  hasPortalAccess: detail.member.hasPortalAccess,
  loginEmail: detail.member.loginEmail ?? '',
  password: '',
  confirmPassword: '',
  photo: [],
  removePhoto: false,
  baptismDate: isoDatePart(detail.sacrament.baptismDate),
  baptismGodfather: detail.sacrament.baptismGodfather ?? '',
  baptismGodmother: detail.sacrament.baptismGodmother ?? '',
  baptismParish: detail.sacrament.baptismParish ?? '',
  baptismPastor: detail.sacrament.baptismPastor ?? '',
  baptismPlace: detail.sacrament.baptismPlace ?? '',
  eucharistDate: isoDatePart(detail.sacrament.eucharistDate),
  eucharistParish: detail.sacrament.eucharistParish ?? '',
  eucharistPastor: detail.sacrament.eucharistPastor ?? '',
  eucharistPlace: detail.sacrament.eucharistPlace ?? '',
  confirmationDate: isoDatePart(detail.sacrament.confirmationDate),
  confirmationParish: detail.sacrament.confirmationParish ?? '',
  confirmationPastor: detail.sacrament.confirmationPastor ?? '',
  confirmationPlace: detail.sacrament.confirmationPlace ?? '',
  confirmationSponsor: detail.sacrament.confirmationSponsor ?? '',
  matrimonyDate: isoDatePart(detail.sacrament.matrimonyDate),
  matrimonyHusband: detail.sacrament.matrimonyHusband ?? '',
  matrimonyWife: detail.sacrament.matrimonyWife ?? '',
  matrimonyParish: detail.sacrament.matrimonyParish ?? '',
  matrimonyPastor: detail.sacrament.matrimonyPastor ?? '',
  matrimonyPlace: detail.sacrament.matrimonyPlace ?? '',
  matrimonyWitness1: detail.sacrament.matrimonyWitness1 ?? '',
  matrimonyWitness2: detail.sacrament.matrimonyWitness2 ?? '',
  anointingDate: isoDatePart(detail.sacrament.anointingDate),
  anointingPlace: detail.sacrament.anointingPlace ?? '',
  anointingParish: detail.sacrament.anointingParish ?? '',
  anointingPastor: detail.sacrament.anointingPastor ?? '',
  burialPlace: detail.sacrament.burialPlace ?? '',
  burialRites: detail.sacrament.burialRites ?? '',
})

/** The member fields both calls send: the trimmed texts, the selects as numbers (a blank one is left out), the sign-in values only with access, the photo file when one was chosen. */
const toMemberBaseInput = (v: MemberFormValues) => ({
  familyId: toPositiveInt(v.familyId) ?? 0,
  prefixId: toPositiveInt(v.prefixId),
  firstName: v.firstName.trim(),
  middleName: emptyToUndefined(v.middleName),
  lastName: v.lastName.trim(),
  dateOfBirth: v.dateOfBirth,
  gender: Number(v.gender),
  isHispanic: v.isHispanic === '' ? undefined : v.isHispanic === '1',
  ethnicityId: toPositiveInt(v.ethnicityId) ?? 0,
  relationshipTypeId: toPositiveInt(v.relationshipTypeId) ?? 0,
  email: emptyToUndefined(v.email),
  mobile: v.mobile.trim(),
  bloodGroupId: toPositiveInt(v.bloodGroupId),
  maritalStatus: toPositiveInt(v.maritalStatus),
  studyLevelId: toPositiveInt(v.studyLevelId),
  programId: toPositiveInt(v.programId),
  occupationId: toPositiveInt(v.occupationId),
  annualIncome: v.annualIncome,
  isActive: v.isActive,
  hasPortalAccess: v.hasPortalAccess,
  loginEmail: v.hasPortalAccess ? emptyToUndefined(v.loginEmail) : undefined,
  password: v.hasPortalAccess ? emptyToUndefined(v.password) : undefined,
  confirmPassword: v.hasPortalAccess ? emptyToUndefined(v.confirmPassword) : undefined,
  photo: v.photo[0],
  baptismDate: emptyToUndefined(v.baptismDate),
  baptismGodfather: emptyToUndefined(v.baptismGodfather),
  baptismGodmother: emptyToUndefined(v.baptismGodmother),
  baptismParish: emptyToUndefined(v.baptismParish),
  baptismPastor: emptyToUndefined(v.baptismPastor),
  baptismPlace: emptyToUndefined(v.baptismPlace),
  eucharistDate: emptyToUndefined(v.eucharistDate),
  eucharistParish: emptyToUndefined(v.eucharistParish),
  eucharistPastor: emptyToUndefined(v.eucharistPastor),
  eucharistPlace: emptyToUndefined(v.eucharistPlace),
  confirmationDate: emptyToUndefined(v.confirmationDate),
  confirmationParish: emptyToUndefined(v.confirmationParish),
  confirmationPastor: emptyToUndefined(v.confirmationPastor),
  confirmationPlace: emptyToUndefined(v.confirmationPlace),
  confirmationSponsor: emptyToUndefined(v.confirmationSponsor),
  matrimonyDate: emptyToUndefined(v.matrimonyDate),
  matrimonyHusband: emptyToUndefined(v.matrimonyHusband),
  matrimonyWife: emptyToUndefined(v.matrimonyWife),
  matrimonyParish: emptyToUndefined(v.matrimonyParish),
  matrimonyPastor: emptyToUndefined(v.matrimonyPastor),
  matrimonyPlace: emptyToUndefined(v.matrimonyPlace),
  matrimonyWitness1: emptyToUndefined(v.matrimonyWitness1),
  matrimonyWitness2: emptyToUndefined(v.matrimonyWitness2),
  anointingDate: emptyToUndefined(v.anointingDate),
  anointingPlace: emptyToUndefined(v.anointingPlace),
  anointingParish: emptyToUndefined(v.anointingParish),
  anointingPastor: emptyToUndefined(v.anointingPastor),
  burialPlace: emptyToUndefined(v.burialPlace),
  burialRites: emptyToUndefined(v.burialRites),
})

/** The body of an add: the member fields and the typed code (left out when blank; the API generates one when the parish does). */
export const toMemberInput = (v: MemberFormValues): MemberInput => ({ ...toMemberBaseInput(v), code: emptyToUndefined(v.code) })

/** The body of an update: the member fields plus the id and the photo removal switch (ignored when a new photo is uploaded; the code never changes). */
export const toMemberUpdateInput = (id: number, v: MemberFormValues): MemberUpdateInput => ({ ...toMemberBaseInput(v), id, removePhoto: v.photo.length === 0 && v.removePhoto })

/** A new note dialog: today is typed by the user, nothing is preset. */
export const emptyMemberNote = (): MemberNoteFormValues => ({ noteDate: '', title: '', notes: '' })

/** Fills the edit dialog from the API row: the date `yyyy-MM-dd`, a missing title an empty field. */
export const toMemberNoteFormValues = (note: MemberNote): MemberNoteFormValues => ({ noteDate: isoDatePart(note.noteDate), title: note.title ?? '', notes: note.notes })

/** The body of an add: the member of the form and the dialog values (a blank title is left out). */
export const toMemberNoteInput = (memberId: number, v: MemberNoteFormValues): MemberNoteInput => ({ memberId, noteDate: v.noteDate, title: emptyToUndefined(v.title), notes: v.notes.trim() })

/** The body of an update: the add body plus the id (the member never changes). */
export const toMemberNoteUpdateInput = (id: number, memberId: number, v: MemberNoteFormValues): MemberNoteUpdateInput => ({ ...toMemberNoteInput(memberId, v), id })
