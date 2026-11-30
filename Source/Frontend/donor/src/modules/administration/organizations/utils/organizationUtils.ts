import type { Option } from '@app/components/form'
import type { TabItem } from '@app/components/ui'
import { isoDatePart } from '@app/utilities/dateFormat'
import { formatUsZip } from '@app/utilities/inputFormat'
import { toPhoneDigits } from '@app/utilities/phoneFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CfrRunInput, CfrStatusTabKey, CfrSyncOverview, CfrSyncRow, CfrSyncStatusParam, LookupItem, Organization, OrganizationAccessItem, OrganizationAccessSwitches, OrganizationCreateInput, OrganizationFormValues, OrganizationInput, OrganizationRouteState, OrganizationTabKey, OrganizationUpdateInput,
} from '../types/Organization.types'

/** The paths of the organisation screens (rule F-22): the list, the add and edit forms (the id travels in `location.state`) and the access rights. */
export const ORGANIZATION_PATHS = Object.freeze({
  list: '/organizations',
  add: '/add-organization',
  edit: '/edit-organization',
  accessRights: '/organization-access-rights',
} as const)

/** The country a new organisation starts with: the name the API lists first (`Lookup/GetCountries`, id 1), which the organisation stores. */
export const DEFAULT_COUNTRY_NAME = 'United States'

/** The organisation an edit was opened for, from `location.state`; `undefined` when the state is missing or holds no id. */
export const organizationIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state as OrganizationRouteState
  return typeof id === 'number' && id > 0 ? id : undefined
}

/** The State select: the organisation stores the abbreviation, so the value is the `code`. */
export const stateOptions = (states: readonly LookupItem[]): Option[] => states.map((state) => ({ value: state.code, label: state.name }))

/** The Country select: the organisation stores the name, so the value is the `name`. */
export const countryOptions = (countries: readonly LookupItem[]): Option[] => countries.map((country) => ({ value: country.name, label: country.name }))

/** A new form: DMS on, Event access off, the licence starting today, the country chosen by the page (the first of the API's list, the United States). */
export const emptyOrganization = (today: string, country = ''): OrganizationFormValues => ({
  organizationName: '', address: '', city: '', state: '', zipCode: '', country, phoneNumber: '', fax: '', email: '',
  isDmsAccess: true, isEventAccess: false, dmsStartDate: today, dmsEndDate: '', adminPassword: '', confirmPassword: '', logo: [],
})

/** Fills the edit form from the API record (dates as `yyyy-MM-dd`, phone and fax as digits). */
export const toFormValues = (organization: Organization): OrganizationFormValues => ({
  organizationName: organization.organizationName,
  address: organization.address ?? '',
  city: organization.city ?? '',
  state: organization.state ?? '',
  zipCode: formatUsZip(organization.zipCode),
  country: organization.country ?? '',
  phoneNumber: toPhoneDigits(organization.phoneNumber),
  fax: toPhoneDigits(organization.fax),
  email: organization.email ?? '',
  isDmsAccess: organization.isDmsAccess,
  isEventAccess: organization.isEventAccess,
  dmsStartDate: isoDatePart(organization.dmsStartDate),
  dmsEndDate: isoDatePart(organization.dmsEndDate),
  adminPassword: '',
  confirmPassword: '',
  logo: [],
})

const toInput = (values: OrganizationFormValues): OrganizationInput => ({
  organizationName: values.organizationName.trim(),
  address: values.address.trim(),
  city: values.city.trim(),
  state: values.state,
  zipCode: values.zipCode.trim(),
  country: values.country,
  phoneNumber: values.phoneNumber,
  fax: values.fax,
  isDmsAccess: values.isDmsAccess,
  isEventAccess: values.isEventAccess,
  dmsStartDate: values.dmsStartDate,
  dmsEndDate: values.dmsEndDate,
})

/** The body of an add: the organisation, its e-mail and the first Admin's password. */
export const toCreateInput = (values: OrganizationFormValues): OrganizationCreateInput => ({ ...toInput(values), email: values.email.trim(), adminPassword: values.adminPassword })

/** The body of an update: no e-mail and no password. */
export const toUpdateInput = (organizationId: number, values: OrganizationFormValues): OrganizationUpdateInput => ({ ...toInput(values), organizationId })

/** The changed rows of the access rights page as the body items (one per organisation, with both switches). */
export const toAccessItems = (changes: Readonly<Record<number, OrganizationAccessSwitches>>): OrganizationAccessItem[] =>
  Object.entries(changes).map(([organizationId, switches]) => ({ organizationId: toPositiveInt(organizationId) ?? 0, ...switches }))

/** The tabs of the edit page: the form first, then the CFR sync (ids per rule F-20). */
export const ORGANIZATION_TABS: TabItem<OrganizationTabKey>[] = [
  { key: 'details', id: 'tabOrganizationDetails', label: 'Organization Details' },
  { key: 'cfrSync', id: 'tabCfrSync', label: 'CFR Sync' },
]

/** The badge tone of the CFR sync status text the API sends (Success, Failed, Not Synced). */
export const cfrStatusTone = (status: string): 'success' | 'danger' | 'neutral' => (status === 'Success' ? 'success' : status === 'Failed' ? 'danger' : 'neutral')

/** The kind of a CFR row the API sends for a user (the other kind is the organisation). */
const CFR_USER_ENTITY = 'User'

/** The status text the API sends for a row CFR refused; only such a row offers Retry. */
export const CFR_FAILED_STATUS = 'Failed'

/** The status text of a row that was never sent to CFR (the API's own text); such a row can be sent on its own with Sync. */
export const CFR_YET_TO_SYNC_STATUS = 'Yet To Sync'

/** The status tabs of the CFR table in order: the key, the id (rule F-20), the label and the status the API filters by (none = every row). */
export const CFR_STATUS_TABS: readonly { key: CfrStatusTabKey; id: string; label: string; status?: CfrSyncStatusParam }[] = [
  { key: 'all', id: 'tabCfrAll', label: 'All' },
  { key: 'synced', id: 'tabCfrSynced', label: 'Synced', status: 'Success' },
  { key: 'failed', id: 'tabCfrFailed', label: 'Failed', status: 'Failed' },
  { key: 'yetToSync', id: 'tabCfrYetToSync', label: 'Yet To Sync', status: 'YetToSync' },
]

/** The tab items of the CFR table with the count of each status from the status call (All is their sum): "Synced (2)". */
export const cfrStatusTabItems = (overview: CfrSyncOverview): TabItem<CfrStatusTabKey>[] => {
  const counts: Record<CfrStatusTabKey, number> = {
    all: overview.syncedCount + overview.failedCount + overview.yetToSyncCount,
    synced: overview.syncedCount,
    failed: overview.failedCount,
    yetToSync: overview.yetToSyncCount,
  }
  return CFR_STATUS_TABS.map((tab) => ({ key: tab.key, id: tab.id, label: `${tab.label} (${counts[tab.key]})` }))
}

/** The status the API filters the CFR table by for a tab, or undefined for the All tab. */
export const cfrStatusOfTab = (tab: CfrStatusTabKey): CfrSyncStatusParam | undefined => CFR_STATUS_TABS.find((item) => item.key === tab)?.status

/** The body of the Retry of one row: the user's id for a user row, none for the organisation row (the API then sends the organisation again). */
export const toCfrRetryInput = (organizationId: number, row: CfrSyncRow): CfrRunInput =>
  row.entityType === CFR_USER_ENTITY ? { organizationId, userIds: [toPositiveInt(row.identifier) ?? 0] } : { organizationId }

/** The label of the kind of a CFR row. */
export const cfrEntityLabel = (entityType: string): string => (entityType === CFR_USER_ENTITY ? 'User' : 'Organization')
