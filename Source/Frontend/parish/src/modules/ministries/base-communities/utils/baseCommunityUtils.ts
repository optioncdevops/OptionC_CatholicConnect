import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  BaseCommunity, BaseCommunityFamilyQuery, BaseCommunityFormValues, BaseCommunityInput, BaseCommunityMemberQuery, BaseCommunityQuery, BaseCommunityUpdateInput,
} from '../types/BaseCommunity.types'

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const baseCommunityIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid from the table state: the page, the sort and the search. */
export const toBaseCommunityQuery = (state: TableState): BaseCommunityQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the families card from its table state and the community. */
export const toBaseCommunityFamilyQuery = (baseCommunityId: number, state: TableState): BaseCommunityFamilyQuery => ({ ...toBaseCommunityQuery(state), baseCommunityId })

/** The query of the members card from its table state and the community. */
export const toBaseCommunityMemberQuery = (baseCommunityId: number, state: TableState): BaseCommunityMemberQuery => ({ ...toBaseCommunityQuery(state), baseCommunityId })

/** The text of a member's gender (0 male, 1 female). */
export const genderText = (gender: number): string => (gender === 1 ? 'Female' : 'Male')

/** The text of a member's marital status (1 Single, 2 Married, or not stated). */
export const maritalStatusText = (status: number | null): string => {
  if (status === 1) return 'Single'
  return status === 2 ? 'Married' : '-'
}

/** A new form: nothing typed, active, no president. */
export const emptyBaseCommunity = (): BaseCommunityFormValues => ({ name: '', areaCovered: '', establishedOn: '', isActive: true, presidentMemberId: '', description: '' })

/** Fills the edit form from the API row: a missing text is an empty field, the president as text, the date `yyyy-MM-dd`. */
export const toBaseCommunityFormValues = (community: BaseCommunity): BaseCommunityFormValues => ({
  name: community.name,
  areaCovered: community.areaCovered,
  establishedOn: isoDatePart(community.establishedOn),
  isActive: community.isActive,
  presidentMemberId: idToText(community.presidentMemberId),
  description: community.description ?? '',
})

/** The JSON body of an add: the trimmed texts (a blank optional one left out); a new community has no president. */
export const toBaseCommunityInput = (v: BaseCommunityFormValues): BaseCommunityInput => ({
  name: v.name.trim(),
  areaCovered: v.areaCovered.trim(),
  establishedOn: v.establishedOn,
  isActive: v.isActive,
  description: emptyToUndefined(v.description),
})

/** The JSON body of an update: the add body, the id and the president (left out when none is chosen). */
export const toBaseCommunityUpdateInput = (id: number, v: BaseCommunityFormValues): BaseCommunityUpdateInput => ({
  ...toBaseCommunityInput(v),
  id,
  presidentMemberId: toPositiveInt(v.presidentMemberId),
})
