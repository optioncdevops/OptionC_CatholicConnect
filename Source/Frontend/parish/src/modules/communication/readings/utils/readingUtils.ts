import { todayIsoDate } from '@app/utilities/dateFormat'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { GospelVerse, MassReading, ReadingPlan, TodayReadings } from '../types/Reading.types'

/** The reading kinds of the API (`ReadingKind`). */
export const READING_KIND = Object.freeze({ firstReading: 1, psalm: 2, secondReading: 3, alleluia: 4, gospel: 5 } as const)

const KIND_LABELS: Readonly<Record<number, string>> = Object.freeze({ 1: 'First Reading', 2: 'Responsorial Psalm', 3: 'Second Reading', 4: 'Alleluia', 5: 'Gospel' })

/** The label of a reading kind. */
export const readingKindLabel = (kind: number): string => KIND_LABELS[kind] ?? ''

/** Shown when the API has no readings for the shown day: it names today only when the shown day is today. */
export const readingEmptyText = (isoDate: string): string => (isoDate === todayIsoDate() ? 'No readings are loaded for today.' : 'No readings are loaded for this day.')

/** How long one reading plan stays on the card before the next one turns up (milliseconds); the card waits while the pointer or focus is on it. */
export const READING_PLAN_ROTATE_MS = 5000

/** Shown when there is no active reading plan. */
export const READING_NO_PLAN_TEXT = 'There is no reading plan right now.'

/** The text sizes of the Gospel (shared `Text` sizes), smallest first; the member steps through them with A- and A+. */
export const GOSPEL_TEXT_SIZES = Object.freeze(['sm', 'md', 'lg', 'xl'] as const)
export type GospelTextSize = (typeof GOSPEL_TEXT_SIZES)[number]
/** The step the Gospel starts at (`md`). */
export const GOSPEL_TEXT_DEFAULT_STEP = 1

/** The seconds of the Lectio Divina timer. */
export const LECTIO_TIMER_SECONDS = 300

/** One of the four steps of Lectio Divina. */
export interface LectioStep {
  number: number
  title: string
  text: string
}

/** The four steps of Lectio Divina, as the demo writes them. */
export const LECTIO_STEPS: readonly LectioStep[] = Object.freeze([
  { number: 1, title: 'Read (Lectio)', text: 'Read the Gospel slowly, twice. Notice a word or phrase that stays with you.' },
  { number: 2, title: 'Reflect (Meditatio)', text: 'Why does this word catch your heart today? What stays with you?' },
  { number: 3, title: 'Respond (Oratio)', text: 'Speak to God simply, as to a friend. Offer Him what you noticed.' },
  { number: 4, title: 'Rest (Contemplatio)', text: 'Sit quietly in God\u2019s presence for a few minutes. No words needed.' },
])

/** The route of the full readings page (F-22: two segments, the day travels in the router state). */
export const DAILY_READINGS_PATH = '/bible-readings'

/** How many lines of the first reading the card on the Bible Readings tab shows before Read More. */
export const READING_PREVIEW_LINES = 4

/** The lines of a reading text (one verse per line), without blank lines. */
export const readingTextLines = (text: string): string[] => text.split('\n').map((line) => line.trim()).filter((line) => line !== '')

/** The readings of a day in Mass order. */
export const orderedReadings = (day: TodayReadings): MassReading[] => [...day.readings].sort((a, b) => a.kind - b.kind)

/** The reading the card previews: the first reading, else the first reading of the day that has any. */
export const previewReading = (day: TodayReadings): MassReading | undefined => {
  const ordered = orderedReadings(day)
  return ordered.find((reading) => reading.kind === READING_KIND.firstReading) ?? ordered[0]
}

/** The day the full readings page shows, read from the router state: a `yyyy-MM-dd` text, or empty (today) when the state holds none. */
export const readingDateFromState = (state: unknown): string => {
  if (typeof state !== 'object' || state === null || !('date' in state)) return ''
  const { date } = state
  return typeof date === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(date) ? date : ''
}

/** The Gospel of the day (kind 5), when the API sent it. */
export const findGospel = (today: TodayReadings | undefined): MassReading | undefined =>
  today?.readings.find((reading) => reading.kind === READING_KIND.gospel)

/** `mm:ss` of a number of seconds (`05:00`, `00:07`). */
export const formatCountdown = (seconds: number): string => {
  const safe = Math.max(Math.floor(seconds), 0)
  return `${intToText(Math.floor(safe / 60)).padStart(2, '0')}:${intToText(safe % 60).padStart(2, '0')}`
}

/** The plans of the answer as a list: an API that still answers one plan (id 0 = none) is read as a list of one or none, so the card never fails on an older API. */
export const toPlanList = (data: ReadingPlan[] | ReadingPlan | null | undefined): ReadingPlan[] => {
  if (Array.isArray(data)) return data
  return data && data.id > 0 ? [data] : []
}

/** `Reference \u00b7 Title` of a plan passage. */
export const planItemLabel = (reference: string, title: string): string => (title === '' ? reference : `${reference} \u00b7 ${title}`)

/**
 * The verses of a Gospel text written as `26 And in the sixth month ... 27 To a virgin ...`: the text must start with a verse number and each next verse
 * is the previous number plus one, so a number inside a sentence is never taken for a verse. An empty list when the text has no verse numbers.
 */
export const parseGospelVerses = (text: string): GospelVerse[] => {
  const body = text.trim()
  const first = /^(\d{1,3}) /.exec(body)
  const start = toPositiveInt(first?.[1])
  if (!first || start === undefined) return []
  const verses: GospelVerse[] = []
  let number = start
  let from = first[0].length
  for (;;) {
    const next = ` ${intToText(number + 1)} `
    const at = body.indexOf(next, from)
    verses.push({ number, text: body.slice(from, at < 0 ? undefined : at).trim() })
    if (at < 0) break
    from = at + next.length
    number += 1
  }
  return verses
}

/** The readings of a day as plain text for the Copy button: the day, then each reading with its label, reference, psalm response and lines. */
export const readingsAsText = (day: TodayReadings): string => {
  const blocks = orderedReadings(day).map((reading) => {
    const head = [readingKindLabel(reading.kind), reading.reference].filter((part) => part !== '').join(' · ')
    const response = reading.kind === READING_KIND.psalm && reading.summary !== '' ? [`R. ${reading.summary}`] : []
    const body = reading.text === '' ? (reading.kind === READING_KIND.psalm ? [] : [reading.summary]) : readingTextLines(reading.text)
    return [head, ...response, ...body].filter((part) => part !== '').join('\n')
  })
  return [day.title, ...blocks].filter((part) => part !== '').join('\n\n')
}

/** The anchor id of a reading section on the full page (the rail links to it). */
export const readingAnchorId = (kind: number): string => `reading-section-${intToText(kind)}`

/** How the reader lays a reading out: readings as prose, the psalm as stanzas with its refrain, the acclamation as a centred band, the Gospel emphasised. */
export const readingSectionKind = (kind: number): 'prose' | 'psalm' | 'acclamation' | 'gospel' => {
  if (kind === READING_KIND.psalm) return 'psalm'
  if (kind === READING_KIND.alleluia) return 'acclamation'
  if (kind === READING_KIND.gospel) return 'gospel'
  return 'prose'
}
