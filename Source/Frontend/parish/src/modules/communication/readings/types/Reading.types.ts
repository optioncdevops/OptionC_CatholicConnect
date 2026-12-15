/** One reading of the Mass of the day (Parish API, `Reading/GetTodayReadings`). `kind`: 1 First Reading, 2 Responsorial Psalm, 3 Second Reading, 4 Alleluia, 5 Gospel. */
export interface MassReading {
  kind: number
  reference: string
  summary: string
  /** The full text, one verse per line; empty when only the summary is loaded. */
  text: string
  /** The translation credit of the text; may be empty. */
  textNote: string
}

/** The readings of a day (`Reading/GetReadings`; today for `Reading/GetTodayReadings`) with the liturgical day, the translation and the address of the USCCB page. */
export interface TodayReadings {
  readingDate: string
  sourceUrl: string
  /** The liturgical day, for example "Friday of the Second Week of Advent"; empty when the day is not loaded. */
  title: string
  /** The translation the texts come from; empty when none. */
  translation: string
  readings: MassReading[]
}

/** The router state of the full readings page: the day to show as `yyyy-MM-dd`, or empty for today. */
export interface DailyReadingsState {
  date: string
}

/** One passage of a reading plan with the member's own tick. */
export interface ReadingPlanItem {
  position: number
  reference: string
  title: string
  isRead: boolean
}

/** One reading plan that runs today (the API returns a list of them, empty when none runs). */
export interface ReadingPlan {
  id: number
  title: string
  description: string
  readCount: number
  totalCount: number
  items: ReadingPlanItem[]
}

/** Body of `ReadingPlan/CheckPlanItem`: the plan id and the passage position to toggle. */
export interface ReadingPlanItemInput {
  id: number
  position: number
}

/** One verse of the Gospel text: its number and the words after it. */
export interface GospelVerse {
  number: number
  text: string
}
