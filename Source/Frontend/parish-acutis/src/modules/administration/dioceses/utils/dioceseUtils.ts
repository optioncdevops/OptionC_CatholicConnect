import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { idToText, emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import { isoDatePart } from '@app/utilities/dateFormat'
import type { Diocese, DioceseAdminGender, DioceseCustomersType, DioceseReportFilters, LoginTransfer, DioceseCreateInput, DioceseFormValues, DioceseInput, DioceseSummary, DioceseUpdateInput } from '../types/Diocese.types'

/** The routes of the diocese screens (rule F-22): the list, the add and edit form (the id travels in `location.state`) and the users of one diocese. */
export const DIOCESE_PATHS = Object.freeze({
  list: '/diocese-details',
  add: '/add-diocese-details',
  edit: '/edit-diocese-details',
  users: '/diocese-users',
  report: '/diocese-report',
} as const)

/** The name of the report the Report API prints for the Diocese Report page (`PrintCatalog.DioceseList` in the backend). */
export const DIOCESE_LIST_REPORT = 'DioceseList'

/** The choices of the status filter of the Diocese Report; the values are the Report API's `isClosed` values, so no mapping is needed. Cleared = all. */
export const DIOCESE_REPORT_STATUS_OPTIONS = Object.freeze([{ value: 'false', label: 'Open' }, { value: 'true', label: 'Closed' }] as const)

/** The filters the Diocese Report page starts with: every diocese. */
export const INITIAL_DIOCESE_REPORT_FILTERS: DioceseReportFilters = Object.freeze({ search: '', isClosed: '' })

/** The categories of a diocese (Customers Type); the values are what the API stores (1 to 4). */
export const DIOCESE_CUSTOMERS_TYPE_OPTIONS = Object.freeze([
  { value: '1', label: 'Active Customers' },
  { value: '2', label: 'Non-Customers' },
  { value: '3', label: 'Former Customers' },
  { value: '4', label: 'Temporarily Closed' },
] as const)

/** The Customers Type the add form starts with: Active Customers. */
export const DIOCESE_DEFAULT_CUSTOMERS_TYPE = '1'

/** The choices of the Customers Type radio filter above the grid: 'All' first (id 'all' = no filter), then the four categories (ids are the API values). */
export const DIOCESE_CUSTOMERS_TYPE_FILTER_OPTIONS = Object.freeze([{ id: 'all', value: 'All' }, ...DIOCESE_CUSTOMERS_TYPE_OPTIONS.map((option) => ({ id: option.value, value: option.label }))])

/** The text of a Customers Type for a grid cell. */
export const dioceseCustomersTypeLabel = (customersType: DioceseCustomersType): string => DIOCESE_CUSTOMERS_TYPE_OPTIONS.find((option) => option.value === String(customersType))?.label ?? ''

/** The status a grid shows: a diocese that is temporarily closed is Inactive, every other one is Active. */
export const dioceseStatusLabel = (isClosed: boolean): string => (isClosed ? 'Inactive' : 'Active')

/** The choices of the administrator's gender; the values are what the API stores (0 male, 1 female). */
export const DIOCESE_GENDER_OPTIONS = Object.freeze([{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }] as const)

/** The id a diocese screen received in `location.state` (`navigate(path, { state: { id } })`), or `undefined` when there is none or it is not a positive whole number. */
export const dioceseIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state
  return typeof id === 'number' && Number.isSafeInteger(id) && id > 0 ? id : undefined
}

/** The path of the auto-login page of the Diocese portal, used when the API sends only the address of the portal. */
const AUTO_LOGIN_PATH = '/auto-login'

/**
 * The address the new tab opens: the portal address of the API with the transfer id in the query string (`?transferId=`). An address that is only the
 * portal root gets the `/auto-login` page of the Diocese portal; an address with a path is used as it is. An address that is not a URL is returned unchanged
 * (the shared `openInNewTab` then refuses it).
 */
export const toAutoLoginUrl = (transfer: LoginTransfer): string => {
  try {
    const url = new URL(transfer.portalUrl)
    if (url.pathname === '/') url.pathname = AUTO_LOGIN_PATH
    url.searchParams.set('transferId', transfer.transferId)
    return url.href
  } catch {
    return transfer.portalUrl
  }
}

/** The address of a list row on one line: line 1, line 2 and city, without the empty parts. */
export const dioceseAddress = (diocese: DioceseSummary): string => [diocese.addressLine1, diocese.addressLine2, diocese.city].filter((part) => part).join(', ')

/** A new form: the country chosen by the page (the legacy default was the United States) and nothing else; the category is Active Customers. */
export const emptyDiocese = (countryId = ''): DioceseFormValues => ({
  code: '', name: '', motto: '', startedOn: '', establishedOn: '', addressLine1: '', addressLine2: '', city: '', countryId, stateId: '', zipCode: '',
  email: '', mobile: '', phone: '', fax: '', website: '', customersType: DIOCESE_DEFAULT_CUSTOMERS_TYPE, bishopName: '', adminFirstName: '', adminLastName: '', adminGender: '', adminEmail: '',
  password: '', confirmPassword: '', logo: [], removeLogo: false,
})

/** Fills the edit form from the API record; the administrator fields stay empty (an edit neither shows nor sends the account). */
export const toFormValues = (diocese: Diocese): DioceseFormValues => ({
  code: diocese.code,
  name: diocese.name,
  motto: diocese.motto ?? '',
  startedOn: isoDatePart(diocese.startedOn),
  establishedOn: isoDatePart(diocese.establishedOn),
  addressLine1: diocese.addressLine1,
  addressLine2: diocese.addressLine2 ?? '',
  city: diocese.city,
  countryId: idToText(diocese.countryId),
  stateId: idToText(diocese.stateId),
  zipCode: formatUsZip(diocese.zipCode),
  email: diocese.email,
  mobile: formatUsPhone(diocese.mobile),
  phone: formatUsPhone(diocese.phone),
  fax: diocese.fax ?? '',
  website: diocese.website ?? '',
  customersType: String(diocese.customersType),
  bishopName: diocese.bishopName ?? '',
  adminFirstName: '',
  adminLastName: '',
  adminGender: '',
  adminEmail: '',
  password: '',
  confirmPassword: '',
  logo: [],
  removeLogo: false,
})

/** The gender the form holds (`'0'` or `'1'`, checked by the validator) as the API's value. */
const toGender = (value: string): DioceseAdminGender => (value === '1' ? 1 : 0)

/** The typed fields both calls send (ids as numbers, empty optional text as null, the first chosen logo as a file). */
const toDioceseInput = (v: DioceseFormValues): DioceseInput => ({
  code: v.code.trim(),
  name: v.name.trim(),
  motto: emptyToUndefined(v.motto) ?? null,
  startedOn: v.startedOn,
  establishedOn: v.establishedOn,
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2) ?? null,
  city: v.city.trim(),
  countryId: toPositiveInt(v.countryId) ?? 0,
  stateId: toPositiveInt(v.stateId) ?? null,
  zipCode: v.zipCode.trim(),
  email: v.email.trim(),
  mobile: v.mobile.trim(),
  phone: emptyToUndefined(v.phone) ?? null,
  fax: emptyToUndefined(v.fax) ?? null,
  website: emptyToUndefined(v.website) ?? null,
  customersType: toPositiveInt(v.customersType) as DioceseCustomersType,
  bishopName: emptyToUndefined(v.bishopName) ?? null,
  logo: v.logo[0] ?? null,
})

/** The body of an add: the diocese and its administrator account with the password typed twice. */
export const toCreateInput = (v: DioceseFormValues): DioceseCreateInput => ({
  ...toDioceseInput(v),
  adminFirstName: v.adminFirstName.trim(),
  adminLastName: v.adminLastName.trim(),
  adminGender: toGender(v.adminGender),
  adminEmail: v.adminEmail.trim(),
  password: v.password,
  confirmPassword: v.confirmPassword,
})

/** The body of an update: the diocese without any administrator value (the API keeps the account); `removeLogo` is ignored by the API when a new logo is sent. */
export const toUpdateInput = (v: DioceseFormValues): DioceseUpdateInput => ({ ...toDioceseInput(v), removeLogo: v.removeLogo })
