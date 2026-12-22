import { isoDatePart } from '@app/utilities/dateFormat'
import { digitsOnly, formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { DioceseFormValues, DioceseInput, DioceseProfile, LookupOption } from '../types/Diocese.types'
import { LANDLINE_DEFAULT_COUNTRY_CODE } from '../validators/Diocese.validator'

/** The landline as the form shows it: a number of the United States (or of a record without a code) as `(999) 999-9999`, any other number as its digits. */
export const toLandlineText = (code: string | null | undefined, phone: string | null | undefined): string =>
  (code ?? LANDLINE_DEFAULT_COUNTRY_CODE) === LANDLINE_DEFAULT_COUNTRY_CODE ? formatUsPhone(digitsOnly(phone).length === 11 && digitsOnly(phone).startsWith('1') ? digitsOnly(phone).slice(1) : phone) : digitsOnly(phone)

/** The landline as the view shows it: the code and the number (`+1 (202) 555-0123`); the number alone for a record saved without a code; a blank when there is no number. */
export const toLandlineView = (code: string | null | undefined, phone: string | null | undefined): string => {
  const number = toLandlineText(code, phone)
  return number === '' || !code ? number : `${code} ${number}`
}

/** The `tel:` address that dials a phone number as the view shows it: its digits, with the leading plus kept; nothing when the text holds no digit. */
export const toTelHref = (phone: string | null | undefined): string | undefined => {
  const digits = digitsOnly(phone)
  return digits === '' ? undefined : `tel:${(phone ?? '').trim().startsWith('+') ? '+' : ''}${digits}`
}

/** Whether the person asked for less motion, so a scroll or a jump happens at once and does not animate. */
const prefersCalm = (): boolean => window.matchMedia('(prefers-reduced-motion: reduce)').matches

/** Moves the person to a control: scrolls it into view and focuses it (no animation when reduced motion is asked for). */
export const goToControl = (controlId: string) => {
  const target = document.getElementById(controlId)
  if (!target) return
  target.scrollIntoView({ behavior: prefersCalm() ? 'auto' : 'smooth', block: 'center' })
  target.focus({ preventScroll: true })
}

/** Scrolls the page back to its top, so the title and the page buttons are visible (no animation when reduced motion is asked for). */
export const scrollPageToTop = () => { window.scrollTo({ top: 0, behavior: prefersCalm() ? 'auto' : 'smooth' }) }

/** The routes of the diocese screen (rule F-22): one page, the diocese is the signed-in user's own. */
export const DIOCESE_PATHS = Object.freeze({ details: '/diocese', home: '/' } as const)

/** A form list of the API as select options (the id as text). */

export const toSelectOptions = (list: readonly LookupOption[]) => list.map((item) => ({ value: idToText(item.id), label: item.name }))

/** Fills the form from the API record: a missing text is an empty field, the ids become text for the selects, the dates `yyyy-MM-dd`. */
export const toFormValues = (profile: DioceseProfile): DioceseFormValues => ({
  code: profile.code ?? '',
  name: profile.name,
  motto: profile.motto ?? '',
  bishopId: idToText(profile.bishopId),
  bishopSecretaryId: idToText(profile.bishopSecretaryId),
  vicarGeneralId: idToText(profile.vicarGeneralId),
  administratorId: idToText(profile.administratorId),
  startedOn: isoDatePart(profile.startedOn),
  establishedOn: isoDatePart(profile.establishedOn),
  addressLine1: profile.addressLine1 ?? '',
  addressLine2: profile.addressLine2 ?? '',
  city: profile.city ?? '',
  countryId: idToText(profile.countryId),
  stateId: idToText(profile.stateId),
  zipCode: formatUsZip(profile.zipCode),
  email: profile.email ?? '',
  mobile: formatUsPhone(profile.mobile),
  landlineCountryCode: profile.landlineCountryCode ?? LANDLINE_DEFAULT_COUNTRY_CODE,
  phone: toLandlineText(profile.landlineCountryCode, profile.phone),
  fax: formatUsPhone(profile.fax),
  website: profile.website ?? '',
  history: profile.history ?? '',
  notes: profile.notes ?? '',
})

/** The body of the update call (the code is shown, not sent): trimmed texts, ids as numbers, blank optional texts as `null`. */
export const toInput = (v: DioceseFormValues): DioceseInput => ({
  name: v.name.trim(),
  motto: emptyToUndefined(v.motto) ?? null,
  bishopId: toPositiveInt(v.bishopId) ?? null,
  bishopSecretaryId: toPositiveInt(v.bishopSecretaryId) ?? null,
  vicarGeneralId: toPositiveInt(v.vicarGeneralId) ?? null,
  administratorId: toPositiveInt(v.administratorId) ?? null,
  startedOn: v.startedOn,
  establishedOn: v.establishedOn,
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2) ?? null,
  city: v.city.trim(),
  stateId: toPositiveInt(v.stateId) ?? 0,
  zipCode: v.zipCode.trim(),
  countryId: toPositiveInt(v.countryId) ?? 0,
  email: v.email.trim(),
  mobile: v.mobile.trim(),
  landlineCountryCode: emptyToUndefined(v.phone) === undefined ? null : v.landlineCountryCode,
  phone: emptyToUndefined(v.phone) ?? null,
  fax: emptyToUndefined(digitsOnly(v.fax)) ?? null,
  website: emptyToUndefined(v.website) ?? null,
  history: emptyToUndefined(v.history) ?? null,
  notes: emptyToUndefined(v.notes) ?? null,
})
