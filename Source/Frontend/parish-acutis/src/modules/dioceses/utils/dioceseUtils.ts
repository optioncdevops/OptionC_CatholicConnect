import { idToText, emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import { isoDatePart } from '@app/utilities/dateFormat'
import type { Diocese, DioceseAdminGender, DioceseReportFilters, DioceseReportStatus, LoginTransfer, DioceseCreateInput, DioceseFormValues, DioceseInput, DioceseSummary, DioceseUpdateInput } from '../types/Diocese.types'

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

/** The choices of the status filter of the Diocese Report; clearing the select means all dioceses. */
export const DIOCESE_REPORT_STATUS_OPTIONS = Object.freeze([{ value: 'open', label: 'Open' }, { value: 'closed', label: 'Closed' }] as const)

/** The filters the Diocese Report page starts with: every diocese. */
export const INITIAL_DIOCESE_REPORT_FILTERS: DioceseReportFilters = Object.freeze({ search: '', status: '' })

/** The status filter of a select value (`null` when the select was cleared). */
export const toDioceseReportStatus = (value: string | null): DioceseReportStatus => (value === 'open' || value === 'closed' ? value : '')

/**
 * The report URL of the DevExpress viewer for the filters (`PrintCatalog` in the backend): `DioceseList?search=Ma&isClosed=false`. An empty
 * search or status is left out (all dioceses); the list is sorted by name, as the Diocese Details page starts.
 */
export const toDioceseReportUrl = (filters: DioceseReportFilters): string => {
  const parameters = new URLSearchParams()
  const search = filters.search.trim()
  if (search) parameters.set('search', search)
  if (filters.status) parameters.set('isClosed', filters.status === 'closed' ? 'true' : 'false')
  const query = parameters.toString()
  return query ? `${DIOCESE_LIST_REPORT}?${query}` : DIOCESE_LIST_REPORT
}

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

/** A new form: the country chosen by the page (the legacy default was the United States) and nothing else; the diocese is open. */
export const emptyDiocese = (countryId = ''): DioceseFormValues => ({
  code: '', name: '', motto: '', startedOn: '', establishedOn: '', addressLine1: '', addressLine2: '', city: '', countryId, stateId: '', zipCode: '',
  email: '', mobile: '', phone: '', fax: '', website: '', isClosed: false, adminFirstName: '', adminLastName: '', adminGender: '', adminEmail: '',
  password: '', confirmPassword: '', logo: [], removeLogo: false,
})

/** Fills the edit form from the API record; the password fields stay empty (the API never returns a password). */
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
  zipCode: diocese.zipCode,
  email: diocese.email,
  mobile: diocese.mobile,
  phone: diocese.phone ?? '',
  fax: diocese.fax ?? '',
  website: diocese.website ?? '',
  isClosed: diocese.isClosed,
  adminFirstName: diocese.adminFirstName ?? '',
  adminLastName: diocese.adminLastName ?? '',
  adminGender: diocese.adminGender === null ? '' : String(diocese.adminGender),
  adminEmail: diocese.adminEmail ?? '',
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
  isClosed: v.isClosed,
  adminFirstName: v.adminFirstName.trim(),
  adminLastName: v.adminLastName.trim(),
  adminGender: toGender(v.adminGender),
  adminEmail: v.adminEmail.trim(),
  logo: v.logo[0] ?? null,
})

/** The body of an add: the diocese and the administrator's password typed twice. */
export const toCreateInput = (v: DioceseFormValues): DioceseCreateInput => ({ ...toDioceseInput(v), password: v.password, confirmPassword: v.confirmPassword })

/** The body of an update: the password pair only when a new password was typed; `removeLogo` is ignored by the API when a new logo is sent. */
export const toUpdateInput = (v: DioceseFormValues): DioceseUpdateInput => ({
  ...toDioceseInput(v),
  password: v.password === '' ? null : v.password,
  confirmPassword: v.password === '' ? null : v.confirmPassword,
  removeLogo: v.removeLogo,
})
