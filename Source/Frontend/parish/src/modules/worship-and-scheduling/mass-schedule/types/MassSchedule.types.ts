/** The parish or one of its mission parishes with its schedule count (`MassChurchResult`); the Parish app shows only the parish's own row (`isMissionParish` false). */
export interface MassChurch {
  id: number
  name: string
  city: string | null
  isMissionParish: boolean
  scheduleCount: number
}

/** One row of a church's schedule: one time of one schedule (`MassScheduleRowResult`); the time is `HH:mm:ss`. */
export interface MassScheduleRow {
  scheduleId: number
  typeId: number
  typeName: string
  days: string | null
  scheduleDate: string | null
  description: string | null
  rowNo: number
  startsAt: string
  placeName: string
  languageName: string
  note: string | null
}

/** One time of a schedule of the form (`MassScheduleTimeResult`). */
export interface MassScheduleTime {
  rowNo: number
  startsAt: string
  placeId: number
  placeName: string
  languageId: number
  languageName: string
  note: string | null
}

/** One schedule of the form (`MassScheduleResult`). */
export interface MassSchedule {
  id: number
  churchId: number
  churchName: string
  typeId: number
  typeName: string
  scheduleDate: string | null
  description: string | null
  dayIds: number[]
  times: MassScheduleTime[]
}

/** An id and a name of a lookup list. */
export interface MassLookup {
  id: number
  name: string
}

/** One day of the form (`MassDayResult`): a weekday or a monthly day. */
export interface MassDay extends MassLookup {
  isWeekly: boolean
}

/** The lists of the form (`MassScheduleOptionsResult`). */
export interface MassScheduleOptions {
  types: MassLookup[]
  days: MassDay[]
  places: MassLookup[]
  languages: MassLookup[]
}

/** One place with its usage (`MassPlaceResult`). */
export interface MassPlace extends MassLookup {
  inUse: boolean
}

/** What the schedule screens received in `location.state`: the church and, for an edit, the schedule. */
export interface MassScheduleRouteState {
  churchId: number
  id?: number
}

/** One time row of the form: the time as `HH:mm`, the place and language as id texts with their names. */
export interface MassTimeFormRow {
  startsAt: string
  placeId: string
  placeName: string
  languageId: string
  languageName: string
  note: string
}

/** The values of the schedule form. */
export interface MassScheduleFormValues {
  typeId: string
  dayIds: string[]
  scheduleDate: string
  description: string
  times: MassTimeFormRow[]
}

/** One time of a save (`MassScheduleTimeDTO`); the time is `HH:mm:00`. */
export interface MassScheduleTimeInput {
  startsAt: string
  placeId: number
  languageId: number
  note?: string
}

/** The JSON body of `SaveMassSchedule` (`MassScheduleDTO`). */
export interface MassScheduleInput {
  churchId: number
  typeId: number
  scheduleDate?: string
  description?: string
  dayIds: number[]
  times: MassScheduleTimeInput[]
}

/** The JSON body of `UpdateMassSchedule` (`MassScheduleUpdateDTO`); the church and the type are the row's. */
export interface MassScheduleUpdateInput {
  id: number
  scheduleDate?: string
  description?: string
  dayIds: number[]
  times: MassScheduleTimeInput[]
}

/** The value of the place dialog. */
export interface MassPlaceFormValues {
  name: string
}