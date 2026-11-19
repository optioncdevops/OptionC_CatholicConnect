import type { Option } from '@app/components/form'
import { isoDatePart } from '@app/utilities/dateFormat'
import { toPhoneDigits } from '@app/utilities/phoneFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import type {
  LookupItem, Organization, OrganizationAccessItem, OrganizationAccessSwitches, OrganizationCreateInput, OrganizationFormValues, OrganizationInput, OrganizationRouteState, OrganizationUpdateInput,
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
  zipCode: organization.zipCode ?? '',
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
