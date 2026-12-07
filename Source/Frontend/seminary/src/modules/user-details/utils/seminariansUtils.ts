import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { ChangeStatusInput, ChangeStatusValues, ProfileTab, ReasonOption, SeminarianFilters, SeminarianProfile, SeminarianQuery } from '../types/Seminarians.types'
import { CHANGE_TYPE, NEW_PATH } from '../validators/Seminarians.validator'

/** The User Details page (tabs Staff and Seminarians), its tab in the address (`?tab=`), and the seminarian profile. */
export const USER_DETAILS_TITLE = 'User Details'
/** The page of Administration > Staff Rights (feature 12): the Staff tab shows only when the menu holds it. */
export const STAFF_RIGHTS_PATH = '/staff-rights'
export const USER_DETAILS_TABS = { staff: 'staff', seminarians: 'seminarians' } as const
export const SEMINARIANS_PATHS = { page: '/user-details', list: '/user-details?tab=seminarians', profile: '/seminarian-profile' } as const

/** Seminarian status (backend byte): 1 Active, 2 On Leave, 3 Withdrawn, 4 Dismissed, 5 Ordained Deacon, 6 Ordained Priest, 7 Closed. */
const STATUS_LABEL: Record<number, string> = { 1: 'Active', 2: 'On Leave', 3: 'Withdrawn', 4: 'Dismissed', 5: 'Ordained Deacon', 6: 'Ordained Priest', 7: 'Closed' }
const STATUS_TONE: Record<number, BadgeTone> = { 1: 'success', 2: 'warning', 3: 'danger', 4: 'danger', 5: 'primary', 6: 'primary', 7: 'info' }

export const STATUS_OPTIONS: FieldOption[] = Object.entries(STATUS_LABEL).map(([value, label]) => ({ value, label }))

/** The label of a status; a leave waiting for the sponsor's approval says so. */
export const statusLabel = (status: number, awaitingSponsor = false): string => (status === 2 && awaitingSponsor ? 'Leave - Awaiting Sponsor' : STATUS_LABEL[status] ?? '')
export const statusTone = (status: number): BadgeTone => STATUS_TONE[status] ?? 'neutral'

/** Sponsor type: 1 Diocese, 2 Congregation. */
export const sponsorTypeLabel = (type: number): string => (type === 2 ? 'Congregation' : 'Diocese')
export const sponsorTypeTone = (type: number): BadgeTone => (type === 2 ? 'gold' : 'primary')

/** Path: 1 Minor Seminary, 2 College, 3 Pre-Theology. */
const PATH_LABEL: Record<number, string> = { 1: 'Minor Seminary', 2: 'College', 3: 'Pre-Theology' }
export const pathLabel = (path: number | null | undefined): string => (path ? PATH_LABEL[path] ?? '' : '')

/** Consent: 0 Not Signed, 1 Signed, 2 Revoked. */
const CONSENT_LABEL: Record<number, string> = { 0: 'Not Signed', 1: 'Signed', 2: 'Revoked' }
const CONSENT_TONE: Record<number, BadgeTone> = { 0: 'neutral', 1: 'success', 2: 'danger' }
export const consentLabel = (status: number): string => CONSENT_LABEL[status] ?? ''
export const consentTone = (status: number): BadgeTone => CONSENT_TONE[status] ?? 'neutral'

/** Paper verification: 1 Pending, 2 Verified, 3 Rejected. */
const VERIFICATION_LABEL: Record<number, string> = { 1: 'Pending', 2: 'Verified', 3: 'Rejected' }
const VERIFICATION_TONE: Record<number, BadgeTone> = { 1: 'neutral', 2: 'success', 3: 'danger' }
export const verificationLabel = (status: number): string => VERIFICATION_LABEL[status] ?? ''
export const verificationTone = (status: number): BadgeTone => VERIFICATION_TONE[status] ?? 'neutral'

/** The list's sortable columns and the API's sort names. */
const SORT_BY: Record<string, string> = { name: 'Name', stage: 'Stage', status: 'Status', entryDate: 'EntryDate' }

export const EMPTY_FILTERS: SeminarianFilters = { stage: null, status: null }

/** The list query from the table state and the filters. */
export const toSeminarianQuery = (state: TableState, filters: SeminarianFilters): SeminarianQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0] ? SORT_BY[state.sorting[0].id] : undefined,
  sortDescending: state.sorting[0]?.desc,
  status: toPositiveInt(filters.status),
  stageId: toPositiveInt(filters.stage),
})

export const fullName = (profile: Pick<SeminarianProfile, 'firstName' | 'middleName' | 'lastName'>): string =>
  [profile.firstName, profile.middleName, profile.lastName].filter((part) => part && part.trim() !== '').join(' ')

/** The tabs a profile shows: the Faculty summary (Access 2) has Personal and Formation only. */
export function tabsOf(profile: SeminarianProfile): { key: ProfileTab; label: string }[] {
  const all: { key: ProfileTab; label: string }[] = [
    { key: 'personal', label: 'Personal' }, { key: 'sponsor', label: 'Sponsor' }, { key: 'formation', label: 'Formation' }, { key: 'documents', label: 'Documents' }, { key: 'history', label: 'History' },
  ]
  return profile.access === 2 ? all.filter((tab) => ['personal', 'formation'].includes(tab.key)) : all
}

/** The change types the server allows now: Active -> Leave, Withdrawal, Dismissal and (Minor Seminary Pathway only) Transition; On Leave -> Return, Withdrawal, Dismissal; Withdrawn or Dismissed -> Readmission. */
export function allowedChanges(profile: Pick<SeminarianProfile, 'status' | 'stageId'>): number[] {
  if (profile.status === 1) return [CHANGE_TYPE.leave, CHANGE_TYPE.withdrawal, CHANGE_TYPE.dismissal, ...(profile.stageId === 5 ? [CHANGE_TYPE.transition] : [])]
  if (profile.status === 2) return [CHANGE_TYPE.returnFromLeave, CHANGE_TYPE.withdrawal, CHANGE_TYPE.dismissal]
  if (profile.status === 3 || profile.status === 4) return [CHANGE_TYPE.readmission]
  return []
}

const CHANGE_LABEL: Record<number, string> = { 1: 'Leave Of Absence', 2: 'Return From Leave', 3: 'Withdrawal', 4: 'Dismissal', 5: 'Readmission', 6: 'Minor Seminary Transition' }

export const changeOptions = (changes: readonly number[]): FieldOption[] => changes.map((change) => ({ value: String(change), label: CHANGE_LABEL[change] ?? '' }))

export const PATH_OPTIONS: FieldOption[] = [NEW_PATH.college, NEW_PATH.preTheology].map((path) => ({ value: String(path), label: pathLabel(path) }))

/** The reason categories of Settings offered for a change (`appliesTo` null: every change). */
export const reasonOptions = (reasons: readonly ReasonOption[], changeType: string): FieldOption[] =>
  reasons.filter((reason) => reason.appliesTo === null || reason.appliesTo.replaceAll(' ', '').split(',').includes(changeType)).map((reason) => ({ value: String(reason.id), label: reason.name }))

export const emptyChangeStatus = (changeType: number | undefined): ChangeStatusValues => ({
  changeType: changeType ? String(changeType) : '', effectiveDate: todayIsoDate(), reasonId: '', summary: '', expectedReturn: '', toSeminaryId: '', completed: true, recommendation: '', newPath: '',
  notContinuing: false, notContinuingReason: '',
})

export function toChangeStatusInput(id: number, values: ChangeStatusValues): ChangeStatusInput {
  const changeType = Number(values.changeType)
  const transition = changeType === CHANGE_TYPE.transition
  const continuing = transition && !values.notContinuing
  return {
    id,
    changeType,
    effectiveDate: values.effectiveDate,
    expectedReturnDate: changeType === CHANGE_TYPE.leave ? values.expectedReturn : undefined,
    reasonId: toPositiveInt(values.reasonId),
    summary: values.summary.trim(),
    toSeminaryId: continuing ? toPositiveInt(values.toSeminaryId) : undefined,
    isCompleted: continuing && values.completed,
    recommendation: continuing ? emptyToUndefined(values.recommendation.trim()) : undefined,
    newPath: continuing ? toPositiveInt(values.newPath) : undefined,
    notContinuing: transition && values.notContinuing,
    notContinuedReason: transition && values.notContinuing ? values.notContinuingReason.trim() : undefined,
  }
}
