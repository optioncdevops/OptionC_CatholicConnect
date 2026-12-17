import { formatClockTime, formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import type {
  MyParishMassTime, MyParishMinistryKind, MyParishOfficeDay, MyParishOfficeTiming, MyParishProfileParish, MyParishProfileTabKey,
} from '../types/MyParishProfile.types'

/** The tabs of the page, in order, with their ids. */
export const MY_PARISH_PROFILE_TABS: readonly { key: MyParishProfileTabKey; id: string; label: string }[] = Object.freeze([
  { key: 'information', id: 'tabParishInformation', label: 'Parish Information' },
  { key: 'clergy', id: 'tabClergy', label: 'Clergy' },
  { key: 'massSchedule', id: 'tabMassSchedule', label: 'Mass Schedule' },
  { key: 'officeTimings', id: 'tabOfficeTimings', label: 'Office Timings' },
  { key: 'ministries', id: 'tabMinistries', label: 'Ministries' },
  { key: 'staff', id: 'tabStaffDirectory', label: 'Staff Directory' },
])

/** The names of the ministry kinds. */
const MINISTRY_KINDS: readonly { value: MyParishMinistryKind; label: string }[] = Object.freeze([
  { value: 1, label: 'Association' },
  { value: 2, label: 'Council' },
  { value: 4, label: 'Community' },
])

/** The name of a ministry kind. */
export const ministryKindName = (kind: MyParishMinistryKind): string => MINISTRY_KINDS.find((item) => item.value === kind)?.label ?? '-'

/** The parish address on one line: the address lines, the city, the state with the zip code, the country. */
export const myParishAddress = (parish: MyParishProfileParish): string =>
  joinFilled([parish.addressLine1, parish.addressLine2, parish.city, joinFilled([parish.stateName, parish.zipCode], ' '), parish.countryName])

/** The parish phones on one line (the landline, then the mobile). */
export const myParishPhones = (parish: MyParishProfileParish): string => joinFilled([parish.landline, parish.mobile])

/** The week days of the office timings (`Parish.MassDay` 1 to 7, the ids of the API). */
const WEEK_DAYS: readonly { id: number; name: string }[] = Object.freeze([
  { id: 1, name: 'Monday' }, { id: 2, name: 'Tuesday' }, { id: 3, name: 'Wednesday' }, { id: 4, name: 'Thursday' },
  { id: 5, name: 'Friday' }, { id: 6, name: 'Saturday' }, { id: 7, name: 'Sunday' },
])

/** The text of a day without an opening period. */
const CLOSED = 'Closed'

/**
 * The Office Timings rows: every week day, Monday first, with its periods on one line ("09:00 - 12:30, 15:00 - 18:00") or "Closed"; no rows when the parish
 * has published no office timings at all (the tab then shows its empty state).
 */
export const officeHoursByDay = (timings: readonly MyParishOfficeTiming[]): MyParishOfficeDay[] =>
  timings.length === 0
    ? []
    : WEEK_DAYS.map((day) => {
        const periods = timings.filter((timing) => timing.dayId === day.id).map((timing) => `${formatClockTime(timing.opensAt)} - ${formatClockTime(timing.closesAt)}`)
        return { dayId: day.id, dayName: day.name, hours: periods.length > 0 ? periods.join(', ') : CLOSED }
      })

/** When a mass is said: the days of a recurring schedule, or the date of a dated one. */
export const massWhen = (row: MyParishMassTime): string => (row.scheduleDate ? formatDate(row.scheduleDate) : row.days ?? '-')
