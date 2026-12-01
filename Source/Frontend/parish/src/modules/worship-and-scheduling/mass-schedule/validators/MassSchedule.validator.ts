import { z } from 'zod'
import { idToText } from '@app/utilities/valueConvert'
import type { MassDay } from '../types/MassSchedule.types'

/** The column sizes of script 089 and the rules of `MassScheduleDTOValidator` (`MassScheduleLimits`); the API is authoritative. */
export const MASS_SCHEDULE_FIELD_LIMITS = Object.freeze({ text: 150, placeName: 50, timesMax: 20 } as const)

/** The schedule types of the API (`Parish.MassType`, the legacy ids). */
export const MASS_TYPE = Object.freeze({ daily: '1', weekly: '2', monthly: '3', feast: '4', special: '5' } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const MASS_SCHEDULE_MESSAGES = Object.freeze({
  typeRequired: 'Type Is Required.',
  daysRequired: 'Days Are Required.',
  dateRequired: 'Date Is Required.',
  descriptionRequired: 'Description Is Required.',
  descriptionTooLong: 'Description Must Be 150 Characters Or Fewer.',
  noTime: 'Add At Least One Mass Schedule Time.',
  timesTooMany: 'At Most 20 Times Can Be Added.',
  timeRequired: 'Time Is Required.',
  placeRequired: 'Place Is Required.',
  languageRequired: 'Language Is Required.',
  noteTooLong: 'Note Must Be 150 Characters Or Fewer.',
  placeNameRequired: 'Place Name Is Required.',
  placeNameTooLong: 'Place Name Must Be 50 Characters Or Fewer.',
} as const)

const text = (max: number, message: string) => z.string().trim().max(max, message)

/** The schema of one time row. */
export const massTimeRowSchema = () =>
  z.object({
    startsAt: z.string().min(1, MASS_SCHEDULE_MESSAGES.timeRequired),
    placeId: z.string().min(1, MASS_SCHEDULE_MESSAGES.placeRequired),
    placeName: z.string(),
    languageId: z.string().min(1, MASS_SCHEDULE_MESSAGES.languageRequired),
    languageName: z.string(),
    note: text(MASS_SCHEDULE_FIELD_LIMITS.text, MASS_SCHEDULE_MESSAGES.noteTooLong),
  })

const dated = (typeId: string) => typeId === MASS_TYPE.feast || typeId === MASS_TYPE.special

/** The day ids a type accepts: the weekdays for a weekly schedule, the monthly days for a monthly one, none otherwise. */
export const massDayIdsFor = (days: MassDay[], typeId: string): string[] => {
  if (typeId !== MASS_TYPE.weekly && typeId !== MASS_TYPE.monthly) return []
  const weekly = typeId === MASS_TYPE.weekly
  return days.filter((day) => day.isWeekly === weekly).map((day) => idToText(day.id))
}

/**
 * The schema of the schedule form: a preview of the API validator with the same texts (the days of the list, so a weekly or monthly schedule needs one of
 * its own days); the server also checks the places, the languages and the duplicates.
 */
export const massScheduleSchema = (days: MassDay[]) => z
  .object({
    typeId: z.string().min(1, MASS_SCHEDULE_MESSAGES.typeRequired),
    dayIds: z.array(z.string()),
    scheduleDate: z.string(),
    description: text(MASS_SCHEDULE_FIELD_LIMITS.text, MASS_SCHEDULE_MESSAGES.descriptionTooLong),
    times: z.array(massTimeRowSchema()).min(1, MASS_SCHEDULE_MESSAGES.noTime).max(MASS_SCHEDULE_FIELD_LIMITS.timesMax, MASS_SCHEDULE_MESSAGES.timesTooMany),
  })
  .superRefine((v, ctx) => {
    const allowed = massDayIdsFor(days, v.typeId)
    if (allowed.length > 0 && !v.dayIds.some((id) => allowed.includes(id))) ctx.addIssue({ code: 'custom', path: ['dayIds'], message: MASS_SCHEDULE_MESSAGES.daysRequired })
    if (dated(v.typeId) && v.scheduleDate === '') ctx.addIssue({ code: 'custom', path: ['scheduleDate'], message: MASS_SCHEDULE_MESSAGES.dateRequired })
    if (dated(v.typeId) && v.description.trim() === '') ctx.addIssue({ code: 'custom', path: ['description'], message: MASS_SCHEDULE_MESSAGES.descriptionRequired })
  })

/** The schema of the place dialog. */
export const massPlaceSchema = z.object({
  name: text(MASS_SCHEDULE_FIELD_LIMITS.placeName, MASS_SCHEDULE_MESSAGES.placeNameTooLong).min(1, MASS_SCHEDULE_MESSAGES.placeNameRequired),
})