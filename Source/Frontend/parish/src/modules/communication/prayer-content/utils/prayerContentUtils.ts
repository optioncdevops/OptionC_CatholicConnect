import { ApiError } from '@app/config/httpClient'
import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import { formatDate, formatUtcDateTime, isoDatePart, localToUtcInstant, todayIsoDate, utcInstantToLocal } from '@app/utilities/dateFormat'
import { emptyToUndefined, intToText, toNumberOrUndefined } from '@app/utilities/valueConvert'
import type {
  AdorationHourFormValues, AdorationHourInput, AdorationHourRow, DailyReadingFormValues, DailyReadingInput, DailyReadingRow, LiturgicalDayFormValues, LiturgicalDayInput,
  LiturgicalDayRow, LivestreamEventFormValues, LivestreamEventInput, LivestreamEventRow, NovenaFormValues, NovenaInput, NovenaRow, ParishVideoFormValues, ParishVideoInput,
  ParishVideoRow, PrayerContentQuery, ReadingPlanDetail, ReadingPlanFormValues, ReadingPlanInput, ResourceFormValues, ResourceInput, ResourceRow,
  ContentPeopleQuery, RosaryGatheringFormValues, RosaryGatheringInput, RosaryGatheringRow,
} from '../types/PrayerContent.types'

/** The kinds of a video (`ParishVideoKind`). */
export const VIDEO_KIND = Object.freeze({ homily: 1, formation: 2 } as const)

/** The Kind select of the video form. */
export const VIDEO_KIND_OPTIONS: readonly FieldOption[] = Object.freeze([
  { value: intToText(VIDEO_KIND.homily), label: 'Recorded Homily' },
  { value: intToText(VIDEO_KIND.formation), label: 'Faith Formation Video' },
])

/** The categories a faith formation video can be placed in (the filter pills of the member page show the same list). */
export const VIDEO_CATEGORIES: readonly string[] = Object.freeze(['Sacraments', 'The Mass', 'For Kids', 'Adult Faith', 'Prayer', 'Scripture', 'Church History'])

/** The Category select of the video form: the fixed categories, plus the category a video already has when it is a different one (an older, typed value stays selectable). */
export const videoCategoryOptions = (current: string): FieldOption[] =>
  [...VIDEO_CATEGORIES, ...(current !== '' && !VIDEO_CATEGORIES.includes(current) ? [current] : [])].map((name) => ({ value: name, label: name }))

/** The sections of the Prayer Content tab. */
export type PrayerContentSection = 'readings' | 'plans' | 'days'

/** The second-level tabs of the Prayer Content tab. */
export const PRAYER_CONTENT_SECTIONS: readonly { key: PrayerContentSection; label: string }[] = Object.freeze([
  { key: 'readings', label: 'Daily Readings' },
  { key: 'plans', label: 'Reading Plans' },
  { key: 'days', label: 'Liturgical Days' },
])

/** The hours of a day, 0 to 23. */
const DAY_HOURS: readonly number[] = Object.freeze(Array.from({ length: 24 }, (_, hour) => hour))

/** The 12-hour label of an hour of the day, `9 AM`; empty outside 0 to 23. */
export const hourLabel = (hour: number): string => {
  if (!Number.isInteger(hour) || hour < 0 || hour > 23) return ''
  return `${intToText(hour % 12 === 0 ? 12 : hour % 12)} ${hour < 12 ? 'AM' : 'PM'}`
}

/** The Start Hour and End Hour selects. */
export const HOUR_OPTIONS: readonly FieldOption[] = Object.freeze(DAY_HOURS.map((hour) => ({ value: intToText(hour), label: hourLabel(hour) })))

/** The kind name of a video. */
export const videoKindLabel = (kind: number): string => (kind === VIDEO_KIND.homily ? 'Recorded Homily' : kind === VIDEO_KIND.formation ? 'Faith Formation Video' : '')

/** The length of a video as `mm:ss`; `-` when there is none. */
export const durationLabel = (seconds: number): string => {
  if (!Number.isFinite(seconds) || seconds <= 0) return '-'
  const whole = Math.floor(seconds)
  const rest = whole % 60
  return `${intToText(Math.floor(whole / 60))}:${rest < 10 ? '0' : ''}${intToText(rest)}`
}

/** A CSV of the videos (Title, Type, Published On) for the Export button; a cell that starts with = + - or @ is kept as text so a spreadsheet does not run it. */
export const parishVideosCsv = (rows: readonly ParishVideoRow[]): string => {
  const cell = (value: string): string => {
    const safe = /^[=+\-@]/.test(value) ? `'${value}` : value
    return /[",\n\r]/.test(safe) ? `"${safe.replace(/"/g, '""')}"` : safe
  }
  const lines = [['Title', 'Type', 'Published On'].join(',')]
  for (const row of rows) lines.push([row.title, videoKindLabel(row.kind), formatDate(row.publishedOn)].map(cell).join(','))
  return `${String.fromCharCode(0xfeff)}${lines.join('\r\n')}`
}
/** The query of a content grid: the table state. `sortBy` is the column id the API whitelists; no sort leaves the API default. */
export const toPrayerContentQuery = (state: TableState): PrayerContentQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

//#region Livestream events
/** A new broadcast form. */
export const emptyLivestreamEvent = (): LivestreamEventFormValues => ({ title: '', presider: '', startsAt: '', endsAt: '', whenText: '', tag: '', streamUrl: '', replayUrl: '' })

/** The API sends the UTC times without a `Z`; add it so they are read as UTC, as the list does (a text with a `Z` or an offset is kept). */
const asUtcInstant = (value: string): string => (/(Z|[+-]\d{2}:?\d{2})$/i.test(value.trim()) ? value : `${value}Z`)

/** Where a broadcast stands now: live between its start and end, upcoming before, completed after (the times are UTC). */
export type LivestreamStage = 'live' | 'upcoming' | 'completed'

/** The stage of a broadcast at `now`; a time that is not a date counts as completed. */
export const livestreamStage = (row: Pick<LivestreamEventRow, 'startsAt' | 'endsAt'>, now: Date = new Date()): LivestreamStage => {
  const start = Date.parse(asUtcInstant(row.startsAt))
  const end = Date.parse(asUtcInstant(row.endsAt))
  if (Number.isNaN(start) || Number.isNaN(end)) return 'completed'
  if (now.getTime() < start) return 'upcoming'
  return now.getTime() <= end ? 'live' : 'completed'
}

/** The local date (`12/23/2026`) and the time range (`6:00 PM – 6:05 PM`) of a broadcast, for its row. */
export const livestreamWhen = (row: Pick<LivestreamEventRow, 'startsAt' | 'endsAt'>): { date: string; time: string } => {
  const [date = '-', ...start] = formatUtcDateTime(row.startsAt).split(' ')
  return { date, time: `${start.join(' ')} – ${formatUtcDateTime(row.endsAt).split(' ').slice(1).join(' ')}` }
}
/** The broadcast form of a row; the UTC times become the local times of the pickers. */
export const toLivestreamEventFormValues = (row: LivestreamEventRow): LivestreamEventFormValues => ({
  title: row.title,
  presider: row.presider ?? '',
  startsAt: utcInstantToLocal(asUtcInstant(row.startsAt)),
  endsAt: utcInstantToLocal(asUtcInstant(row.endsAt)),
  whenText: row.whenText ?? '',
  tag: row.tag ?? '',
  streamUrl: row.streamUrl ?? '',
  replayUrl: row.replayUrl ?? '',
})

/** The JSON body of a broadcast save; the local times go as UTC. */
export const toLivestreamEventInput = (id: number, v: LivestreamEventFormValues): LivestreamEventInput => ({
  id,
  title: v.title.trim(),
  presider: emptyToUndefined(v.presider) ?? null,
  startsAt: localToUtcInstant(v.startsAt) ?? '',
  endsAt: localToUtcInstant(v.endsAt) ?? '',
  whenText: emptyToUndefined(v.whenText) ?? null,
  tag: emptyToUndefined(v.tag) ?? null,
  streamUrl: emptyToUndefined(v.streamUrl) ?? null,
  replayUrl: emptyToUndefined(v.replayUrl) ?? null,
})
//#endregion

//#region Videos
/** A new video form: a recorded homily published today. */
export const emptyParishVideo = (): ParishVideoFormValues => ({ kind: intToText(VIDEO_KIND.homily), title: '', subtitle: '', category: '', minutes: '', seconds: '', videoUrl: '', publishedOn: todayIsoDate(), sortOrder: '0' })

/** The video form of a row; the length is split into minutes and seconds. */
export const toParishVideoFormValues = (row: ParishVideoRow): ParishVideoFormValues => ({
  kind: intToText(row.kind),
  title: row.title,
  subtitle: row.subtitle ?? '',
  category: row.category ?? '',
  minutes: row.durationSeconds > 0 ? intToText(Math.floor(row.durationSeconds / 60)) : '',
  seconds: row.durationSeconds > 0 ? intToText(row.durationSeconds % 60) : '',
  videoUrl: row.videoUrl ?? '',
  publishedOn: isoDatePart(row.publishedOn),
  sortOrder: intToText(row.sortOrder),
})

/** The JSON body of a video save. */
export const toParishVideoInput = (id: number, v: ParishVideoFormValues): ParishVideoInput => ({
  id,
  kind: toNumberOrUndefined(v.kind) ?? 0,
  title: v.title.trim(),
  subtitle: emptyToUndefined(v.subtitle) ?? null,
  category: emptyToUndefined(v.category) ?? null,
  durationSeconds: (toNumberOrUndefined(v.minutes) ?? 0) * 60 + (toNumberOrUndefined(v.seconds) ?? 0),
  videoUrl: emptyToUndefined(v.videoUrl) ?? null,
  publishedOn: v.publishedOn,
  sortOrder: toNumberOrUndefined(v.sortOrder) ?? 0,
})
//#endregion

//#region Adoration hours
/** A new adoration hour form. */
export const emptyAdorationHour = (): AdorationHourFormValues => ({ date: '', startHour: '', endHour: '', location: '' })

/** The adoration hour form of a row. */
export const toAdorationHourFormValues = (row: AdorationHourRow): AdorationHourFormValues => ({
  date: isoDatePart(row.dayDate),
  startHour: intToText(row.startHour),
  endHour: '',
  location: row.location ?? '',
})

/** The JSON body of an adoration hour save; the end hour only counts for a new record. */
export const toAdorationHourInput = (id: number, v: AdorationHourFormValues): AdorationHourInput => ({
  id,
  date: v.date,
  startHour: toNumberOrUndefined(v.startHour) ?? 0,
  endHour: id === 0 ? toNumberOrUndefined(v.endHour) ?? null : null,
  location: emptyToUndefined(v.location) ?? null,
})
//#endregion

/** The note every parish-only section shows in its empty state. */
export const PARISH_ENTRIES_NOTE = "Your parish's own entries replace the church-wide ones on the matching date."

//#region Daily readings
/** The kinds of a daily reading (`ParishDailyReadingKind`). */
export const READING_KIND_OPTIONS: readonly FieldOption[] = Object.freeze([
  { value: '1', label: 'First Reading' },
  { value: '2', label: 'Responsorial Psalm' },
  { value: '3', label: 'Second Reading' },
  { value: '4', label: 'Alleluia' },
  { value: '5', label: 'Gospel' },
])

/** The kind name of a daily reading. */
export const readingKindLabel = (kind: number): string => READING_KIND_OPTIONS.find((option) => option.value === intToText(kind))?.label ?? ''

/** A new daily reading form: a first reading today. */
export const emptyDailyReading = (): DailyReadingFormValues => ({ readingDate: todayIsoDate(), kind: '1', reference: '', summary: '', text: '', textNote: '' })

/** The daily reading form of a row. */
export const toDailyReadingFormValues = (row: DailyReadingRow): DailyReadingFormValues => ({
  readingDate: isoDatePart(row.readingDate),
  kind: intToText(row.kind),
  reference: row.reference,
  summary: row.summary ?? '',
  text: row.text ?? '',
  textNote: row.textNote ?? '',
})

/** The JSON body of a daily reading save. */
export const toDailyReadingInput = (id: number, v: DailyReadingFormValues): DailyReadingInput => ({
  id,
  readingDate: v.readingDate,
  kind: toNumberOrUndefined(v.kind) ?? 0,
  reference: v.reference.trim(),
  summary: emptyToUndefined(v.summary) ?? null,
  text: emptyToUndefined(v.text) ?? null,
  textNote: emptyToUndefined(v.textNote) ?? null,
})
//#endregion

//#region Reading plans
/** A new reading plan form: active, starting today, with one empty passage. */
export const emptyReadingPlan = (): ReadingPlanFormValues => ({ title: '', description: '', startDate: todayIsoDate(), endDate: '', isActive: true, items: [{ reference: '', title: '' }] })

/** The reading plan form of a loaded plan; the passages follow their position. */
export const toReadingPlanFormValues = (plan: ReadingPlanDetail): ReadingPlanFormValues => ({
  title: plan.title,
  description: plan.description ?? '',
  startDate: isoDatePart(plan.startDate),
  endDate: isoDatePart(plan.endDate),
  isActive: plan.isActive,
  items: [...plan.items].sort((a, b) => a.position - b.position).map((item) => ({ reference: item.reference, title: item.title ?? '' })),
})

/** The JSON body of a reading plan save; the order of the passages is the reading order. */
export const toReadingPlanInput = (id: number, v: ReadingPlanFormValues): ReadingPlanInput => ({
  id,
  title: v.title.trim(),
  description: emptyToUndefined(v.description) ?? null,
  startDate: v.startDate,
  endDate: v.endDate,
  isActive: v.isActive,
  items: v.items.map((item) => ({ reference: item.reference.trim(), title: emptyToUndefined(item.title) ?? null })),
})
//#endregion

//#region Novenas
/** Where a novena stands today, by its dates. */
export type NovenaStage = 'ongoing' | 'upcoming' | 'completed'

/** The stage of a novena: upcoming before its start date, completed after its end date, ongoing in between (both days included); `today` is `yyyy-MM-dd`. */
export const novenaStage = (row: Pick<NovenaRow, 'startDate' | 'endDate'>, today: string = todayIsoDate()): NovenaStage => {
  if (isoDatePart(row.startDate) > today) return 'upcoming'
  if (isoDatePart(row.endDate) < today) return 'completed'
  return 'ongoing'
}

/** The name, badge tone and group heading of each stage. */
export const NOVENA_STAGES: readonly { key: NovenaStage; label: string; heading: string; tone: 'success' | 'info' | 'neutral' }[] = Object.freeze([
  { key: 'ongoing', label: 'Ongoing', heading: 'Ongoing Novenas', tone: 'success' },
  { key: 'upcoming', label: 'Upcoming', heading: 'Upcoming Novenas', tone: 'info' },
  { key: 'completed', label: 'Completed', heading: 'Completed Novenas', tone: 'neutral' },
])

/** The stage entry (label and badge tone) of a row by its dates; a novena or a reading plan. */
export const stageInfo = (row: Pick<NovenaRow, 'startDate' | 'endDate'>): (typeof NOVENA_STAGES)[number] => {
  const key = novenaStage(row)
  return NOVENA_STAGES.find((stage) => stage.key === key) ?? { key, label: '', heading: '', tone: 'neutral' }
}

/** A new novena form: active, starting today. */
export const emptyNovena = (): NovenaFormValues => ({ title: '', startDate: todayIsoDate(), endDate: '', prayer: '', note: '', feastNote: '', isActive: true })

/** The novena form of a row. */
export const toNovenaFormValues = (row: NovenaRow): NovenaFormValues => ({
  title: row.title,
  startDate: isoDatePart(row.startDate),
  endDate: isoDatePart(row.endDate),
  prayer: row.prayer,
  note: row.note ?? '',
  feastNote: row.feastNote ?? '',
  isActive: row.isActive,
})

/** The JSON body of a novena save. */
export const toNovenaInput = (id: number, v: NovenaFormValues): NovenaInput => ({
  id,
  title: v.title.trim(),
  startDate: v.startDate,
  endDate: v.endDate,
  prayer: v.prayer.trim(),
  note: emptyToUndefined(v.note) ?? null,
  feastNote: emptyToUndefined(v.feastNote) ?? null,
  isActive: v.isActive,
})
//#endregion

//#region Liturgical days
/** A new liturgical day form. */
export const emptyLiturgicalDay = (): LiturgicalDayFormValues => ({ dayDate: todayIsoDate(), title: '', shortName: '', season: '', colour: '', quote: '', quoteSource: '', details: '' })

/** The liturgical day form of a row. */
export const toLiturgicalDayFormValues = (row: LiturgicalDayRow): LiturgicalDayFormValues => ({
  dayDate: isoDatePart(row.dayDate),
  title: row.title,
  shortName: row.shortName ?? '',
  season: row.season ?? '',
  colour: row.colour ?? '',
  quote: row.quote ?? '',
  quoteSource: row.quoteSource ?? '',
  details: row.details ?? '',
})

/** The JSON body of a liturgical day save. */
export const toLiturgicalDayInput = (id: number, v: LiturgicalDayFormValues): LiturgicalDayInput => ({
  id,
  dayDate: v.dayDate,
  title: v.title.trim(),
  shortName: emptyToUndefined(v.shortName) ?? null,
  season: emptyToUndefined(v.season) ?? null,
  colour: emptyToUndefined(v.colour) ?? null,
  quote: emptyToUndefined(v.quote) ?? null,
  quoteSource: emptyToUndefined(v.quoteSource) ?? null,
  details: emptyToUndefined(v.details) ?? null,
})
//#endregion

//#region Resources
/** The kinds of a resource (`CatholicResourceKind`). */
export const RESOURCE_KIND_OPTIONS: readonly FieldOption[] = Object.freeze([
  { value: '1', label: 'External Link' },
  { value: '2', label: 'Parish Item' },
])

/** The kind name of a resource. */
export const resourceKindLabel = (kind: number): string => RESOURCE_KIND_OPTIONS.find((option) => option.value === intToText(kind))?.label ?? ''

/** A new resource form: a link. */
export const emptyResource = (): ResourceFormValues => ({ kind: '1', title: '', description: '', url: '', sortOrder: '0' })

/** The resource form of a row. */
export const toResourceFormValues = (row: ResourceRow): ResourceFormValues => ({
  kind: intToText(row.kind),
  title: row.title,
  description: row.description ?? '',
  url: row.url ?? '',
  sortOrder: intToText(row.sortOrder),
})

/** The JSON body of a resource save. */
export const toResourceInput = (id: number, v: ResourceFormValues): ResourceInput => ({
  id,
  kind: toNumberOrUndefined(v.kind) ?? 0,
  title: v.title.trim(),
  description: emptyToUndefined(v.description) ?? null,
  url: emptyToUndefined(v.url) ?? null,
  sortOrder: toNumberOrUndefined(v.sortOrder) ?? 0,
})
//#endregion

//#region Rosary gatherings
/** A new rosary gathering form. */
export const emptyRosaryGathering = (): RosaryGatheringFormValues => ({ title: '', whenText: '', tag: '', sortOrder: '0' })

/** The rosary gathering form of a row. */
export const toRosaryGatheringFormValues = (row: RosaryGatheringRow): RosaryGatheringFormValues => ({
  title: row.title,
  whenText: row.whenText ?? '',
  tag: row.tag ?? '',
  sortOrder: intToText(row.sortOrder),
})

/** The JSON body of a rosary gathering save; empty optional text goes as `null`. */
export const toRosaryGatheringInput = (id: number, v: RosaryGatheringFormValues): RosaryGatheringInput => ({
  id,
  title: v.title.trim(),
  whenText: emptyToUndefined(v.whenText) ?? null,
  tag: emptyToUndefined(v.tag) ?? null,
  sortOrder: toNumberOrUndefined(v.sortOrder) ?? 0,
})
//#endregion

//#region People lists
/** The query of a people list of a novena or an adoration hour: the table state with the record id. */
export const toContentPeopleQuery = (id: number, state: TableState): ContentPeopleQuery => ({ ...toPrayerContentQuery(state), id })

/** Browser/local time zone identifier for UTC display context when no parish timezone setting is configured. */
export const localTimeZoneLabel = (): string => {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone || 'Local time'
  } catch {
    return 'Local time'
  }
}

/** Semantic badge tone representing a liturgical color label. */
export const liturgicalColorTone = (colour: string | null | undefined): 'primary' | 'gold' | 'success' | 'danger' | 'neutral' => {
  const value = (colour ?? '').trim().toLowerCase()
  if (value.includes('violet') || value.includes('purple')) return 'primary'
  if (value.includes('white') || value.includes('gold')) return 'gold'
  if (value.includes('green')) return 'success'
  if (value.includes('red') || value.includes('rose')) return 'danger'
  return 'neutral'
}

/** The month (`DEC`), day (`22`) and year (`2026`) of the date tile of an adoration hour, from a `yyyy-MM-dd` text; empty parts when it is not a date. */
export const adorationDateParts = (day: string): { month: string; day: string; year: string } => {
  const [year = '', month = '', date = ''] = isoDatePart(day).split('-')
  const names = ['JAN', 'FEB', 'MAR', 'APR', 'MAY', 'JUN', 'JUL', 'AUG', 'SEP', 'OCT', 'NOV', 'DEC']
  return { month: names[Number(month) - 1] ?? '', day: date === '' ? '' : intToText(Number(date)), year }
}

/** A CSV of the adoration hours (Date, Time, Location, Adorers) for the Export button; a cell that starts with = + - or @ is kept as text so a spreadsheet does not run it. */
export const adorationHoursCsv = (rows: readonly AdorationHourRow[]): string => {
  const cell = (value: string): string => {
    const safe = /^[=+\-@]/.test(value) ? `'${value}` : value
    return /[",\n\r]/.test(safe) ? `"${safe.replace(/"/g, '""')}"` : safe
  }
  const lines = [['Date', 'Time', 'Location', 'Adorers'].join(',')]
  for (const row of rows) lines.push([formatDate(row.dayDate), hourLabel(row.startHour), row.location?.trim() || 'Parish Chapel', intToText(row.adorers)].map(cell).join(','))
  return `${String.fromCharCode(0xfeff)}${lines.join('\r\n')}`
}
/** Keeps rows on a page grouped together by date and location, then ordered by hour within each group. */
export const sortAdorationHoursGrouped = (rows: readonly AdorationHourRow[]): AdorationHourRow[] => {
  const dateOrder: string[] = []
  for (const row of rows) {
    const day = isoDatePart(row.dayDate)
    if (!dateOrder.includes(day)) dateOrder.push(day)
  }
  return [...rows].sort((a, b) => {
    const dayDiff = dateOrder.indexOf(isoDatePart(a.dayDate)) - dateOrder.indexOf(isoDatePart(b.dayDate))
    if (dayDiff !== 0) return dayDiff
    const locA = (a.location ?? '').trim().toLowerCase()
    const locB = (b.location ?? '').trim().toLowerCase()
    if (locA !== locB) return locA.localeCompare(locB)
    return a.startHour - b.startHour
  })
}

/** Keeps rows on a page grouped by reading date while ordering entries within each day in liturgical order (`1..5`). */
export const sortDailyReadingsLiturgical = (rows: readonly DailyReadingRow[]): DailyReadingRow[] => {
  const dateOrder: string[] = []
  for (const row of rows) {
    const day = isoDatePart(row.readingDate)
    if (!dateOrder.includes(day)) dateOrder.push(day)
  }
  return [...rows].sort((a, b) => {
    const dayDiff = dateOrder.indexOf(isoDatePart(a.readingDate)) - dateOrder.indexOf(isoDatePart(b.readingDate))
    return dayDiff !== 0 ? dayDiff : a.kind - b.kind
  })
}
//#endregion

//#region Access
/** True when the API refused a list because the signed-in role has no right to it (403): the page then shows the API's message only, not an empty table that says there are no records. */
export function isAccessDenied(error: unknown): boolean {
  return error instanceof ApiError && error.status === 403
}
//#endregion

/** A CSV of the rosary gatherings (Title, Schedule, Tag) for the Export button; a cell that starts with = + - or @ is kept as text so a spreadsheet does not run it. */
export const rosaryGatheringsCsv = (rows: readonly RosaryGatheringRow[]): string => {
  const cell = (value: string): string => {
    const safe = /^[=+\-@]/.test(value) ? `'${value}` : value
    return /[",\n\r]/.test(safe) ? `"${safe.replace(/"/g, '""')}"` : safe
  }
  const lines = [['Title', 'Schedule', 'Tag'].join(',')]
  for (const row of rows) lines.push([row.title, row.whenText ?? '', row.tag ?? ''].map(cell).join(','))
  return `${String.fromCharCode(0xfeff)}${lines.join('\r\n')}`
}
