import { formatClockTime, formatDate, isFutureIsoDate, shiftIsoDate, toInputTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import type { Novena, NovenaJoinFormValues, NovenaJoinInput, NovenaQuery } from '../types/Novena.types'

/** The status codes of the API (`NovenaStatus`). */
export const NOVENA_STATUS = Object.freeze({ upcoming: 1, inProgress: 2, completed: 3 } as const)

/** A novena of more days than this (a 25-day Advent devotion) shows a progress bar instead of one button per day until it is joined. */
export const NOVENA_STANDARD_DAYS = 9

/** The first page size of the list and how much "Show More" adds; the API maximum is 100, so the list stops at the largest multiple below it. */
export const NOVENA_PAGE_STEP = 12
export const NOVENA_PAGE_MAX = 96

/** The line under the page title of the tab, as the demo writes it. */
export const NOVENA_INTRO = 'A novena is nine days of prayer for a special intention. Join one and tick each day as you pray.'

/** Shown on a completed novena whose every day was ticked. */
export const NOVENA_ALL_DAYS_TEXT = 'Well done - all days completed.'

/** The query of the novena list. */
export const toNovenaQuery = (pageSize: number): NovenaQuery => ({ pageNumber: 1, pageSize })

/** The badge text of a novena: `Day 3 of 9` while in progress, else Upcoming or Completed. */
export const novenaStatusLabel = (novena: Novena): string => {
  if (novena.status === NOVENA_STATUS.completed) return 'Completed'
  if (novena.status === NOVENA_STATUS.inProgress && novena.dayNumber !== null) return `Day ${intToText(novena.dayNumber)} of ${intToText(novena.totalDays)}`
  if (novena.status === NOVENA_STATUS.inProgress) return 'In Progress'
  return 'Upcoming'
}

/** The badge tone of a novena status. */
export const novenaStatusTone = (status: number): 'success' | 'info' | 'neutral' =>
  status === NOVENA_STATUS.inProgress ? 'success' : status === NOVENA_STATUS.upcoming ? 'info' : 'neutral'

/** The date range of a novena. */
export const novenaDateRange = (novena: Novena): string => `${formatDate(novena.startDate)} - ${formatDate(novena.endDate)}`

/** The day numbers 1 to the total of a novena. */
export const novenaDays = (novena: Novena): number[] => Array.from({ length: Math.max(novena.totalDays, 0) }, (_, i) => i + 1)

/** True when the day of the novena is after today (the API refuses it as well). */
export const isFutureNovenaDay = (novena: Novena, day: number): boolean => isFutureIsoDate(shiftIsoDate(novena.startDate, 0, day - 1))

/** True when every day of a joined novena is ticked. */
export const allDaysChecked = (novena: Novena): boolean => novena.isJoined && novena.totalDays > 0 && novena.checkedDays.length === novena.totalDays

/** The reminder line of a joined novena; empty when none is set. */
export const reminderLine = (novena: Novena): string => {
  const time = formatClockTime(novena.reminderTime)
  return time === '' ? '' : `Reminder at ${time}`
}

/** The values of the dialog for a novena: the saved reminder and intention of a joined one, empty for a new join. */
export const toJoinFormValues = (novena: Novena): NovenaJoinFormValues => ({ reminderTime: toInputTime(novena.reminderTime), intention: novena.intention })

/** The JSON body of a join or an update; no reminder is `null`. */
export const toJoinInput = (id: number, v: NovenaJoinFormValues): NovenaJoinInput => {
  const reminder = toInputTime(v.reminderTime)
  return { id, reminderTime: reminder === '' ? null : reminder, intention: v.intention.trim() }
}
