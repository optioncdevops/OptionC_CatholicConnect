import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The liturgical day of today (`LiturgicalDayResult`): the title, the season, the colour, the quote with its source and the details line. */
export interface TodayLiturgicalDay {
  title: string
  shortName: string
  season: string
  colour: string
  quote: string
  quoteSource: string
  details: string
}

/** The novena the member is praying today (`TodayNovenaResult`). */
export interface TodayNovena {
  id: number
  title: string
  dayNumber: number
  totalDays: number
}

/** The saint of the day (`SaintOfDayResult`): the name, the title, the rank of the celebration, a short life and what the saint is patron of. */
export interface TodaySaint {
  name: string
  title: string
  rank: string
  summary: string
  patronage: string
}

/** The prayer of the day (`TodayAngelusResult`). */
export interface TodayAngelus {
  title: string
  body: string
}

/** The answer of `GetToday` (`TodayResult`); `myCandleExpiresAt` is a UTC date-time, `null` when the member has no candle burning. */
export interface TodayData {
  todayDate: string
  liturgicalDay: TodayLiturgicalDay | null
  saint: TodaySaint | null
  burningCandleCount: number
  myCandleExpiresAt: string | null
  novena: TodayNovena | null
  angelus: TodayAngelus | null
}

/** One entry of the prayer journal (`JournalEntryResult`); `entryDate` is a date, `createdAt` a UTC date-time. */
export interface JournalEntry {
  id: number
  entry: string
  entryDate: string
  createdAt: string
}

/** The query of the journal list. */
export type JournalQuery = PageQuery

/** The values of the journal form. */
export interface JournalFormValues {
  entry: string
}

/** The JSON body of `SaveJournalEntry`. */
export interface JournalEntryInput {
  entry: string
}

/** The values of the Light A Candle dialog. */
export interface CandleFormValues {
  intention: string
}

/** The JSON body of `LightCandle`. */
export interface CandleInput {
  intention: string
}
