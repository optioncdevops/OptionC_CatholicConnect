import type { BadgeTone } from '@app/components/ui'
import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  SacramentRequestDecisionFormValues, SacramentRequestDecisionInput, SacramentRequestFormValues, SacramentRequestInput, SacramentRequestKind, SacramentRequestQuery,
  SacramentRequestTarget, RegistrationApproveInput, RegistrationDecisionFormValues, RegistrationFamilyOption, RegistrationKind, RegistrationPerson, RegistrationQuery,
  RegistrationRejectInput, SacramentApplicationKind, SacramentApplicationQuery,
} from '../types/Registration.types'

/** The registers, with the list each request form returns to. */
export const SACRAMENT_REGISTERS: readonly { kind: SacramentRequestKind; label: string; listPath: string }[] = [
  { kind: 1, label: 'Baptism', listPath: '/baptism' },
  { kind: 2, label: 'Holy Eucharist', listPath: '/eucharist' },
  { kind: 3, label: 'Confirmation', listPath: '/confirmation' },
  { kind: 4, label: 'Matrimony', listPath: '/matrimony' },
  { kind: 5, label: 'Bereavement And Funerals', listPath: '/funerals' },
]

/** The Register filter of the grid. */
export const REGISTER_OPTIONS = SACRAMENT_REGISTERS.map((register) => ({ value: String(register.kind), label: register.label }))

/** What a new request asks for: a correction (certificates are asked through My Family > Certificate Requests since phase 16 step C, decision F8). */
export const REQUEST_FOR_OPTIONS = [{ value: '2', label: 'Correction' }]

/** The label of every value Request For ever had: 1 Certificate stays on the requests made before certificates moved to My Family > Certificate Requests (phase 16 step C, decision F8). */
const REQUEST_FOR_LABELS = [{ value: '1', label: 'Certificate' }, ...REQUEST_FOR_OPTIONS]

/** The states of a request, with the tone of the status badge. */
const STATUSES: readonly { value: number; label: string; tone: BadgeTone }[] = [
  { value: 1, label: 'Requested', tone: 'warning' },
  { value: 2, label: 'Approved', tone: 'success' },
  { value: 3, label: 'Rejected', tone: 'danger' },
]

/** The Status filter of the grid. */
export const STATUS_OPTIONS = STATUSES.map((status) => ({ value: String(status.value), label: status.label }))

/** The name of a register. */
export const registerLabel = (kind: number): string => SACRAMENT_REGISTERS.find((register) => register.kind === kind)?.label ?? ''

/** The text of what a request asks for. */
export const requestForLabel = (requestFor: number): string => REQUEST_FOR_LABELS.find((option) => option.value === String(requestFor))?.label ?? ''

/** The text and the badge tone of a status. */
export const requestStatus = (status: number): { label: string; tone: BadgeTone } => STATUSES.find((item) => item.value === status) ?? { label: '', tone: 'neutral' }

/** The query of the grid from the table state and the filters (an empty filter lists every register or every status). */
export const toSacramentRequestQuery = (state: TableState, kind: string | null, status: string | null): SacramentRequestQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  kind: toPositiveInt(kind),
  status: toPositiveInt(status),
})

/**
 * The entry a register list sent to the request form in `location.state` (`{ kind, entryId, code, name }`), or `undefined` when the state is missing or
 * not a register entry.
 */
export const sacramentTargetFromState = (state: unknown): SacramentRequestTarget | undefined => {
  if (typeof state !== 'object' || state === null || !('kind' in state) || !('entryId' in state)) return undefined
  const register = SACRAMENT_REGISTERS.find((item) => item.kind === state.kind)
  const entryId = typeof state.entryId === 'number' ? toPositiveInt(String(state.entryId)) : undefined
  if (!register || entryId === undefined) return undefined
  const code = 'code' in state && typeof state.code === 'string' ? state.code : ''
  const name = 'name' in state && typeof state.name === 'string' ? state.name : ''
  return { kind: register.kind, entryId, code, name }
}

/** The list a request form returns to. */
export const registerListPath = (kind: SacramentRequestKind): string => SACRAMENT_REGISTERS.find((register) => register.kind === kind)?.listPath ?? '/'

/** An empty request form: a certificate. */
export const emptySacramentRequest = (): SacramentRequestFormValues => ({ requestFor: '2', reason: '' })

/** The body of a request from the form. */
export const toSacramentRequestInput = (entryId: number, values: SacramentRequestFormValues): SacramentRequestInput => ({
  entryId,
  requestFor: toPositiveInt(values.requestFor) ?? 0,
  reason: values.reason.trim(),
})

/** The body of an approval or a rejection from the dialog (a blank note is not sent). */
export const toSacramentDecisionInput = (id: number, values: SacramentRequestDecisionFormValues): SacramentRequestDecisionInput => ({
  id,
  note: emptyToUndefined(values.note),
})

/** The states of an online registration, with the tone of the status badge. */
const REGISTRATION_STATUSES: readonly { value: number; label: string; tone: BadgeTone }[] = [
  { value: 1, label: 'Waiting', tone: 'warning' },
  { value: 2, label: 'Approved', tone: 'success' },
  { value: 3, label: 'Rejected', tone: 'danger' },
]

/** The text and the badge tone of where a registration came from (script 908): the application (a Head of Family's request) or the public registration link. */
export const registrationSource = (isFromApplication: boolean): { label: string; tone: BadgeTone } =>
  (isFromApplication ? { label: 'Application', tone: 'info' } : { label: 'Public Registration', tone: 'neutral' })

/** The Status filter of the registration grids. */
export const REGISTRATION_STATUS_OPTIONS = REGISTRATION_STATUSES.map((status) => ({ value: String(status.value), label: status.label }))

/** The text and the badge tone of a registration status. */
export const registrationStatus = (status: number): { label: string; tone: BadgeTone } => REGISTRATION_STATUSES.find((item) => item.value === status) ?? { label: '', tone: 'neutral' }

/** The query of a registration grid from the table state, the kind of the tab and the status filter (empty: every status). */
export const toRegistrationQuery = (state: TableState, kind: RegistrationKind, status: string | null): RegistrationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  kind,
  status: toPositiveInt(status),
})

/** The public registration address of a key in this app (`/register?key=`). */
export const registrationLinkUrl = (origin: string, key: string): string => `${origin}/register?key=${encodeURIComponent(key)}`

/** The family options of the picker of a member registration (an inactive family is shown as such; the API refuses it). */
export const toFamilyOptions = (families: readonly RegistrationFamilyOption[]) =>
  families.map((family) => ({ value: idToText(family.id), label: family.isActive ? `${family.name} (${family.code})` : `${family.name} (${family.code}, Inactive)` }))

/** An empty decision form. */
export const emptyRegistrationDecision = (): RegistrationDecisionFormValues => ({ familyId: '', reason: '' })

/** The body of an approval: the family only for a member registration. */
export const toRegistrationApproveInput = (id: number, kind: RegistrationKind, v: RegistrationDecisionFormValues): RegistrationApproveInput => ({
  id,
  familyId: kind === 2 ? toPositiveInt(v.familyId) : undefined,
})

/** The body of a rejection. */
export const toRegistrationRejectInput = (id: number, v: RegistrationDecisionFormValues): RegistrationRejectInput => ({ id, reason: v.reason.trim() })

/** The full name of a person of a registration. */
export const registrationPersonName = (person: RegistrationPerson): string => joinFilled([person.prefixName, person.firstName, person.middleName, person.lastName], ' ')

/** An address of a registration on one line. */
export const registrationAddress = (parts: readonly (string | null)[]): string => joinFilled([...parts])

/** The sacraments of an application, for the Sacrament filter and the grid. */
const SACRAMENT_APPLICATION_KINDS: readonly { kind: SacramentApplicationKind; label: string }[] = [
  { kind: 1, label: 'Baptism' },
  { kind: 2, label: 'First Holy Communion' },
  { kind: 3, label: 'Confirmation' },
]

/** The Sacrament filter of the Sacrament Applications grid. */
export const SACRAMENT_APPLICATION_KIND_OPTIONS = SACRAMENT_APPLICATION_KINDS.map((item) => ({ value: String(item.kind), label: item.label }))

/** The states of a sacrament application, with the tone of the status badge. */
const SACRAMENT_APPLICATION_STATUSES: readonly { value: number; label: string; tone: BadgeTone }[] = [
  { value: 1, label: 'Pending', tone: 'warning' },
  { value: 2, label: 'Approved', tone: 'success' },
  { value: 3, label: 'Rejected', tone: 'danger' },
]

/** The Status filter of the Sacrament Applications grid. */
export const SACRAMENT_APPLICATION_STATUS_OPTIONS = SACRAMENT_APPLICATION_STATUSES.map((status) => ({ value: String(status.value), label: status.label }))

/** The name of the sacrament of an application. */
export const sacramentApplicationKindLabel = (kind: number): string => SACRAMENT_APPLICATION_KINDS.find((item) => item.kind === kind)?.label ?? ''

/** The text and the badge tone of the status of an application. */
export const sacramentApplicationStatus = (status: number): { label: string; tone: BadgeTone } =>
  SACRAMENT_APPLICATION_STATUSES.find((item) => item.value === status) ?? { label: '', tone: 'neutral' }

/** The query of the Sacrament Applications grid from the table state and the filters (an empty filter lists every sacrament or every status). */
export const toSacramentApplicationQuery = (state: TableState, kind: string | null, status: string | null): SacramentApplicationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  kind: toPositiveInt(kind),
  status: toPositiveInt(status),
})
