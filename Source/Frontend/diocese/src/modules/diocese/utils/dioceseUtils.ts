import type { IdentityFact } from '@app/components/layout'
import { formatDate, isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { DioceseFormValues, DioceseInput, DioceseProfile, LookupOption } from '../types/Diocese.types'

/** The routes of the diocese screen (rule F-22): one page, the diocese is the signed-in user's own. */
export const DIOCESE_PATHS = Object.freeze({ details: '/diocese', home: '/' } as const)

/** A form list of the API as select options (the id as text). */
/** The required fields of the two sections that have any, to count how many are filled (the same fields the validator requires). */
const REQUIRED_BASIC: readonly (keyof DioceseFormValues)[] = ['name', 'startedOn', 'establishedOn']
const REQUIRED_ADDRESS: readonly (keyof DioceseFormValues)[] = ['addressLine1', 'city', 'countryId', 'stateId', 'zipCode', 'email', 'mobile']

const filled = (values: Partial<DioceseFormValues>, keys: readonly (keyof DioceseFormValues)[]) => ({ done: keys.filter((key) => (values[key] ?? '').toString().trim() !== '').length, total: keys.length })

/** How many required fields each section holds a value for now, for the chips of the section headers. */
export const toSectionProgress = (values: Partial<DioceseFormValues>) => ({ basic: filled(values, REQUIRED_BASIC), address: filled(values, REQUIRED_ADDRESS) })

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
  zipCode: profile.zipCode ?? '',
  email: profile.email ?? '',
  mobile: profile.mobile ?? '',
  phone: profile.phone ?? '',
  fax: profile.fax ?? '',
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
  phone: emptyToUndefined(v.phone) ?? null,
  fax: emptyToUndefined(v.fax) ?? null,
  website: emptyToUndefined(v.website) ?? null,
  history: emptyToUndefined(v.history) ?? null,
  notes: emptyToUndefined(v.notes) ?? null,
})

/** The facts of the identity card at the top of the page: the bishop, the year the diocese was established and where it is, from what the form holds now. */
export const toDioceseFacts = (bishop: string | undefined, establishedOn: string | undefined, city: string | undefined, stateName: string | undefined): IdentityFact[] => [
  { label: 'Bishop', value: bishop },
  { label: 'Established', value: establishedOn ? formatDate(establishedOn) : undefined },
  { label: 'Location', value: joinFilled([city, stateName]) },
]
