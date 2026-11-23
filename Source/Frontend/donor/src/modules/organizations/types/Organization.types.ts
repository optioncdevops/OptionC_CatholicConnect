import type { PageQuery } from '@app/api/unwrapEnvelope'

/** A row of the organisation list (`Organization/GetList`); dates come back as `yyyy-MM-ddT00:00:00`. */
export interface OrganizationSummary {
  organizationId: number
  organizationName: string
  isDmsAccess: boolean
  isEventAccess: boolean
  dmsStartDate: string | null
  dmsEndDate: string | null
  city: string | null
  state: string | null
  hasLogo: boolean
  activeDonorCount: number
}

/** One organisation with every form field (`Organization/GetById`); `state` is the abbreviation, `country` the name. */
export interface Organization extends Omit<OrganizationSummary, 'activeDonorCount'> {
  address: string | null
  zipCode: string | null
  country: string | null
  phoneNumber: string | null
  fax: string | null
  email: string | null
}

/** The fields an add and an edit both send (JSON): the state as its abbreviation, the country as its name, phone and fax as digits, dates `yyyy-MM-dd`. */
export interface OrganizationInput {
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

/** The body of `Organization/Create`: the organisation, its e-mail (the first Admin's sign-in) and the first Admin's password. */
export interface OrganizationCreateInput extends OrganizationInput {
  email: string
  adminPassword: string
}

/** The body of `Organization/Update`: no e-mail and no password. */
export interface OrganizationUpdateInput extends OrganizationInput {
  organizationId: number
}

/** The answer of `Organization/Create`. */
export interface OrganizationCreated {
  outcome: number
  organizationId: number
}

/** A row of `Organization/GetAccessRights` (organisations whose licence has not ended). */
export interface OrganizationAccessRight {
  organizationId: number
  organizationName: string
  isDmsAccess: boolean
  isEventAccess: boolean
  dmsStartDate: string | null
  dmsEndDate: string | null
}

/** The two switches of an access rights row: Donor (DMS) and Event (EMS) access. */
export interface OrganizationAccessSwitches {
  isDmsAccess: boolean
  isEventAccess: boolean
}

/** One changed row of the access rights page (both switches travel, the procedure stores both). */
export interface OrganizationAccessItem extends OrganizationAccessSwitches {
  organizationId: number
}

/** The body of `Organization/SaveAccessRights`. */
export interface OrganizationAccessInput {
  items: OrganizationAccessItem[]
}

/** An entry of a look-up list (`Lookup/GetStates`, `Lookup/GetCountries`). */
export interface LookupItem {
  id: number
  name: string
  code: string
}

/** What the edit route receives in `location.state` (rule F-22). */
export interface OrganizationRouteState {
  id: number
}

/** The values of the organisation form: everything as text, phone and fax as digits, the logo as the list of chosen files (none or one). */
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
  logo: File[]
}

/** The tabs of the edit page of an organisation (an add shows the details only). */
export type OrganizationTabKey = 'details' | 'cfrSync'

/** The status tabs of the CFR table: every row, or only the synced, the failed or the not yet synced ones. */
export type CfrStatusTabKey = 'all' | 'synced' | 'failed' | 'yetToSync'

/** The `status` the CFR list accepts (the API's `CfrSyncStatusFilter` names); a request without it returns every row. */
export type CfrSyncStatusParam = 'Success' | 'Failed' | 'YetToSync'

/** The query of the CFR table (`CfrSync/GetCfrSyncList`): the shared page query plus the status tab. */
export interface CfrSyncListQuery extends PageQuery {
  status?: CfrSyncStatusParam
}

/** The latest push of the organisation or of its Admin account to CFR (`CfrSync/GetCfrSyncStatus`, `audit`). */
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

/** The CFR sync status of one organisation (`CfrSync/GetCfrSyncStatus`). `status` is the API's text: Success, Failed or Not Synced. */
export interface CfrSyncOverview {
  isEnabled: boolean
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

/** One row of the CFR rows table (`CfrSync/GetCfrSyncList`): the organisation or one eligible user with the status of its latest push. `status` is the API's text: Success, Failed or Yet To Sync. */
export interface CfrSyncRow {
  entityType: string
  identifier: string
  displayName: string | null
  email: string | null
  status: string
  outcome: string | null
  errorMessage: string | null
  /** When the latest push was recorded (UTC ISO text), or null when the row was never sent. */
  processedDate: string | null
}

/** The body of Sync Users and of the Retry of one row (`CfrSync/RunCfrSync`): the organisation and, for a retry, the one user. */
export interface CfrRunInput {
  organizationId: number
  userIds?: number[]
}

/** The body of Enable CFR (`CfrSync/UpdateCfrEnabled`): the organisation chosen on the screen and the switch. */
export interface CfrEnableInput {
  organizationId: number
  isEnabled: boolean
}
