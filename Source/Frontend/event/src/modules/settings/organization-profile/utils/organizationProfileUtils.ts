import type { Option } from '@app/components/form'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  OrganizationProfileDetail,
  OrganizationProfileFormValues,
  OrganizationProfileInput,
  ProfileCountry,
  ProfileLookup,
  ProfileState,
} from '../types/OrganizationProfile.types'

/** Fills the form from the API profile (an absent text is an empty field; a select holds the id as text). */
export const toFormValues = (profile: OrganizationProfileDetail): OrganizationProfileFormValues => ({
  organizationName: profile.organizationName,
  addressLine1: profile.addressLine1 ?? '',
  addressLine2: profile.addressLine2 ?? '',
  city: profile.city ?? '',
  countryId: idToText(profile.countryId),
  stateId: idToText(profile.stateId),
  zipCode: formatUsZip(profile.zipCode),
  phone: formatUsPhone(profile.phone),
  email: profile.email ?? '',
  webAddress: profile.webAddress ?? '',
  twitter: profile.twitter ?? '',
  facebook: profile.facebook ?? '',
  industryId: idToText(profile.industryId),
  businessTypeId: idToText(profile.businessTypeId),
  currencyCode: profile.currencyCode,
})

/** The body of the save from the form values: trimmed texts, an empty optional text as `null`, and no state when the country has none. */
export const toInput = (values: OrganizationProfileFormValues, hasStates: boolean): OrganizationProfileInput => ({
  organizationName: values.organizationName.trim(),
  addressLine1: emptyToUndefined(values.addressLine1) ?? null,
  addressLine2: emptyToUndefined(values.addressLine2) ?? null,
  city: emptyToUndefined(values.city) ?? null,
  stateId: hasStates ? (toPositiveInt(values.stateId) ?? null) : null,
  zipCode: emptyToUndefined(values.zipCode) ?? null,
  countryId: toPositiveInt(values.countryId) ?? 0,
  phone: values.phone.trim(),
  email: values.email.trim(),
  webAddress: emptyToUndefined(values.webAddress) ?? null,
  twitter: emptyToUndefined(values.twitter) ?? null,
  facebook: emptyToUndefined(values.facebook) ?? null,
  industryId: toPositiveInt(values.industryId) ?? null,
  businessTypeId: toPositiveInt(values.businessTypeId) ?? null,
  currencyCode: emptyToUndefined(values.currencyCode) ?? null,
})

/** The countries as the options of a select (the id as text). */
export const toCountryOptions = (countries: readonly ProfileCountry[] | undefined): Option[] => (countries ?? []).map((country) => ({ value: idToText(country.id), label: country.name }))

/** The states as the options of a select (the id as text). */
export const toStateOptions = (states: readonly ProfileState[] | undefined): Option[] => (states ?? []).map((state) => ({ value: idToText(state.id), label: state.name }))

/** The industries or the business types as the options of a select (the id as text). */
export const toLookupOptions = (items: readonly ProfileLookup[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** True when the country with this id (as text) has states; false for an unknown country or before the countries are loaded. */
export const countryHasStates = (countries: readonly ProfileCountry[] | undefined, countryId: string): boolean =>
  (countries ?? []).some((country) => idToText(country.id) === countryId && country.hasStates)
