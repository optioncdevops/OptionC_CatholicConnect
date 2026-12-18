import { formatDate, isoDatePart, monthName } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import type { Parish360Access, Parish360CountDefinition, Parish360Parish, Parish360Register, Parish360Sacrament } from '../types/Parish360.types'

const COUNT_FORMAT = new Intl.NumberFormat('en-US')

/** A count as whole-number text with thousands separators (6,912). */
export const countText = (value: number): string => COUNT_FORMAT.format(value)

/** The pages the sections of the 360 View open (the menu routes of script 148). */
export const PARISH_360_PATHS = Object.freeze({
  parish: '/parish',
  ourPastors: '/our-pastors',
  activities: '/activities',
} as const)

/** The counts of the glance section, in the page order, each with the page it opens. */
export const PARISH_360_COUNTS: readonly Parish360CountDefinition[] = Object.freeze([
  { id: 'Families', label: 'Families', countKey: 'families', path: '/families' },
  { id: 'Members', label: 'Members', countKey: 'members', path: '/members' },
  { id: 'Councils', label: 'Councils', countKey: 'councils', path: '/councils' },
  { id: 'Associations', label: 'Associations', countKey: 'associations', path: '/associations' },
  { id: 'Communities', label: 'Communities', countKey: 'communities', path: '/communities' },
  { id: 'Programs', label: 'Programs', countKey: 'programs', path: '/programs' },
  { id: 'Institutions', label: 'Institutions', countKey: 'institutions', path: '/institutions' },
])

/** The registers of the recent sacraments section (the menu features 9 to 15), in the menu order. */
export const PARISH_360_REGISTERS: readonly Parish360Register[] = Object.freeze([
  { featureId: 9, title: 'Baptism', accessKey: 'canReadBaptisms', listPath: '/baptism', entryPath: '/edit-baptism' },
  { featureId: 10, title: 'Holy Eucharist', accessKey: 'canReadEucharists', listPath: '/eucharist', entryPath: '/edit-eucharist' },
  { featureId: 11, title: 'Confirmation', accessKey: 'canReadConfirmations', listPath: '/confirmation', entryPath: '/edit-confirmation' },
  { featureId: 12, title: 'Matrimony', accessKey: 'canReadMatrimonies', listPath: '/matrimony', entryPath: '/edit-matrimony' },
  { featureId: 14, title: 'Anointing Of The Sick', accessKey: 'canReadAnointings', listPath: '/anointing-sick', entryPath: '/edit-anointing' },
  { featureId: 15, title: 'Bereavement And Funerals', accessKey: 'canReadFunerals', listPath: '/funerals', entryPath: '/edit-funeral' },
])

/** The register of Bereavement And Funerals: a pastoral activity, not a sacrament, so the page shows it in its own card. */
export const PARISH_360_FUNERAL_FEATURE_ID = 15

/** The counts of the two large figures, in the page order. */
export const PARISH_360_KPI_IDS: readonly string[] = Object.freeze(['Families', 'Members'])

/** The counts of the Community And Organizations panel, in the page order. */
export const PARISH_360_ORGANIZATION_IDS: readonly string[] = Object.freeze(['Councils', 'Associations', 'Communities', 'Programs', 'Institutions'])

/** The registers the server allowed, in the menu order. */
export const readableRegisters = (access: Parish360Access): Parish360Register[] =>
  PARISH_360_REGISTERS.filter((register) => access[register.accessKey])

/** The sacrament registers the server allowed (everything except Bereavement And Funerals). */
export const readableSacraments = (access: Parish360Access): Parish360Register[] =>
  readableRegisters(access).filter((register) => register.featureId !== PARISH_360_FUNERAL_FEATURE_ID)

/** The recent entries of one register, in the order the server sent (latest first). */
export const entriesOfRegister = (entries: readonly Parish360Sacrament[], featureId: number): Parish360Sacrament[] =>
  entries.filter((entry) => entry.featureId === featureId)

/** The address of the parish on one line. */
export const parish360Address = (parish: Parish360Parish): string =>
  joinFilled([parish.addressLine1, parish.addressLine2, parish.city, parish.stateName, parish.zipCode, parish.countryName], ', ')

/**
 * The establishment date as the profile shows it. The data migration from the legacy system wrote 1900-01-01 into every required date it had no value for (checked: all parishes of the
 * development database carry it, and Doc/Migration/DataMigration/README.md lists it as the placeholder), so that date is shown as Not Recorded and any other date as it is. The stored value is not changed.
 */
export const establishmentDateText = (value: string | null | undefined): string => (value?.startsWith('1900-01-01') ? 'Not Recorded' : formatDate(value))

/** The facts of the profile card: the patron, the diocese, the vicariate, the dates, the phone, the e-mail and the parish priest. */
export const parish360Facts = (parish: Parish360Parish) => [
  { id: 'txtParish360Patron', label: 'Patron', value: parish.patron },
  { id: 'txtParish360Diocese', label: 'Diocese', value: parish.dioceseName },
  { id: 'txtParish360Vicariate', label: 'Deanery', value: parish.vicariateName ?? undefined },
  { id: 'txtParish360EstablishedOn', label: 'Establishment Date', value: establishmentDateText(parish.establishedOn) },
  { id: 'txtParish360Phone', label: 'Phone', value: parish.mobile },
  { id: 'txtParish360Email', label: 'Email', value: parish.email },
  { id: 'txtParish360Pastor', label: 'Parish Priest', value: parish.pastorName ?? undefined },
  { id: 'txtParish360PastorEmail', label: 'Parish Priest Email', value: parish.pastorEmail ?? undefined },
]

/** The month (three capital letters) and the day number of an activity's start for its calendar-style date tile (`DEC`, `15`); blank parts when there is no date. */
export const activityDateParts = (startsAt: string | null | undefined): { month: string; day: string } => {
  const [, month, day] = isoDatePart(startsAt).split('-').map(Number)
  return month === undefined || day === undefined ? { month: '', day: '' } : { month: monthName(month, 'short').toUpperCase(), day: String(day) }
}
