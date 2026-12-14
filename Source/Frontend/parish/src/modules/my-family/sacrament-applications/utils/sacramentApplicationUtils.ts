import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  SacramentApplicationFormValues, SacramentApplicationInput, SacramentApplicationKind, SacramentApplicationMember, SacramentApplicationQuery, SacramentApplicationStatus,
} from '../types/SacramentApplication.types'

/** The sacraments as numbers, to read a filter or form value. */
const KINDS: readonly SacramentApplicationKind[] = [1, 2, 3]

/** The statuses as numbers, to read a filter value. */
const STATUSES: readonly SacramentApplicationStatus[] = [1, 2, 3]

/** The name of a sacrament. */
export const sacramentKindLabel = (kind: SacramentApplicationKind): string =>
  kind === 1 ? 'Baptism' : kind === 2 ? 'First Holy Communion' : 'Confirmation'

/** The label of the status badge. */
export const sacramentApplicationStatusLabel = (status: SacramentApplicationStatus): string =>
  status === 1 ? 'Pending' : status === 2 ? 'Approved' : 'Rejected'

/** The tone of the status badge. */
export const sacramentApplicationStatusTone = (status: SacramentApplicationStatus): BadgeTone =>
  status === 1 ? 'warning' : status === 2 ? 'success' : 'danger'

/** The sacrament filter of the grid: '' every sacrament, else the sacrament number. */
export const SACRAMENT_KIND_FILTERS: readonly FieldOption[] = Object.freeze(KINDS.map((kind) => ({ value: String(kind), label: sacramentKindLabel(kind) })))

/** The status filter of the grid: '' every status, else the status number. */
export const SACRAMENT_APPLICATION_STATUS_FILTERS: readonly FieldOption[] = Object.freeze(STATUSES.map((status) => ({ value: String(status), label: sacramentApplicationStatusLabel(status) })))

/** The query of the grid from the table state and the two filters. */
export const toSacramentApplicationQuery = (state: TableState, kind: string, status: string): SacramentApplicationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  kind: KINDS.find((value) => value === toPositiveInt(kind)),
  status: STATUSES.find((value) => value === toPositiveInt(status)),
})

/** The member choices of the New Application form ("Name (Relationship)"). */
export const toMemberOptions = (members: readonly SacramentApplicationMember[]): FieldOption[] =>
  members.map((member) => ({ value: String(member.id), label: `${member.fullName} (${member.relationshipName})` }))

/**
 * The sacrament choices for one member: a sacrament already received or with an open application is left out; First Holy Communion without Baptism and
 * Confirmation without First Holy Communion are shown disabled (the server refuses them too).
 */
export const toKindOptions = (member: SacramentApplicationMember | undefined): FieldOption[] => {
  if (!member) return []
  const options: FieldOption[] = []
  if (!member.hasBaptism && !member.openBaptism) options.push({ value: '1', label: sacramentKindLabel(1) })
  if (!member.hasEucharist && !member.openEucharist) options.push({ value: '2', label: sacramentKindLabel(2), disabled: !member.hasBaptism, description: member.hasBaptism ? undefined : 'Baptism must be received first.' })
  if (!member.hasConfirmation && !member.openConfirmation) options.push({ value: '3', label: sacramentKindLabel(3), disabled: !member.hasEucharist, description: member.hasEucharist ? undefined : 'First Holy Communion must be received first.' })
  return options
}

/** The empty New Application form. */
export const EMPTY_SACRAMENT_APPLICATION: SacramentApplicationFormValues = Object.freeze({ memberId: '', kind: '', preferredDate: '', notes: '' })

/** The application the API expects from the form (blank date and notes are left out). */
export const toSacramentApplicationInput = (values: SacramentApplicationFormValues): SacramentApplicationInput => ({
  memberId: toPositiveInt(values.memberId) ?? 0,
  kind: KINDS.find((value) => value === toPositiveInt(values.kind)) ?? 1,
  preferredDate: emptyToUndefined(values.preferredDate),
  notes: emptyToUndefined(values.notes.trim()),
})
