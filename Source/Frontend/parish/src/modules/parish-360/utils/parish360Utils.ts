import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import type { Parish360Access, Parish360CountDefinition, Parish360Parish, Parish360Register, Parish360Sacrament } from '../types/Parish360.types'

/** The pages the sections of the 360 View open (the menu routes of script 148). */
export const PARISH_360_PATHS = Object.freeze({
  parish: '/parish',
  ourPastors: '/our-pastors',
  cluster: '/mission-parishes',
  activities: '/activities',
} as const)

/** The counts of the glance section, in the page order, each with the page it opens. */
export const PARISH_360_COUNTS: readonly Parish360CountDefinition[] = Object.freeze([
  { id: 'Cluster', label: 'Cluster', countKey: 'missionParishes', path: '/mission-parishes' },
  { id: 'Families', label: 'Families', countKey: 'families', path: '/families' },
  { id: 'Members', label: 'Members', countKey: 'members', path: '/members' },
  { id: 'Councils', label: 'Councils', countKey: 'councils', path: '/councils' },
  { id: 'Associations', label: 'Associations', countKey: 'associations', path: '/associations' },
  { id: 'Communities', label: 'Communities', countKey: 'communities', path: '/communities' },
  { id: 'BaseCommunities', label: 'Base Communities', countKey: 'baseCommunities', path: '/base-communities' },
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

/** The registers the server allowed, in the menu order. */
export const readableRegisters = (access: Parish360Access): Parish360Register[] =>
  PARISH_360_REGISTERS.filter((register) => access[register.accessKey])

/** The recent entries of one register, in the order the server sent (latest first). */
export const entriesOfRegister = (entries: readonly Parish360Sacrament[], featureId: number): Parish360Sacrament[] =>
  entries.filter((entry) => entry.featureId === featureId)

/** The address of the parish on one line. */
export const parish360Address = (parish: Parish360Parish): string =>
  joinFilled([parish.addressLine1, parish.addressLine2, parish.city, parish.stateName, parish.zipCode, parish.countryName], ', ')

/** The facts of the profile card: the patron, the diocese, the vicariate, the dates, the phone, the e-mail and the pastor. */
export const parish360Facts = (parish: Parish360Parish) => [
  { id: 'txtParish360Patron', label: 'Patron', value: parish.patron },
  { id: 'txtParish360Diocese', label: 'Diocese', value: parish.dioceseName },
  { id: 'txtParish360Vicariate', label: 'Vicariate', value: parish.vicariateName ?? undefined },
  { id: 'txtParish360EstablishedOn', label: 'Establishment Date', value: formatDate(parish.establishedOn) },
  { id: 'txtParish360Phone', label: 'Phone', value: parish.mobile },
  { id: 'txtParish360Email', label: 'Email', value: parish.email },
  { id: 'txtParish360Pastor', label: 'Parish Pastor', value: parish.pastorName ?? undefined },
  { id: 'txtParish360PastorEmail', label: 'Pastor Email', value: parish.pastorEmail ?? undefined },
]
