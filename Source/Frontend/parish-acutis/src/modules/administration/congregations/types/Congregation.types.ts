import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The kind of a congregation as the API stores it: 1 Men, 2 Women. */
export type CongregationTypeValue = 1 | 2

/** A row of the congregation master list (`Congregation/GetCongregations`). */
export interface CongregationSummary {
  id: number
  congregationType: CongregationTypeValue
  name: string
  abbreviation: string | null
  canonicalRight: number
  isActive: boolean
  /** The number of dioceses the congregation is present in. */
  dioceseCount: number
  /** True when a diocese or a province uses the congregation: it cannot be deleted (409). */
  inUse: boolean
}

/** The query of the master list: paging, search, sort and the type and right filters. */
export interface CongregationListQuery extends PageQuery {
  congregationType?: number
  canonicalRight?: number
}

/** One congregation with the fields the form edits (`Congregation/GetCongregation`); the stored logo file name is never sent. */
export interface Congregation {
  id: number
  congregationType: CongregationTypeValue
  name: string
  abbreviation: string | null
  canonicalRight: number
  instituteForm: number
  isClerical: boolean | null
  homeDioceseId: number | null
  homeDioceseName: string | null
  founder: string | null
  foundedPlace: string | null
  foundedYear: number | null
  charism: string | null
  feastDay: string | null
  generalateAddress: string | null
  generalateCity: string | null
  generalateCountryId: number | null
  generalateCountryName: string | null
  website: string | null
  isActive: boolean
  hasLogo: boolean
  dioceseCount: number
  provinceCount: number
}

/** A congregation of the Link To Existing picker, or a live diocese of the home diocese select (`Congregation/GetCongregationOptions`). */
export interface CongregationOption {
  id: number
  congregationType: CongregationTypeValue
  name: string
  abbreviation: string | null
}

/** A live diocese of the home diocese select. */
export interface CongregationDioceseOption {
  id: number
  name: string
}

/** The answer of `Congregation/GetCongregationOptions`. */
export interface CongregationOptions {
  congregations: CongregationOption[]
  dioceses: CongregationDioceseOption[]
}

/** A country of the Country selects (`Lookup/GetCountries`); `hasStates` says whether a State can be chosen. */
export interface CongregationCountry {
  countryId: number
  countryName: string
  countryCode: string | null
  hasStates: boolean
}

/** A state of a country (`Lookup/GetStates`). */
export interface CongregationState {
  stateId: number
  stateName: string
  stateCode: string | null
}

/** The JSON body of an add or update (ids as numbers, empty optional text as null); never a creator, an updater or a file name. */
export interface CongregationInput {
  congregationType: number
  name: string
  abbreviation: string | null
  canonicalRight: number
  instituteForm: number
  isClerical: boolean | null
  homeDioceseId: number | null
  founder: string | null
  foundedPlace: string | null
  foundedYear: number | null
  charism: string | null
  feastDay: string | null
  generalateAddress: string | null
  generalateCity: string | null
  generalateCountryId: number | null
  website: string | null
  isActive: boolean
}

/** The values of the congregation form (selects and numbers as text, the chosen logo as a file list). */
export interface CongregationFormValues {
  congregationType: string
  name: string
  abbreviation: string
  canonicalRight: string
  instituteForm: string
  isClerical: string
  homeDioceseId: string
  founder: string
  foundedPlace: string
  foundedYear: string
  charism: string
  feastDay: string
  generalateAddress: string
  generalateCity: string
  generalateCountryId: string
  website: string
  isActive: boolean
  logo: File[]
  removeLogo: boolean
}

/** A row of the province list of a congregation (`CongregationProvince/GetProvinces`). */
export interface ProvinceSummary {
  id: number
  congregationId: number
  name: string
  city: string | null
  stateName: string | null
  countryName: string | null
  provincialSuperior: string | null
  email: string | null
  phone: string | null
  isActive: boolean
  /** True when a diocese uses the province: it cannot be deleted (409). */
  inUse: boolean
}

/** The query of the province list: the congregation plus paging, search and sort. */
export interface ProvinceListQuery extends PageQuery {
  congregationId: number
}

/** One province with the fields the form edits (`CongregationProvince/GetProvince`). */
export interface Province {
  id: number
  congregationId: number
  congregationName: string
  name: string
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  provincialSuperior: string | null
  email: string | null
  phone: string | null
  website: string | null
  isActive: boolean
}

/** The JSON body of a province save (the congregation is sent on an add only). */
export interface ProvinceInput {
  name: string
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  provincialSuperior: string | null
  email: string | null
  phone: string | null
  website: string | null
  isActive: boolean
}

/** The values of the province form. */
export interface ProvinceFormValues {
  name: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  provincialSuperior: string
  email: string
  phone: string
  website: string
  isActive: boolean
}

/** What the province form page receives in `location.state`: the congregation, and the province on an edit. */
export interface ProvinceRouteState {
  congregationId: number
  id?: number
}
