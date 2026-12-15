import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** The category of a parish (Customers Type) as the API stores it: 1 Active Parish, 2 Non - Active Parish, 3 Former Parish, 4 Temporarily Closed. */
export type ParishCustomersType = 1 | 2 | 3 | 4

/** Gender of the parish administrator as the API stores it: 0 male, 1 female. */
export type ParishAdminGender = 0 | 1

/** The query of the parish list: the shared paging fields and the optional diocese and Customers Type filters (omitted = every diocese, every category). */
export interface ParishListQuery extends PageQuery {
  dioceseId?: number
  customersType?: number
}

/** A row of the parish list (`Parish/GetParishes`): no administrator, password or file name is ever in a row. Dates are `yyyy-MM-ddT00:00:00`. */
/** The answer of `Parish/CreateLoginTransfer`: the single-use transfer id and the address of the Parish portal that exchanges it for a session. */
export interface LoginTransfer {
  transferId: string
  portalUrl: string
}

/** What `Parish/CreateUserLoginTransfer` is asked for: the parish and one of its users (a row of the Parish Users page). */
export interface UserLoginTransferRequest {
  id: number
  userId: number
}

export interface ParishSummary {
  id: number
  dioceseId: number
  dioceseName: string
  code: string
  name: string
  startedOn: string
  establishedOn: string
  mobile: string
  addressLine1: string
  addressLine2: string | null
  city: string
  email: string
  customersType: ParishCustomersType
  parishPriest: string | null
  /** The mission parishes of the parish (they are managed in the Diocese portal). */
  missionParishCount: number
  /** True when the parish has mission parishes, a pastor or clergy, or accounts other than its administrator: it cannot be deleted (409). */
  inUse: boolean
}

/** One parish with the fields the form edits and its administrator account (`Parish/GetParish`); the admin fields are null when it has none. */
export interface Parish {
  id: number
  dioceseId: number
  dioceseName: string
  code: string
  name: string
  patron: string
  startedOn: string
  establishedOn: string
  addressLine1: string
  addressLine2: string | null
  city: string
  /** Null for a country that has no states. */
  stateId: number | null
  zipCode: string
  countryId: number
  mobile: string
  landline: string | null
  email: string
  website: string | null
  isMemberRegistrationEnabled: boolean
  customersType: ParishCustomersType
  parishPriest: string | null
  /** True when `parishPriest` is the name of the person flagged Parish Priest on the Parish portal (`dbo.Parish.PastorId`): the form shows it read only. */
  isParishPriestLinked: boolean
  hasLogo: boolean
  /** The parish priest (`dbo.Parish.PastorId`), or null. */
  pastorName: string | null
  /** The other pastors, comma separated and ordered by name, or null when there are none. */
  pastorNames: string | null
  missionParishCount: number
  /** The number of associate and assistant pastors (the pastors are not counted). */
  clergyCount: number
  adminEmail: string | null
  adminFirstName: string | null
  adminLastName: string | null
  adminGender: ParishAdminGender | null
}

/** A diocese of the filter and of the add form (`Parish/GetParishOptions`). */
export interface ParishDioceseOption {
  dioceseId: number
  dioceseCode: string
  dioceseName: string
}

/** A country of the form; `hasStates` says whether the State is required (a country without states saves a parish without one). */
export interface ParishCountryOption {
  countryId: number
  countryName: string
  countryCode: string | null
  hasStates: boolean
}

/** A state with its country: the form filters the list by the chosen country. */
export interface ParishStateOption {
  stateId: number
  countryId: number
  stateName: string
}

/** A pastor or clergy member that can be chosen for a new parish of the chosen diocese. */
export interface ParishPersonOption {
  personId: number
  personName: string
}

/** The option lists of the form: the dioceses, countries and states always; the two person lists only for the diocese asked for. */
export interface ParishOptions {
  dioceses: ParishDioceseOption[]
  countries: ParishCountryOption[]
  states: ParishStateOption[]
  /** Active pastors of the diocese who have no parish yet (empty when no diocese was asked for): the list of the Parish Priest and the Pastors selects. */
  pastors: ParishPersonOption[]
  /** Pastors, associate pastors and assistant pastors of the diocese (empty when no diocese was asked for). */
  clergy: ParishPersonOption[]
}

/** A user of one parish (`Parish/GetParishUsers`): no password, hash or sign-in. */
export interface ParishUser {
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

/** A page of the users of a parish, with the parish and diocese names for the page title. */
export interface ParishUsersPage extends PagedResult<ParishUser> {
  parishName: string
  dioceseName: string
}

/** The fields of the add and edit forms, typed; the service sends them as multipart form data (empty optional values are left out). */
export interface ParishInput {
  code: string
  name: string
  patron: string
  startedOn: string
  establishedOn: string
  addressLine1: string
  addressLine2: string | null
  city: string
  countryId: number
  /** Null (not sent) for a country without states. */
  stateId: number | null
  zipCode: string
  mobile: string
  landline: string | null
  email: string
  website: string | null
  isMemberRegistrationEnabled: boolean
  customersType: ParishCustomersType
  parishPriest: string | null
  /** A new logo (PNG or JPEG, at most 1 MB), or null to leave the logo as it is. */
  logo: File | null
}

/** The add form: the diocese (cannot be changed later), the optional parish priest, pastors and clergy, and the administrator account (name, gender, sign-in e-mail and the password typed twice). */
export interface ParishCreateInput extends ParishInput {
  dioceseId: number
  pastorId: number | null
  pastorIds: number[]
  associatePastorIds: number[]
  assistantPastorIds: number[]
  adminFirstName: string
  adminLastName: string
  adminGender: ParishAdminGender
  adminEmail: string
  password: string
  confirmPassword: string
}

/** The edit form: the parish only (the diocese, the clergy and the administrator account are not part of an update; the API keeps the account); the logo can be removed. */
export interface ParishUpdateInput extends ParishInput {
  removeLogo: boolean
}

/** The values of the add and edit form: every control holds text (ids as text), the switches hold booleans, the logo is a list of at most one file. */
export interface ParishFormValues {
  dioceseId: string
  code: string
  name: string
  patron: string
  startedOn: string
  establishedOn: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  mobile: string
  landline: string
  email: string
  website: string
  isMemberRegistrationEnabled: boolean
  customersType: string
  parishPriest: string
  adminFirstName: string
  adminLastName: string
  adminGender: string
  adminEmail: string
  password: string
  confirmPassword: string
  pastorId: string | null
  pastorIds: string[]
  associatePastorIds: string[]
  assistantPastorIds: string[]
  logo: File[]
  removeLogo: boolean
}
