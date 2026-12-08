import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The access columns every organisation output shows; the data is in the Donor and Event database. Dates are ISO text. One row of the access-rights list as it is. */
export interface OrganizationAccessRight {
  organizationId: number
  organizationName: string
  isDmsAccess: boolean
  isEventAccess: boolean
  dmsStartDate: string | null
  dmsEndDate: string | null
}

/** One row of the Organizations list (`Organization/GetOrganizations`). */
export interface OrganizationSummary extends OrganizationAccessRight {
  city: string
  state: string
  activeDonorCount: number
}

/** One organisation with every column of the form (`Organization/GetOrganization`). */
export interface Organization extends OrganizationAccessRight {
  city: string
  state: string
  address: string
  zipCode: string
  country: string
  phoneNumber: string
  fax: string
  email: string
  /** True when a logo was uploaded here; the image itself comes from `Organization/GetOrganizationLogo` (the stored file name is never sent). */
  hasLogo: boolean
}

/** One option of the State or Country select (`Organization/GetOrganizationOptions`): the state saves its `code`, the country its `name`. */
export interface OrganizationLookupItem {
  id: number
  name: string
  code: string
}

/** The lists of the organisation form. */
export interface OrganizationOptions {
  states: OrganizationLookupItem[]
  countries: OrganizationLookupItem[]
}

/** The query of the Organizations and Organization Rights lists: paging, search and sort (`id`, `endDate`, anything else the name). */
export type OrganizationListQuery = PageQuery

/** The editable columns of an add and an edit, as the API takes them (phone and fax as 10 digits, dates as `yyyy-MM-dd`). */
export interface OrganizationBaseInput {
  organizationName: string
  address: string
  city: string
  state: string
  zipCode: string
  country: string
  phoneNumber: string
  fax: string
  isDmsAccess: boolean
  isEventAccess: boolean
  dmsStartDate: string
  dmsEndDate: string
}

/** The body of `Organization/SaveOrganization`: the columns, the organisation e-mail (the first Admin's sign-in) and that Admin's password. */
export interface OrganizationCreateInput extends OrganizationBaseInput {
  email: string
  adminPassword: string
}

/** The body of `Organization/UpdateOrganization`. */
export interface OrganizationUpdateInput extends OrganizationBaseInput {
  organizationId: number
}

/** The answer of an add: the outcome and the new id. */
export interface OrganizationCreated {
  outcome: number
  organizationId: number
}

/** The values of the organisation form. */
export interface OrganizationFormValues {
  organizationName: string
  address: string
  city: string
  state: string
  zipCode: string
  country: string
  phoneNumber: string
  fax: string
  email: string
  isDmsAccess: boolean
  isEventAccess: boolean
  dmsStartDate: string
  dmsEndDate: string
  adminPassword: string
  confirmPassword: string
  /** The chosen logo, as a file list (at most one). */
  logo: File[]
  /** True when the saved logo is to be removed on save. */
  removeLogo: boolean
}

/** The two switches of one access-rights row. */
export interface OrganizationAccessSwitches {
  isDmsAccess: boolean
  isEventAccess: boolean
}

/** One row of the body of `OrganizationAccessRight/SaveOrganizationAccessRights`. */
export interface OrganizationAccessItem extends OrganizationAccessSwitches {
  organizationId: number
}

/** The answer of an access-rights save. */
export interface OrganizationAccessSaved {
  outcome: number
  rowsAffected: number
}

/** The tabs of the edit page of an organisation (an add shows the details only). */
export type OrganizationTabKey = 'details' | 'payment' | 'cfrSync'

/** The MattMoney payment settings of an organisation (`OrganizationPayment/GetOrganizationPayment`): the keys themselves are never returned, only whether one is stored. */
export interface OrganizationPayment {
  organizationId: number
  providerOrganizationId: number | null
  hasOrgKey: boolean
  hasAppKey: boolean
  isCardEnabled: boolean
  isAchEnabled: boolean
  settingsUpdatedOn: string | null
}

/** The body of `OrganizationPayment/SaveOrganizationPayment`: `orgKey` and `appKey` are write-only, `null` keeps the stored key. */
export interface OrganizationPaymentInput {
  organizationId: number
  providerOrganizationId: number
  orgKey: string | null
  appKey: string | null
  isCardEnabled: boolean
  isAchEnabled: boolean
}

/** The answer of a save: whether the organisation can now take payments (an Organization Key and at least one method). */
export interface OrganizationPaymentSaved {
  outcome: number
  organizationId: number
  canPay: boolean
}

/** The values of the Payment Settings form (the keys typed now; empty keeps the stored one). */
export interface OrganizationPaymentFormValues {
  providerOrganizationId: string
  orgKey: string
  appKey: string
  isCardEnabled: boolean
  isAchEnabled: boolean
}

/** The status tabs of the CFR table: every row, or only the synced, the failed or the not yet synced ones. */
export type CfrStatusTabKey = 'all' | 'synced' | 'failed' | 'yetToSync'

/** The `status` the CFR list accepts (the API's `CfrSyncStatusFilter` names); a request without it returns every row. */
export type CfrSyncStatusParam = 'Success' | 'Failed' | 'YetToSync'

/** The query of the CFR table (`OrganizationCfrSync/GetCfrSyncList`): the shared page query plus the status tab. */
export interface CfrSyncListQuery extends PageQuery {
  status?: CfrSyncStatusParam
}

/** The latest push of the organisation or of its Admin account to CFR (`OrganizationCfrSync/GetCfrSyncStatus`, `audit`). */
export interface CfrSyncAuditRow {
  entityType: string
  identifier: string
  displayName: string | null
  success: boolean
  outcome: string | null
  errorMessage: string | null
  /** When the push was made (UTC ISO text). */
  processedDate: string
}

/** The CFR sync status of one organisation (`OrganizationCfrSync/GetCfrSyncStatus`). `status` is the API's text: Success, Failed or Not Synced. */
export interface CfrSyncOverview {
  /** True when at least one product (Event or Donor) is enabled for the organisation. */
  isEnabled: boolean
  /** Each product is enabled on its own (script Optionccom_ed/080). */
  isEventEnabled: boolean
  isDonorEnabled: boolean
  /** The access of the organisation: Event CFR needs Event access, Donor CFR needs DMS access (script Optionccom_ed/081). */
  hasEventAccess: boolean
  hasDonorAccess: boolean
  /** True once the product accepted the organisation: its switch cannot be turned off then. */
  eventMigrated: boolean
  donorMigrated: boolean
  /** True when every enabled product accepted the organisation. */
  hasBeenMigrated: boolean
  hasPrimaryAdmin: boolean
  adminName: string | null
  adminEmail: string | null
  /** How many of the organisation row and its eligible users CFR accepted, refused on the latest push, or never received. */
  syncedCount: number
  failedCount: number
  yetToSyncCount: number
  status: string
  audit: CfrSyncAuditRow[]
}

/**
 * One row of the CFR rows table (`OrganizationCfrSync/GetCfrSyncList`): the organisation or one eligible user with the status of its latest push. Every push goes to both CFR
 * products (Event and Donor, owner 2026-12-03): `status` is the combined text (Success only when both accepted, Failed when either refused, else Yet To Sync), `eventStatus`
 * and `donorStatus` the text of each product.
 */
export interface CfrSyncRow {
  entityType: string
  identifier: string
  displayName: string | null
  email: string | null
  status: string
  eventStatus: string
  donorStatus: string
  outcome: string | null
  errorMessage: string | null
  /** When the latest push was recorded (UTC ISO text), or null when the row was never sent. */
  processedDate: string | null
}

/** One status badge of a CFR row: the product it belongs to (null when both products have the same status) and the API's status text. */
export interface CfrProductStatus {
  product: string | null
  status: string
}

/** The body of Sync Users and of the Retry of one row (`OrganizationCfrSync/RunCfrSync`): the organisation and, for a retry, the one user. */
export interface CfrRunInput {
  organizationId: number
  userIds?: number[]
}

/** The body of Enable CFR (`OrganizationCfrSync/UpdateCfrEnabled`): the organisation chosen on the screen and the switch. */
export interface CfrEnableInput {
  organizationId: number
  isEnabled: boolean
  /** The product the switch is for: 1 Event, 2 Donor (the API's EDApp values). */
  productId: number
}

/** The Enable CFR switch of one product, as the tab shows it. */
export interface CfrProductSwitch {
  /** The product id the API takes (1 Event, 2 Donor). */
  productId: number
  /** The product name, used in the label and the helper text. */
  name: string
  enabled: boolean
  /** True once the product accepted the organisation (it cannot be switched off then). */
  migrated: boolean
  /** True when the organisation has the access the product needs; without it the product cannot be switched on. */
  hasAccess: boolean
}
