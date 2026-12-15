import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** The query of the diocese list: the shared paging fields and the optional Customers Type filter (omitted = every category). */
export interface DioceseListQuery extends PageQuery {
  customersType?: number
}

/** The category of a diocese (Customers Type) as the API stores it: 1 Active Diocese, 2 Non - Active Diocese, 3 Former Diocese, 4 Temporarily Closed. */
export type DioceseCustomersType = 1 | 2 | 3 | 4

/** The administrator's gender as the API stores it: 0 male, 1 female. */
export type DioceseAdminGender = 0 | 1

/** A row of the diocese list (`Diocese/GetDioceses`): no administrator, password or file name is ever in a row. Dates are `yyyy-MM-ddT00:00:00`. */
export interface DioceseSummary {
  id: number
  code: string
  name: string
  startedOn: string
  establishedOn: string
  mobile: string
  addressLine1: string
  addressLine2: string | null
  city: string
  email: string
  isClosed: boolean
  customersType: DioceseCustomersType
  bishopName: string | null
  /** True when the diocese has parishes, vicariates or users other than its administrator: it cannot be deleted (409). */
  inUse: boolean
}

/** One diocese with the fields the form edits and the administrator account (`Diocese/GetDiocese`); the admin fields are null when it has none. */
/** The answer of `Diocese/CreateLoginTransfer`: the single-use transfer id and the address of the Diocese portal that exchanges it for a session. */
export interface LoginTransfer {
  transferId: string
  portalUrl: string
}

/** What `Diocese/CreateUserLoginTransfer` is asked for: the diocese and one of its users (a row of the Diocese Users page). */
export interface UserLoginTransferRequest {
  id: number
  userId: number
}

export interface Diocese {
  id: number
  code: string
  name: string
  motto: string | null
  startedOn: string
  establishedOn: string
  addressLine1: string
  addressLine2: string | null
  city: string
  stateId: number | null
  zipCode: string
  countryId: number
  email: string
  mobile: string
  phone: string | null
  fax: string | null
  website: string | null
  isClosed: boolean
  customersType: DioceseCustomersType
  bishopName: string | null
  /** True when `bishopName` is the name of the bishop's account (the Diocese portal's bishop, else a Bishop-role account of the diocese): the form shows it read only. */
  isBishopLinked: boolean
  hasLogo: boolean
  adminEmail: string | null
  adminFirstName: string | null
  adminLastName: string | null
  adminGender: DioceseAdminGender | null
}

/** A country of the diocese form (`Diocese/GetDioceseOptions`); `hasStates` says whether the State select is required. */
export interface DioceseCountryOption {
  countryId: number
  countryName: string
  countryCode: string | null
  hasStates: boolean
}

/** A state with its country: the form filters the list by the chosen country. */
export interface DioceseStateOption {
  stateId: number
  countryId: number
  stateName: string
}

/** The option lists of the form, in one call. */
export interface DioceseOptions {
  countries: DioceseCountryOption[]
  states: DioceseStateOption[]
}

/** A user of one diocese (`Diocese/GetDioceseUsers`): no password, hash or sign-in. */
export interface DioceseUser {
  userId: number
  firstName: string
  lastName: string
  email: string
  roleId: number
  roleName: string
  isActive: boolean
  isLocked: boolean
  isAdministrator: boolean
}

/** A page of the users of a diocese, with the diocese name for the page. */
export interface DioceseUsersPage extends PagedResult<DioceseUser> {
  dioceseName: string
}

/** The fields of the add and edit forms, typed; the service sends them as multipart form data (empty optional values are left out). */
export interface DioceseInput {
  code: string
  name: string
  motto: string | null
  startedOn: string
  establishedOn: string
  addressLine1: string
  addressLine2: string | null
  city: string
  countryId: number
  stateId: number | null
  zipCode: string
  email: string
  mobile: string
  phone: string | null
  fax: string | null
  website: string | null
  customersType: DioceseCustomersType
  bishopName: string | null
  /** A new logo (PNG or JPEG, within the file limits of the validator), or null to leave the logo as it is. */
  logo: File | null
}

/** The add form: the diocese and its administrator account (name, gender, sign-in e-mail and the password typed twice). */
export interface DioceseCreateInput extends DioceseInput {
  adminFirstName: string
  adminLastName: string
  adminGender: DioceseAdminGender
  adminEmail: string
  password: string
  confirmPassword: string
}

/** The edit form: the diocese only (the administrator account is asked for on an add and never changed by an edit); the logo can be removed. */
export interface DioceseUpdateInput extends DioceseInput {
  removeLogo: boolean
}

/** The values of the add and edit form (every field a string, the way a control holds it; the administrator fields are used by the add only); `utils` maps them to and from the API. */
export interface DioceseFormValues {
  code: string
  name: string
  motto: string
  startedOn: string
  establishedOn: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  email: string
  mobile: string
  phone: string
  fax: string
  website: string
  customersType: string
  bishopName: string
  adminFirstName: string
  adminLastName: string
  adminGender: string
  adminEmail: string
  password: string
  confirmPassword: string
  logo: File[]
  removeLogo: boolean
}

/** What a diocese screen reads from `location.state`: the id of the diocese to edit, or of the diocese whose users are listed. */
export interface DioceseLocationState {
  id: number
}
