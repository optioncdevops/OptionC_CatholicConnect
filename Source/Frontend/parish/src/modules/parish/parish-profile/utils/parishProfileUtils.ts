import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { formatClockTime, formatDate, isoDatePart } from '@app/utilities/dateFormat'
import { richTextToPlain } from '@app/utilities/richText'
import { emptyToUndefined, idToText, joinFilled, shortenText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  ParishClergyMember, ParishMassTime, ParishMinistryKind, ParishOfficeDay, ParishOfficeTiming, ParishProfile, ParishProfileFormValues, ParishProfileUpdateInput,
  PastorHistoryQuery,
} from '../types/ParishProfile.types'

/**
 * The start of the pastor message for its card as plain text (the message is rich text: cutting its HTML would break the tags), and whether the text goes
 * on; a message that fits is shown whole as rich text, a longer one shows this start and Read More opens the whole message.
 */
export const pastorMessagePreview = (message: string, maxLength: number): { preview: string; hasMore: boolean } => {
  const preview = shortenText(richTextToPlain(message), maxLength)
  return { preview, hasMore: preview.endsWith('\u2026') }
}

/** The year the parish was established ("1952"), or an empty text when the date is missing. */
export const establishedYear = (parish: ParishProfile): string => (isPlaceholderDate(parish.establishedOn) ? '' : isoDatePart(parish.establishedOn).slice(0, 4))

/** The data migration wrote 1900-01-01 into every required parish date the legacy system had no value for (Doc/Migration/DataMigration/README.md); it is not a real date. */
export const isPlaceholderDate = (value: string | null | undefined): boolean => isoDatePart(value) === '1900-01-01'

/** A parish date for display: the migration placeholder shows as Not Recorded, any other date in the US format (the stored value is not changed). */
export const parishDateText = (value: string | null | undefined): string => (isPlaceholderDate(value) ? 'Not Recorded' : formatDate(value))

/** The languages of the mass schedule in the banner ("English & Spanish Masses"), or an empty text when there are no mass times. */
export const massLanguagesLabel = (schedule: readonly ParishMassTime[]): string => {
  const languages = [...new Set(schedule.map((mass) => mass.languageName.trim()).filter((name) => name !== ''))]
  return languages.length === 0 ? '' : `${languages.join(' & ')} Masses`
}

/** When a mass is said: the days of a recurring schedule, or the date of a dated one. */
export const massWhen = (mass: Pick<ParishMassTime, 'days' | 'scheduleDate'>): string => (mass.scheduleDate ? formatDate(mass.scheduleDate) : mass.days ?? '-')

/** The names of the ministry kinds (`Parish.vw_Ministry`). */
const MINISTRY_KINDS: readonly { value: ParishMinistryKind; label: string }[] = Object.freeze([
  { value: 1, label: 'Association' },
  { value: 2, label: 'Council' },
  { value: 4, label: 'Community' },
])

/** The name of a ministry kind. */
export const ministryKindName = (kind: ParishMinistryKind): string => MINISTRY_KINDS.find((item) => item.value === kind)?.label ?? '-'

/** The week days of the office timings (`Parish.MassDay` 1 to 7, the ids of the API). */
const WEEK_DAYS: readonly { id: number; name: string }[] = Object.freeze([
  { id: 1, name: 'Monday' }, { id: 2, name: 'Tuesday' }, { id: 3, name: 'Wednesday' }, { id: 4, name: 'Thursday' },
  { id: 5, name: 'Friday' }, { id: 6, name: 'Saturday' }, { id: 7, name: 'Sunday' },
])

/**
 * The Office Timings of the Parish page: every week day, Monday first, with its periods on one line ("09:00 - 12:30, 15:00 - 18:00") or "Closed"; no days
 * when the parish has entered no office timings at all, or the API sent none (the section then shows its empty state).
 */
export const officeHoursByDay = (timings: readonly ParishOfficeTiming[] | undefined): ParishOfficeDay[] =>
  timings === undefined || timings.length === 0
    ? []
    : WEEK_DAYS.map((day) => {
        const periods = timings.filter((timing) => timing.dayId === day.id).map((timing) => `${formatClockTime(timing.opensAt)} - ${formatClockTime(timing.closesAt)}`)
        return { dayId: day.id, dayName: day.name, hours: periods.length > 0 ? periods.join(', ') : 'Closed' }
      })

/** The role ids of the clergy as `dbo.Role` seeds them: 6 Pastor, 11 Associate Pastor, 12 Assistant Pastor (the parish priest is a role-6 person flagged `isParishPriest`). */
export const PASTOR_ROLE_ID = 6
export const ASSOCIATE_PASTOR_ROLE_ID = 11
export const ASSISTANT_PASTOR_ROLE_ID = 12

/** The badge tone of a clergy member: the parish priest stands out, the pastors next, then the associates, the assistants plain. */
export const clergyRoleTone = (member: Pick<ParishClergyMember, 'roleId' | 'isParishPriest'>): BadgeTone => {
  if (member.isParishPriest) return 'primary'
  if (member.roleId === PASTOR_ROLE_ID) return 'success'
  return member.roleId === ASSOCIATE_PASTOR_ROLE_ID ? 'info' : 'neutral'
}

/** The address of the parish on one line (the filled parts of the two lines, the city, the state, the zip code and the country), or `-`. */
export const parishAddressLine = (parish: ParishProfile): string =>
  joinFilled([parish.addressLine1, parish.addressLine2, parish.city, parish.stateName, parish.zipCode, parish.countryName])

/** An empty edit form (shown until the profile arrives). */
export const emptyParishProfile = (): ParishProfileFormValues => ({
  name: '', patron: '', startedOn: '', establishedOn: '', addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '',
  mobile: '', landline: '', email: '', website: '', landmark: '', history: '', notes: '', vicariateId: '', pastorId: '', pastorIds: [], associatePastorIds: [], assistantPastorIds: [], logo: [], removeLogo: false,
})

/** The ids (as text) of the clergy rows of one role; the parish priest is never one of them. */
const clergyIdsOf = (clergy: Pick<ParishClergyMember, 'userId' | 'roleId' | 'isParishPriest'>[], roleId: number): string[] =>
  clergy.filter((member) => !member.isParishPriest && member.roleId === roleId).map((member) => idToText(member.userId))

/** Fills the edit form from the profile: a missing text is an empty field, the ids become text for the selects, the dates `yyyy-MM-dd`, the clergy by role. */
export const toFormValues = (parish: ParishProfile, clergy: Pick<ParishClergyMember, 'userId' | 'roleId' | 'isParishPriest'>[]): ParishProfileFormValues => ({
  name: parish.name,
  patron: parish.patron,
  startedOn: isoDatePart(parish.startedOn),
  establishedOn: isoDatePart(parish.establishedOn),
  addressLine1: parish.addressLine1,
  addressLine2: parish.addressLine2 ?? '',
  city: parish.city,
  countryId: idToText(parish.countryId),
  stateId: idToText(parish.stateId),
  zipCode: formatUsZip(parish.zipCode),
  mobile: formatUsPhone(parish.mobile),
  landline: formatUsPhone(parish.landline),
  email: parish.email,
  website: parish.website ?? '',
  landmark: parish.landmark ?? '',
  history: parish.history ?? '',
  notes: parish.notes ?? '',
  vicariateId: idToText(parish.vicariateId),
  pastorId: idToText(parish.pastorId),
  pastorIds: clergyIdsOf(clergy, PASTOR_ROLE_ID),
  associatePastorIds: clergyIdsOf(clergy, ASSOCIATE_PASTOR_ROLE_ID),
  assistantPastorIds: clergyIdsOf(clergy, ASSISTANT_PASTOR_ROLE_ID),
  logo: [],
  removeLogo: false,
})

/** The ids of a multi select as numbers (a value that is not an id is left out). */
const toIds = (values: string[]): number[] => values.flatMap((value) => toPositiveInt(value) ?? [])

/** The body of a save: the trimmed texts, the ids as numbers (a blank select is left out), the first chosen logo as a file; `removeLogo` only when no new logo is sent. */
export const toUpdateInput = (v: ParishProfileFormValues): ParishProfileUpdateInput => ({
  name: v.name.trim(),
  patron: v.patron.trim(),
  startedOn: v.startedOn,
  establishedOn: v.establishedOn,
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2),
  city: v.city.trim(),
  stateId: toPositiveInt(v.stateId),
  zipCode: v.zipCode.trim(),
  countryId: toPositiveInt(v.countryId) ?? 0,
  mobile: v.mobile.trim(),
  landline: emptyToUndefined(v.landline),
  email: v.email.trim(),
  website: emptyToUndefined(v.website),
  landmark: emptyToUndefined(v.landmark),
  history: emptyToUndefined(v.history),
  notes: emptyToUndefined(v.notes),
  vicariateId: toPositiveInt(v.vicariateId),
  pastorId: toPositiveInt(v.pastorId),
  pastorIds: toIds(v.pastorIds),
  associatePastorIds: toIds(v.associatePastorIds),
  assistantPastorIds: toIds(v.assistantPastorIds),
  logo: v.logo[0],
  removeLogo: v.removeLogo && v.logo.length === 0,
})

/** The starting state of the Pastor History grid: the newest posting first. */
export const INITIAL_PASTOR_HISTORY_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'dateFrom', desc: true }] }

/** The table state as the API's query (`GetPastorHistory`): the column id is the sort key. */
export const toPastorHistoryQuery = (state: TableState): PastorHistoryQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})
