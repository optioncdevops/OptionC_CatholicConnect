import type { TableState } from '@app/components/dataTable'
import { idToText } from '@app/utilities/valueConvert'
import type { Membership, MembershipQuery, MembershipStatus } from '../types/Membership.types'

/** The path of the organisation view (the Donor menu path, seeded by the database). */
export const MEMBERSHIP_PATHS = Object.freeze({ view: '/organization' } as const)

/** The query of a server-bound table of one list (rule F-14). */
export const toMembershipQuery = (status: MembershipStatus, state: TableState): MembershipQuery => ({
  status,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** "Name (Id)", as the legacy page shows an organisation. */
export const organizationLabel = (row: Pick<Membership, 'organizationName' | 'organizationId'>): string => `${row.organizationName} (${idToText(row.organizationId)})`
