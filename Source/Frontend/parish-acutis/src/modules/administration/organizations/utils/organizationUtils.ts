import type { Option } from '@app/components/formControls'
import type { TabItem } from '@app/components/ui'
import { isoDatePart } from '@app/utilities/dateFormat'
import { digitsOnly, formatUsPhone } from '@app/utilities/inputFormat'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CfrProductStatus, CfrProductSwitch, CfrRunInput, CfrStatusTabKey, CfrSyncOverview, CfrSyncRow, CfrSyncStatusParam, Organization, OrganizationAccessItem, OrganizationAccessSwitches, OrganizationBaseInput,
  OrganizationCreateInput, OrganizationFormValues, OrganizationLookupItem, OrganizationPayment, OrganizationPaymentFormValues, OrganizationPaymentInput, OrganizationTabKey,
  OrganizationUpdateInput,
} from '../types/Organization.types'

/** The routes of the organisation screens (rule F-22): the list, the add and edit form (the id in `location.state`) and the access rights. */
export const ORGANIZATION_PATHS = Object.freeze({
  list: '/organizations',
  add: '/add-organization',
  edit: '/edit-organization',
  accessRights: '/organization-access-rights',
} as const)

/** The country a new organisation starts with, as Donor's form does (the countries list starts with it). */
export const DEFAULT_COUNTRY_NAME = 'United States'

/** The text of an access flag, as the Donor list shows it. */
export const accessLabel = (hasAccess: boolean): string => (hasAccess ? 'Yes' : 'No')

/** The organisation id carried in `location.state` by the list's Edit action, or `undefined` when the page is opened without one. */
export const organizationIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state
  return typeof id === 'number' && Number.isSafeInteger(id) && id > 0 ? id : undefined
}

/** The State select: the name shown, the abbreviation saved. */
export const stateOptions = (states: readonly OrganizationLookupItem[]): Option[] => states.map((state) => ({ value: state.code, label: state.name }))

/** The Country select: the name shown and saved (the API checks the name). */
export const countryOptions = (countries: readonly OrganizationLookupItem[]): Option[] => countries.map((country) => ({ value: country.name, label: country.name }))

/** The values of an empty add form: the licence starts today, the country is the default one, Donor access on and Event access off (Donor's defaults). */
export const emptyOrganization = (today: string): OrganizationFormValues => ({
  organizationName: '', address: '', city: '', state: '', zipCode: '', country: DEFAULT_COUNTRY_NAME, phoneNumber: '', fax: '', email: '',
  isDmsAccess: true, isEventAccess: false, dmsStartDate: today, dmsEndDate: '', adminPassword: '', confirmPassword: '', logo: [], removeLogo: false,
})

/** Fills the edit form from the API record; the password fields stay empty (the API never returns a password). */
export const toFormValues = (organization: Organization): OrganizationFormValues => ({
  organizationName: organization.organizationName,
  address: organization.address,
  city: organization.city,
  state: organization.state,
  zipCode: organization.zipCode,
  country: organization.country,
  phoneNumber: formatUsPhone(organization.phoneNumber),
  fax: digitsOnly(organization.fax),
  email: organization.email,
  isDmsAccess: organization.isDmsAccess,
  isEventAccess: organization.isEventAccess,
  dmsStartDate: isoDatePart(organization.dmsStartDate),
  dmsEndDate: isoDatePart(organization.dmsEndDate),
  adminPassword: '',
  confirmPassword: '',
  logo: [],
  removeLogo: false,
})

const toBaseInput = (v: OrganizationFormValues): OrganizationBaseInput => ({
  organizationName: v.organizationName.trim(),
  address: v.address.trim(),
  city: v.city.trim(),
  state: v.state,
  zipCode: v.zipCode.trim(),
  country: v.country,
  phoneNumber: digitsOnly(v.phoneNumber),
  fax: digitsOnly(v.fax),
  isDmsAccess: v.isDmsAccess,
  isEventAccess: v.isEventAccess,
  dmsStartDate: v.dmsStartDate,
  dmsEndDate: v.dmsEndDate,
})

/** The body of an add. */
export const toCreateInput = (v: OrganizationFormValues): OrganizationCreateInput => ({ ...toBaseInput(v), email: v.email.trim(), adminPassword: v.adminPassword })

/** The body of an edit (the e-mail and the password are not sent: they do not change here). */
export const toUpdateInput = (organizationId: number, v: OrganizationFormValues): OrganizationUpdateInput => ({ ...toBaseInput(v), organizationId })

/** The rows the access-rights page changed, as the API takes them. */
export const toAccessItems = (changes: Readonly<Record<number, OrganizationAccessSwitches>>): OrganizationAccessItem[] =>
  Object.entries(changes).map(([organizationId, switches]) => ({ organizationId: toPositiveInt(organizationId) ?? 0, ...switches }))

/** The tabs of the edit page: the form first, then the CFR sync (ids per rule F-20). */
export const ORGANIZATION_TABS: TabItem<OrganizationTabKey>[] = [
  { key: 'details', id: 'tabOrganizationDetails', label: 'Organization Details' },
  { key: 'payment', id: 'tabPaymentSettings', label: 'Payment Settings' },
  { key: 'cfrSync', id: 'tabCfrSync', label: 'CFR Sync' },
]

/** The Payment Settings form of the stored settings: the key fields always start empty (a key is never read back). */
export const toPaymentForm = (settings: OrganizationPayment | undefined): OrganizationPaymentFormValues => ({
  providerOrganizationId: idToText(settings?.providerOrganizationId),
  orgKey: '',
  appKey: '',
  isCardEnabled: settings?.isCardEnabled ?? false,
  isAchEnabled: settings?.isAchEnabled ?? false,
})

/** The body of the Payment Settings save: an empty key is `null` (the stored key is kept). */
export const toPaymentInput = (organizationId: number, values: OrganizationPaymentFormValues): OrganizationPaymentInput => {
  const orgKey = values.orgKey.trim()
  const appKey = values.appKey.trim()
  return { organizationId, providerOrganizationId: toPositiveInt(values.providerOrganizationId) ?? 0, orgKey: orgKey === '' ? null : orgKey, appKey: appKey === '' ? null : appKey, isCardEnabled: values.isCardEnabled, isAchEnabled: values.isAchEnabled }
}

/** "Enabled" / "Disabled" beside a payment method switch. */
export const switchStateText = (enabled: boolean): string => (enabled ? 'Enabled' : 'Disabled')

/** The badge tone of the CFR sync status text the API sends (Success, Failed, Not Synced). */
export const cfrStatusTone = (status: string): 'success' | 'danger' | 'neutral' => (status === 'Success' ? 'success' : status === 'Failed' ? 'danger' : 'neutral')

/**
 * The status badges of a CFR row: one combined badge when the Event and Donor products have the same status, otherwise one badge per product (owner 2026-12-03).
 * @param row The row of the CFR table.
 * @returns The badges to show, in product order.
 */
export const cfrProductStatuses = (row: CfrSyncRow): CfrProductStatus[] =>
  row.eventStatus === row.donorStatus
    ? [{ product: null, status: row.status }]
    : [{ product: 'Event', status: row.eventStatus }, { product: 'Donor', status: row.donorStatus }]

/** The CFR product ids the API takes (its EDApp values). */
const CFR_EVENT_PRODUCT_ID = 1
const CFR_DONOR_PRODUCT_ID = 2

/**
 * The Enable CFR switches of the tab, one per CFR product, Event then Donor: an organisation can enable Donor first and Event later (owner 2026-12-07).
 * @param overview The CFR status of the organisation.
 * @returns The switches in product order.
 */
export const cfrProductSwitches = (overview: CfrSyncOverview): CfrProductSwitch[] => [
  { productId: CFR_EVENT_PRODUCT_ID, name: 'Event', enabled: overview.isEventEnabled, migrated: overview.eventMigrated, hasAccess: overview.hasEventAccess },
  { productId: CFR_DONOR_PRODUCT_ID, name: 'Donor', enabled: overview.isDonorEnabled, migrated: overview.donorMigrated, hasAccess: overview.hasDonorAccess },
]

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
