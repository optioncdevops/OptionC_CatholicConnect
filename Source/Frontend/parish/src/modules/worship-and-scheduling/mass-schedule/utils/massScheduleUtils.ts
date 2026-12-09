import { isoDatePart, toApiTime, toInputTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  MassChurch, MassDay, MassLookup, MassSchedule, MassScheduleFormValues, MassScheduleInput, MassScheduleRouteState, MassScheduleUpdateInput, MassTimeFormRow,
} from '../types/MassSchedule.types'
import { MASS_TYPE, massDayIdsFor } from '../validators/MassSchedule.validator'

const positive = (value: unknown): number | undefined => (typeof value === 'number' ? toPositiveInt(String(value)) : undefined)

/** The state the schedule screens received (`{ churchId, id }`), or `undefined` when it is missing or broken. */
export const massScheduleStateFrom = (state: unknown): MassScheduleRouteState | undefined => {
  if (typeof state !== 'object' || state === null || !('churchId' in state)) return undefined
  const churchId = positive(state.churchId)
  if (churchId === undefined) return undefined
  return { churchId, id: 'id' in state ? positive(state.id) : undefined }
}

/** The parish's own church: the mission parishes the API also answers are left out (owner decision: no mission parish in the Parish app). */
export const parishOwnChurches = (churches: readonly MassChurch[]): MassChurch[] => churches.filter((church) => !church.isMissionParish)

/** The options of a lookup select. */
export const lookupOptions = (items: MassLookup[]) => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The day check boxes a type offers: the weekdays for a weekly schedule, the monthly days for a monthly one, none otherwise. */
export const dayOptionsFor = (days: MassDay[], typeId: string) => {
  const allowed = massDayIdsFor(days, typeId)
  return days.filter((day) => allowed.includes(idToText(day.id))).map((day) => ({ value: idToText(day.id), label: day.name }))
}

/** Whether a type carries a date and a description (a feast celebration or a special service). */
export const isDatedType = (typeId: string): boolean => typeId === MASS_TYPE.feast || typeId === MASS_TYPE.special

/** A new form: no type, no time. */
export const emptyMassSchedule = (): MassScheduleFormValues => ({ typeId: '', dayIds: [], scheduleDate: '', description: '', times: [] })

/** A new time row. */
export const emptyMassTimeRow = (): MassTimeFormRow => ({ startsAt: '', placeId: '', placeName: '', languageId: '', languageName: '', note: '' })

/** Fills the edit form from the API row. */
export const toMassScheduleFormValues = (schedule: MassSchedule): MassScheduleFormValues => ({
  typeId: idToText(schedule.typeId),
  dayIds: schedule.dayIds.map((id) => idToText(id)),
  scheduleDate: isoDatePart(schedule.scheduleDate),
  description: schedule.description ?? '',
  times: schedule.times.map((time) => ({
    startsAt: toInputTime(time.startsAt),
    placeId: idToText(time.placeId),
    placeName: time.placeName,
    languageId: idToText(time.languageId),
    languageName: time.languageName,
    note: time.note ?? '',
  })),
})

const toTimes = (rows: MassTimeFormRow[]) =>
  rows.map((row) => ({ startsAt: toApiTime(row.startsAt), placeId: toPositiveInt(row.placeId) ?? 0, languageId: toPositiveInt(row.languageId) ?? 0, note: emptyToUndefined(row.note) }))

/** The chosen days the type accepts (a day chosen under another type is left out). */
const toDays = (days: MassDay[], v: MassScheduleFormValues) => {
  const allowed = massDayIdsFor(days, v.typeId)
  return v.dayIds.filter((id) => allowed.includes(id)).map((id) => toPositiveInt(id)).filter((id): id is number => id !== undefined)
}

/** The JSON body of an add: the church, the type, the type's date and description, the type's days and the times. */
export const toMassScheduleInput = (churchId: number, days: MassDay[], v: MassScheduleFormValues): MassScheduleInput => ({
  churchId,
  typeId: toPositiveInt(v.typeId) ?? 0,
  scheduleDate: isDatedType(v.typeId) ? v.scheduleDate : undefined,
  description: emptyToUndefined(v.description),
  dayIds: toDays(days, v),
  times: toTimes(v.times),
})

/** The JSON body of an update (the church and the type are the row's). */
export const toMassScheduleUpdateInput = (id: number, days: MassDay[], v: MassScheduleFormValues): MassScheduleUpdateInput => ({
  id,
  scheduleDate: isDatedType(v.typeId) ? v.scheduleDate : undefined,
  description: emptyToUndefined(v.description),
  dayIds: toDays(days, v),
  times: toTimes(v.times),
})