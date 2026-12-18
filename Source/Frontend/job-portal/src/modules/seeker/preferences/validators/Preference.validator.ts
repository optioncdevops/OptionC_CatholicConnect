import { z } from 'zod'
import { toPositiveInt } from '@app/utilities/valueConvert'

/** The limits of the job preferences (phase JP3 decision D3-8, JP-D12); the API validator and the SQL procedure are authoritative. */
export const PREFERENCE_LIMITS = Object.freeze({
  /** The most Places I Would Work. */
  placesMax: 5,
  /** The places one search shows (one page of `GetPreferencePlaces`). */
  pickerSize: 20,
} as const)

/** The kinds of a place (`PlaceKind`, JP11): 1 Diocese, 3 Parish, 4 School. */
export const PLACE_KIND = Object.freeze({ diocese: 1, parish: 3, school: 4 } as const)

/** The Kind choices of the place search. */
export const PLACE_KIND_OPTIONS = Object.freeze([
  { value: String(PLACE_KIND.diocese), label: 'Diocese' },
  { value: String(PLACE_KIND.parish), label: 'Parish' },
  { value: String(PLACE_KIND.school), label: 'School' },
] as const)

/** The texts of the Job Preferences form: the texts the API sends for the same rules (sentence case, backend rule 0.27). */
export const PREFERENCE_MESSAGES = Object.freeze({
  typesInvalid: 'Choose employment and workplace types from the list, each once.',
  placesTooMany: `Choose at most ${String(PREFERENCE_LIMITS.placesMax)} places you would work.`,
  placeInvalid: 'Choose a diocese, parish or school from the list.',
  placesNotUnique: 'Each place can be chosen only once.',
  openToWorkAdult: 'Open to Work is for people aged 18 or over.',
} as const)

/** The help texts of the Job Preferences page (body text, sentence case). */
export const PREFERENCE_HINTS = Object.freeze({
  places: `Up to ${String(PREFERENCE_LIMITS.placesMax)} dioceses, parishes or schools. Jobs open to people who want to work there are shown to you too.`,
  openToWork: 'Employers in the places you live or would work can find your profile and invite you to apply. They do not see your e-mail or résumés until you apply.',
  openToWorkMinor: 'Open to Work is for people aged 18 or over, so it stays off for your account.',
} as const)

/** True when every value is the id of a record and none is chosen twice. */
const idsOk = (items: string[]): boolean => items.every((item) => toPositiveInt(item) !== undefined) && new Set(items).size === items.length

/** True when the kind is a place kind (Diocese, Parish, School). */
const isPlaceKind = (kind: number): boolean => kind === PLACE_KIND.diocese || kind === PLACE_KIND.parish || kind === PLACE_KIND.school

/** One chosen place (its name travels with it for the list). */
const placeSchema = z.object({ kind: z.number(), id: z.number(), name: z.string(), parentName: z.string().nullable() })

/** The Job Preferences form: the types from the lists, at most `placesMax` distinct places, Open to Work only for an adult account (`isAdult`). */
export const preferencesSchema = (isAdult: boolean) =>
  z.object({
    employmentTypeIds: z.array(z.string()).refine(idsOk, PREFERENCE_MESSAGES.typesInvalid),
    workplaceTypeIds: z.array(z.string()).refine(idsOk, PREFERENCE_MESSAGES.typesInvalid),
    places: z
      .array(placeSchema)
      .max(PREFERENCE_LIMITS.placesMax, PREFERENCE_MESSAGES.placesTooMany)
      .refine((places) => places.every((place) => isPlaceKind(place.kind) && Number.isInteger(place.id) && place.id > 0), PREFERENCE_MESSAGES.placeInvalid)
      .refine((places) => new Set(places.map((place) => `${String(place.kind)}-${String(place.id)}`)).size === places.length, PREFERENCE_MESSAGES.placesNotUnique),
    openToWork: z.boolean().refine((value) => isAdult || !value, PREFERENCE_MESSAGES.openToWorkAdult),
  })
