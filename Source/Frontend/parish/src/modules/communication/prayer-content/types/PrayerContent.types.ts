import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the three content grids: the page, the search and the sort (the API whitelists `sortBy`). */
export type PrayerContentQuery = PageQuery

/** One broadcast (`LivestreamEventResult`); `startsAt` and `endsAt` are UTC. */
export interface LivestreamEventRow {
  id: number
  title: string
  presider: string | null
  startsAt: string
  endsAt: string
  whenText: string | null
  tag: string | null
  streamUrl: string | null
  replayUrl: string | null
}

/** The JSON body of `SaveLivestreamEvent` (`id` 0 adds). */
export interface LivestreamEventInput {
  id: number
  title: string
  presider: string | null
  startsAt: string
  endsAt: string
  whenText: string | null
  tag: string | null
  streamUrl: string | null
  replayUrl: string | null
}

/** The values of the broadcast form; the dates are the local `yyyy-MM-ddTHH:mm` of the date-time picker. */
export interface LivestreamEventFormValues {
  title: string
  presider: string
  startsAt: string
  endsAt: string
  whenText: string
  tag: string
  streamUrl: string
  replayUrl: string
}

/** One video (`ParishVideoResult`): `kind` 1 is a recorded homily, 2 a faith formation video. */
export interface ParishVideoRow {
  id: number
  kind: number
  title: string
  subtitle: string | null
  category: string | null
  durationSeconds: number
  videoUrl: string | null
  publishedOn: string
  sortOrder: number
}

/** The JSON body of `SaveParishVideo` (`id` 0 adds). */
export interface ParishVideoInput {
  id: number
  kind: number
  title: string
  subtitle: string | null
  category: string | null
  durationSeconds: number
  videoUrl: string | null
  publishedOn: string
  sortOrder: number
}

/** The values of the video form. */
export interface ParishVideoFormValues {
  kind: string
  title: string
  subtitle: string
  category: string
  minutes: string
  seconds: string
  videoUrl: string
  publishedOn: string
  sortOrder: string
}

/** One adoration hour (`AdorationHourResult`). */
export interface AdorationHourRow {
  id: number
  dayDate: string
  startHour: number
  location: string | null
  adorers: number
}

/** The JSON body of `SaveAdorationHour`: `id` 0 adds every missing hour from `startHour` to `endHour`; an id moves one hour. */
export interface AdorationHourInput {
  id: number
  date: string
  startHour: number
  endHour: number | null
  location: string | null
}

/** The values of the adoration hour form. */
export interface AdorationHourFormValues {
  date: string
  startHour: string
  endHour: string
  location: string
}

/** One parish reading of a day (`ParishDailyReadingResult`): `kind` 1 First Reading, 2 Responsorial Psalm, 3 Second Reading, 4 Alleluia, 5 Gospel. */
export interface DailyReadingRow {
  id: number
  readingDate: string
  kind: number
  reference: string
  summary: string | null
  text: string | null
  textNote: string | null
}

/** The JSON body of `SaveParishDailyReading` (`id` 0 adds). */
export interface DailyReadingInput {
  id: number
  readingDate: string
  kind: number
  reference: string
  summary: string | null
  text: string | null
  textNote: string | null
}

/** The values of the daily reading form. */
export interface DailyReadingFormValues {
  readingDate: string
  kind: string
  reference: string
  summary: string
  text: string
  textNote: string
}

/** One reading plan of the list (`ParishReadingPlanResult`). */
export interface ReadingPlanRow {
  id: number
  title: string
  description: string | null
  startDate: string
  endDate: string
  isActive: boolean
  itemCount: number
  /** Members who read at least one passage of the plan. */
  readerCount: number
}

/** One passage of a plan as the API returns it (`position` is the reading order). */
export interface ReadingPlanItemRow {
  position: number
  reference: string
  title: string | null
  /** Members who marked the passage as read. */
  readCount: number
}

/** One reading plan with its passages (`ParishReadingPlanDetailResult`). */
export interface ReadingPlanDetail {
  id: number
  title: string
  description: string | null
  startDate: string
  endDate: string
  isActive: boolean
  items: ReadingPlanItemRow[]
}

/** One passage of a plan save; the order of the list is the reading order. */
export interface ReadingPlanItemInput {
  reference: string
  title: string | null
}

/** The JSON body of `SaveParishReadingPlan` (`id` 0 adds). */
export interface ReadingPlanInput {
  id: number
  title: string
  description: string | null
  startDate: string
  endDate: string
  isActive: boolean
  items: ReadingPlanItemInput[]
}

/** One passage line of the plan form. */
export interface ReadingPlanItemFormValues {
  reference: string
  title: string
}

/** The values of the reading plan form. */
export interface ReadingPlanFormValues {
  title: string
  description: string
  startDate: string
  endDate: string
  isActive: boolean
  items: ReadingPlanItemFormValues[]
}

/** One novena (`ParishNovenaResult`). */
export interface NovenaRow {
  id: number
  title: string
  startDate: string
  endDate: string
  prayer: string
  note: string | null
  feastNote: string | null
  isActive: boolean
  memberCount: number
}

/** The JSON body of `SaveParishNovena` (`id` 0 adds). */
export interface NovenaInput {
  id: number
  title: string
  startDate: string
  endDate: string
  prayer: string
  note: string | null
  feastNote: string | null
  isActive: boolean
}

/** The values of the novena form. */
export interface NovenaFormValues {
  title: string
  startDate: string
  endDate: string
  prayer: string
  note: string
  feastNote: string
  isActive: boolean
}

/** One liturgical day (`LiturgicalDayResult`). */
export interface LiturgicalDayRow {
  id: number
  dayDate: string
  title: string
  shortName: string | null
  season: string | null
  colour: string | null
  quote: string | null
  quoteSource: string | null
  details: string | null
}

/** The JSON body of `SaveLiturgicalDay` (`id` 0 adds). */
export interface LiturgicalDayInput {
  id: number
  dayDate: string
  title: string
  shortName: string | null
  season: string | null
  colour: string | null
  quote: string | null
  quoteSource: string | null
  details: string | null
}

/** The values of the liturgical day form. */
export interface LiturgicalDayFormValues {
  dayDate: string
  title: string
  shortName: string
  season: string
  colour: string
  quote: string
  quoteSource: string
  details: string
}

/** One resource (`CatholicResourceResult`): `kind` 1 is a link, 2 a parish item. */
export interface ResourceRow {
  id: number
  kind: number
  title: string
  description: string | null
  url: string | null
  sortOrder: number
  /** True when a file was uploaded for the resource; `fileName` is its original name. */
  hasFile: boolean
  fileName: string
  /** A church-wide link shared by every parish: listed here, but only the diocese can change it. */
  isChurchWide: boolean
}

/** The JSON body of `SaveCatholicResource` (`id` 0 adds). */
export interface ResourceInput {
  id: number
  kind: number
  title: string
  description: string | null
  url: string | null
  sortOrder: number
}

/** The values of the resource form. */
export interface ResourceFormValues {
  kind: string
  title: string
  description: string
  url: string
  sortOrder: string
}

/** One rosary gathering of the parish (`ParishRosaryGatheringResult`). */
export interface RosaryGatheringRow {
  id: number
  title: string
  whenText: string | null
  tag: string | null
  sortOrder: number
}

/** The JSON body of `SaveParishRosaryGathering` (`id` 0 adds). */
export interface RosaryGatheringInput {
  id: number
  title: string
  whenText: string | null
  tag: string | null
  sortOrder: number
}

/** The values of the rosary gathering form. */
export interface RosaryGatheringFormValues {
  title: string
  whenText: string
  tag: string
  sortOrder: string
}

/** One person of a people list (`ContentPersonResult`): a novena member or an adorer; `reminderTime` is `HH:mm`, empty when none. */
export interface ContentPersonRow {
  name: string
  joinedAt: string
  reminderTime: string | null
}

/** The query of a people list: the novena or the adoration hour, the page, the search and the sort (`name` or `joinedAt`). */
export interface ContentPeopleQuery extends PrayerContentQuery {
  id: number
}
