import { addDays, differenceInCalendarDays, startOfDay } from 'date-fns'
import { liturgicalSeasonOf, type LiturgicalSeasonKey } from '@app/utilities/liturgicalCalendar'

/** The part of the Sacred Paschal Triduum a day belongs to, when it does (Holy Thursday counts from the evening Mass of the Lord's Supper). */
export type TriduumDay = '' | 'holyThursday' | 'goodFriday' | 'holySaturday'

/** The week of the liturgical season and the Sunday-cycle year of a day, both fixed by the Roman Rite's general norms (not read from a calendar record). */
export interface LiturgicalPeriod {
  /** `Week 2 of Advent`, or `Holy Week`; `''` where the season has no numbered week that day (Christmas Time, Ash Wednesday to the first Saturday of Lent, Pentecost Sunday). */
  weekLabel: string
  /** The number of the week of the season (1 and up), 0 where the day has no numbered week. */
  week: number
  /** `Year B`: the Lectionary Sunday cycle (A, B or C) of the liturgical year that began on the first Sunday of Advent. */
  yearLabel: string
  /** The Triduum day, `''` on any other day. */
  triduum: TriduumDay
}

/** The traditional color of each season and a short general description of it (explanatory text about the season, not daily content; the color of a day's own celebration can differ and is not known here). */
export const SEASON_NOTES: Record<LiturgicalSeasonKey, { color: string; tone: 'primary' | 'success' | 'neutral'; description: string }> = {
  advent: { color: 'Violet', tone: 'primary', description: 'A season of prayerful preparation for the coming of Christ at Christmas.' },
  christmas: { color: 'White', tone: 'neutral', description: 'The season that celebrates the birth of the Lord, through the Baptism of the Lord.' },
  ordinary: { color: 'Green', tone: 'success', description: 'The weeks that follow the life and teaching of Christ through the year.' },
  lent: { color: 'Violet', tone: 'primary', description: 'Forty days of prayer, fasting and almsgiving in preparation for Easter.' },
  easter: { color: 'White', tone: 'neutral', description: 'Fifty days that celebrate the Resurrection of the Lord, through Pentecost.' },
}

const SEASON_NAMES: Record<LiturgicalSeasonKey, string> = { advent: 'Advent', christmas: 'Christmas Time', ordinary: 'Ordinary Time', lent: 'Lent', easter: 'Easter Time' }
const CYCLES = ['A', 'B', 'C'] as const
const LAST_ORDINARY_WEEK = 34
const SEARCH_DAYS = 400

/** The first day (walking back from `day`) of the unbroken run of days that share its season; the shared rule-based season function is the only calendar logic used. */
const seasonStart = (day: Date, key: LiturgicalSeasonKey): Date => {
  let cursor = day
  for (let step = 0; step < SEARCH_DAYS && liturgicalSeasonOf(addDays(cursor, -1)).key === key; step += 1) cursor = addDays(cursor, -1)
  return cursor
}

/** The last day (walking forward from `day`) of the unbroken run of days that share its season, and the season that follows it. */
const seasonEnd = (day: Date, key: LiturgicalSeasonKey): { last: Date; next: LiturgicalSeasonKey } => {
  let cursor = day
  for (let step = 0; step < SEARCH_DAYS && liturgicalSeasonOf(addDays(cursor, 1)).key === key; step += 1) cursor = addDays(cursor, 1)
  return { last: cursor, next: liturgicalSeasonOf(addDays(cursor, 1)).key }
}

/**
 * The numbered week of the day's season: Advent, Lent (from its first Sunday) and Easter Time count from the season's Sunday; Ordinary Time counts from the Monday after the Baptism of the Lord, or
 * backwards from week 34, the week before Advent, after Pentecost. Returns 0 where the day has no numbered week.
 */
const weekOfSeason = (day: Date, key: LiturgicalSeasonKey): number => {
  if (key === 'christmas') return 0
  const start = seasonStart(day, key)
  const since = differenceInCalendarDays(day, start)
  if (key === 'advent') return Math.floor(since / 7) + 1
  if (key === 'easter') return since >= 49 ? 0 : Math.floor(since / 7) + 1
  if (key === 'lent') return since < 4 ? 0 : Math.floor((since - 4) / 7) + 1 // week 6 is Holy Week
  const { last, next } = seasonEnd(day, key)
  if (next === 'advent') return LAST_ORDINARY_WEEK - Math.floor(differenceInCalendarDays(last, day) / 7)
  return 1 + Math.floor((since + ((start.getDay() + 6) % 7) + 1) / 7)
}

/** The Triduum day: the last three days of the Lent run of the shared season function are Holy Thursday, Good Friday and Holy Saturday (Easter Sunday starts Easter Time). */
const triduumOf = (day: Date, key: LiturgicalSeasonKey): TriduumDay => {
  if (key !== 'lent') return ''
  const remaining = differenceInCalendarDays(seasonEnd(day, key).last, day)
  return remaining === 0 ? 'holySaturday' : remaining === 1 ? 'goodFriday' : remaining === 2 ? 'holyThursday' : ''
}

/** The Sunday-cycle letter of the liturgical year that began on the first Sunday of Advent of `startYear` (2025 began Year A, 2026 begins Year B). */
const cycleOf = (startYear: number): string => CYCLES[startYear % 3] ?? ''

/** The week and the year of a day. */
export const liturgicalPeriodOf = (date: Date): LiturgicalPeriod => {
  const day = startOfDay(date)
  const key = liturgicalSeasonOf(day).key
  const week = weekOfSeason(day, key)
  const startYear = key === 'advent' || (key === 'christmas' && day.getMonth() === 11) ? day.getFullYear() : day.getFullYear() - 1
  const weekLabel = key === 'lent' && week >= 6 ? 'Holy Week' : week > 0 ? `Week ${String(week)} of ${SEASON_NAMES[key]}` : ''
  return { weekLabel, week, yearLabel: `Year ${cycleOf(startYear)}`, triduum: triduumOf(day, key) }
}
