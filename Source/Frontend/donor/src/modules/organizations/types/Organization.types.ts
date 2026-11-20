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
