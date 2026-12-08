import { addDays, differenceInCalendarDays, startOfDay } from 'date-fns'

export type LiturgicalSeasonKey = 'advent' | 'christmas' | 'ordinary' | 'lent' | 'easter'

/** The liturgical season of a day: its name and the badge tone that stands for its liturgical colour. */
export interface LiturgicalSeason {
  key: LiturgicalSeasonKey
  name: string
  tone: 'primary' | 'gold' | 'success' | 'neutral'
}

const SEASONS: Record<LiturgicalSeasonKey, LiturgicalSeason> = {
  advent: { key: 'advent', name: 'Advent', tone: 'primary' },
  christmas: { key: 'christmas', name: 'Christmas Time', tone: 'gold' },
  ordinary: { key: 'ordinary', name: 'Ordinary Time', tone: 'success' },
  lent: { key: 'lent', name: 'Lent', tone: 'primary' },
  easter: { key: 'easter', name: 'Easter Time', tone: 'gold' },
}

/** Easter Sunday of a year (Gregorian computus, Meeus / Jones / Butcher). */
const easterSunday = (year: number): Date => {
  const a = year % 19
  const b = Math.floor(year / 100)
  const c = year % 100
  const d = Math.floor(b / 4)
  const e = b % 4
  const f = Math.floor((b + 8) / 25)
  const g = Math.floor((b - f + 1) / 3)
  const h = (19 * a + b - d - g + 15) % 30
  const i = Math.floor(c / 4)
  const k = c % 4
  const l = (32 + 2 * e + 2 * i - h - k) % 7
  const m = Math.floor((a + 11 * h + 22 * l) / 451)
  const month = Math.floor((h + l - 7 * m + 114) / 31)
  const day = ((h + l - 7 * m + 114) % 31) + 1
  return new Date(year, month - 1, day)
}

/** The first Sunday of Advent of a year: the Sunday four weeks before Christmas Day. */
const adventStart = (year: number): Date => {
  const christmas = new Date(year, 11, 25)
  const sundayBefore = addDays(christmas, -(christmas.getDay() === 0 ? 7 : christmas.getDay()))
  return addDays(sundayBefore, -21)
}

/** The Baptism of the Lord (US calendar: the Sunday after Epiphany, which is the Sunday from 2 to 8 January; the Monday after when Epiphany falls on 7 or 8 January). */
const baptismOfTheLord = (year: number): Date => {
  const jan2 = new Date(year, 0, 2)
  const epiphany = addDays(jan2, (7 - jan2.getDay()) % 7)
  return epiphany.getDate() >= 7 ? addDays(epiphany, 1) : addDays(epiphany, 7)
}

/** The liturgical season of a day in the Roman Rite general calendar (the season only; feast days and local solemnities are not calculated). */
export const liturgicalSeasonOf = (day: Date): LiturgicalSeason => {
  const today = startOfDay(day)
  const year = today.getFullYear()
  if (today >= adventStart(year)) return today >= new Date(year, 11, 25) ? SEASONS.christmas : SEASONS.advent
  if (today <= baptismOfTheLord(year)) return SEASONS.christmas
  const easter = easterSunday(year)
  const sinceEaster = differenceInCalendarDays(today, easter)
  if (sinceEaster >= -46 && sinceEaster < 0) return SEASONS.lent
  if (sinceEaster >= 0 && sinceEaster <= 49) return SEASONS.easter
  return SEASONS.ordinary
}
