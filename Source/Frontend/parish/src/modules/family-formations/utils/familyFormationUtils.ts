import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  FamilyFormationApprovalInput, FamilyFormationBox, FamilyFormationDecisionFormValues, FamilyFormationFormValues, FamilyFormationInput, FamilyFormationOptions,
  FamilyFormationCandidate, FamilyFormationPartner, FamilyFormationQuery, FamilyFormationStatus,
} from '../types/FamilyFormation.types'

/** The list filter of the Requests tab. */
export const FAMILY_FORMATION_BOXES: readonly { value: string; label: string }[] = Object.freeze([
  { value: '1', label: 'Awaiting This Parish' },
  { value: '2', label: 'All Requests' },
])

/** The status filter of the Requests tab: '' every status, else the status number. */
export const FAMILY_FORMATION_STATUS_FILTERS: readonly { value: string; label: string }[] = Object.freeze([
  { value: '1', label: 'Pending Partner Parish Approval' },
  { value: '2', label: 'Pending Destination Parish Approval' },
  { value: '3', label: 'Rejected' },
  { value: '4', label: 'Canceled' },
  { value: '5', label: 'Completed' },
])

/** The choice of where the second member is. */
export const FAMILY_FORMATION_PARTNER_PLACES: readonly { value: string; label: string }[] = Object.freeze([
  { value: 'same', label: 'This Parish' },
  { value: 'other', label: 'Another Parish' },
])

/** The tabs of the page. */
export type FamilyFormationTab = 'requests' | 'history'

/** The completed status: the History tab lists only these. */
export const FAMILY_FORMATION_COMPLETED: FamilyFormationStatus = 5

/** The statuses and the boxes as numbers, to read a filter value. */
const STATUSES: readonly FamilyFormationStatus[] = [1, 2, 3, 4, 5]
const BOXES: readonly FamilyFormationBox[] = [1, 2]

/** The query of a tab from the table state and the filters (the History tab: every request involving the parish, Completed only). */
export const toFamilyFormationQuery = (state: TableState, tab: FamilyFormationTab, box: string, status: string): FamilyFormationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  box: tab === 'history' ? 2 : BOXES.find((value) => value === toPositiveInt(box)) ?? 1,
  status: tab === 'history' ? FAMILY_FORMATION_COMPLETED : STATUSES.find((value) => value === toPositiveInt(status)),
})

/** The tone of the status badge. */
export const familyFormationStatusTone = (status: FamilyFormationStatus): BadgeTone =>
  status === 1 || status === 2 ? 'warning' : status === 3 ? 'danger' : status === 5 ? 'success' : 'neutral'

/** The label of a history action. */
export const familyFormationActionLabel = (action: number): string =>
  ['', 'Requested', 'Approved By Partner Parish', 'Rejected', 'Canceled', 'Completed'][action] ?? '-'

/** The label of a member of the parish in a picker. */
export const familyFormationPersonLabel = (person: FamilyFormationCandidate): string => `${person.fullName} (${person.code}) · ${person.familyName}${person.isHead ? ' · Head Of Family' : ''}`

/** The confirmation of the member the lookup found. */
export const familyFormationPartnerLabel = (partner: FamilyFormationPartner): string => `${partner.fullName} · ${partner.familyName} · ${partner.parishName} (${partner.dioceseName})`

/** A new request: nothing chosen; the address defaults to the parish's country and state. */
export const emptyFamilyFormation = (options?: FamilyFormationOptions): FamilyFormationFormValues => ({
  firstMemberId: '',
  partnerPlace: 'same',
  secondMemberId: '',
  partnerParishId: '',
  partnerCode: '',
  partnerDateOfBirth: '',
  firstRelationshipTypeId: '',
  secondRelationshipTypeId: '',
  head: 'first',
  destination: 'mine',
  familyName: '',
  homePhone: '',
  email: '',
  addressLine1: '',
  addressLine2: '',
  city: '',
  countryId: idToText(options?.setting.parishCountryId),
  stateId: idToText(options?.setting.parishStateId),
  zipCode: '',
  proposedOn: '',
  remarks: '',
})

/**
 * The body of a new request: the second member is the one picked in the parish, or the one the lookup found (sent with the reference and date of birth so
 * the API can match it again). The destination is the caller's parish, or the partner's when chosen.
 */
export const toFamilyFormationInput = (v: FamilyFormationFormValues, myParishId: number, partner: FamilyFormationPartner | undefined): FamilyFormationInput => {
  const first = toPositiveInt(v.firstMemberId) ?? 0
  const other = v.partnerPlace === 'other'
  const second = other ? partner?.id ?? 0 : toPositiveInt(v.secondMemberId) ?? 0
  return {
    firstMemberId: first,
    secondMemberId: second,
    secondMemberCode: other ? emptyToUndefined(v.partnerCode.trim()) : undefined,
    secondMemberDateOfBirth: other ? emptyToUndefined(v.partnerDateOfBirth) : undefined,
    firstRelationshipTypeId: toPositiveInt(v.firstRelationshipTypeId) ?? 0,
    secondRelationshipTypeId: toPositiveInt(v.secondRelationshipTypeId) ?? 0,
    headMemberId: v.head === 'first' ? first : second,
    destinationParishId: other && v.destination === 'partner' ? partner?.parishId ?? 0 : myParishId,
    familyName: v.familyName.trim(),
    homePhone: v.homePhone.trim(),
    email: v.email.trim(),
    addressLine1: v.addressLine1.trim(),
    addressLine2: emptyToUndefined(v.addressLine2.trim()),
    city: v.city.trim(),
    stateId: toPositiveInt(v.stateId),
    zipCode: v.zipCode.trim(),
    countryId: toPositiveInt(v.countryId) ?? 0,
    proposedOn: emptyToUndefined(v.proposedOn),
    remarks: emptyToUndefined(v.remarks.trim()),
  }
}

/** The body of an approval (blank optional fields are left out). */
export const toFamilyFormationApprovalInput = (id: number, v: FamilyFormationDecisionFormValues): FamilyFormationApprovalInput => ({
  id,
  note: emptyToUndefined(v.note.trim()),
  newFamilyCode: emptyToUndefined(v.newFamilyCode.trim()),
  householdId: toPositiveInt(v.householdId),
})
