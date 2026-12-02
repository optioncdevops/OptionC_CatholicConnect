import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { formatMoney } from '@app/utilities/money'
import { emptyToUndefined, idToText, intToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  DonationReportFilterValues, DonationReportRow, DonorReportFilter, DonorReportFilterValues, EventDonationFilter, FamilyDonationFilter, GroupReportGroup,
  IndividualDonationFilter, OrganizationDonationFilter, ReportCategory, ReportDateFilter, ReportDonor, ReportDonorType, ReportEvent, ReportGroup, ReportKind,
  ReportSortQuery, ReportState,
} from '../types/Report.types'
import { REPORT_RANGE_STEPS } from '../validators/Report.validator'

/** The single donor view the Top Donor List opens (phase 2). The report paths themselves are in `routes/index.tsx`. */
export const REPORT_PATHS = Object.freeze({
  donorDonations: '/donations/donor',
} as const)

/** 1 Cash / Online Transfers, 2 Gifts (the API's `kind`). */
export const REPORT_KIND_IDS = Object.freeze({ cash: 1, gifts: 2 } as const)

/** 1 Individual, 2 Group (the API's `donorTypeId`; the select values are their text). */
export const REPORT_DONOR_TYPE_IDS = Object.freeze({ individual: '1', group: '2' } as const)

/** 1 Online Donations, 2 Check Donations (the API's `listKind`). */
export const FAILED_REPORT_LIST_IDS = Object.freeze({ online: 1, cheque: 2 } as const)

/** 0 Active (the page default), 1 Inactive (the API's `donorStatus`; the select values are their text). */
export const DONOR_STATUS_IDS = Object.freeze({ active: '0', inactive: '1' } as const)

/** The role that gets the Admin report on `/failed-donation` (every other role keeps the donor's own page). */
export const REPORT_ROLES = Object.freeze({ admin: 2 } as const)

/** The names of the downloaded workbooks (the legacy export titles). */
export const REPORT_FILE_NAMES = Object.freeze({
  donorList: 'DonorList.xlsx',
  topDonors: 'TopDonorList.xlsx',
  eventBased: 'EventDonations.xlsx',
  organizationBased: 'OrganizationDonation.xlsx',
  family: 'FamilyDonation.xlsx',
  individual: 'IndividualDonation.xlsx',
  failed: 'FailedDonations.xlsx',
  groups: 'DonorGroups.xlsx',
} as const)

/** The tabs of the donation reports (the legacy FilterId 1 / 2). */
export type ReportKindTab = 'cash' | 'gifts'

export const REPORT_KIND_TABS: { key: ReportKindTab; id: string; label: string }[] = [
  { key: 'cash', id: 'tabCashOnlineTransfers', label: 'Cash/Online Transfers' },
  { key: 'gifts', id: 'tabGifts', label: 'Gifts' },
]

export const toReportKind = (tab: ReportKindTab): ReportKind => (tab === 'gifts' ? REPORT_KIND_IDS.gifts : REPORT_KIND_IDS.cash)

export const DONOR_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: REPORT_DONOR_TYPE_IDS.individual, label: 'Individual' },
  { value: REPORT_DONOR_TYPE_IDS.group, label: 'Group' },
])

export const DONOR_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: DONOR_STATUS_IDS.active, label: 'Active' },
  { value: DONOR_STATUS_IDS.inactive, label: 'Inactive' },
])

/** The shown event statuses of 013 (an Active event past its end date shows Completed). */
export const EVENT_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Planning' },
  { value: '2', label: 'Active' },
  { value: '3', label: 'Completed' },
  { value: '4', label: 'Suspended' },
])

//#region Queries

/** The table state as the API's paged query (`sortBy` is the column id). */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The search and sort of the table that an export keeps (no paging). */
export const toSortQuery = (state: TableState): ReportSortQuery => ({
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The date range as the API reads it (an empty date = no bound). */
export const toDateFilter = (dateFrom: string, dateTo: string): ReportDateFilter => ({ dateFrom: emptyToUndefined(dateFrom), dateTo: emptyToUndefined(dateTo) })

const RANGE_SEPARATOR = ':'

/** A range filter value (`'1:5'`). */
const toRangeValue = (from: number, to: number): string => `${String(from)}${RANGE_SEPARATOR}${String(to)}`

/** The bounds of a range filter value; both undefined for All (`''`). */
const fromRangeValue = (value: string): { from?: number; to?: number } => {
  const [from, to] = value.split(RANGE_SEPARATOR)
  return { from: toNumberOrUndefined(from), to: toNumberOrUndefined(to) }
}

//#endregion

//#region Donor List

export const defaultDonorReportValues = (today: string): DonorReportFilterValues => ({
  stateId: '', donorStatus: DONOR_STATUS_IDS.active, eventsRange: '', amountRange: '', associationYears: '', dateFrom: today, dateTo: today,
})

/** The Donor List filters as the API's query (`''` = All). */
export const toDonorReportFilter = (values: DonorReportFilterValues): DonorReportFilter => {
  const events = fromRangeValue(values.eventsRange)
  const amount = fromRangeValue(values.amountRange)
  return {
    stateId: toPositiveInt(values.stateId),
    donorStatus: toNumberOrUndefined(values.donorStatus),
    eventsFrom: events.from,
    eventsTo: events.to,
    amountFrom: amount.from,
    amountTo: amount.to,
    associationYears: toNumberOrUndefined(values.associationYears),
    ...toDateFilter(values.dateFrom, values.dateTo),
  }
}

export const stateOptions = (states: ReportState[]): Option[] => states.map((state) => ({ value: idToText(state.id), label: state.name }))

/** Donated Events Count: blocks of 5 ("1 To 5", "6 To 10", ...) up to the organisation's event count (legacy). */
export const eventsRangeOptions = (eventsCount: number): Option[] => {
  const options: Option[] = []
  for (let from = 1; from <= eventsCount; from += REPORT_RANGE_STEPS.events) {
    const to = from + REPORT_RANGE_STEPS.events - 1
    options.push({ value: toRangeValue(from, to), label: `${String(from)} To ${String(to)}` })
  }
  return options
}

/** The step of the Funds Donated range starting at `from`: 100 up to 1,000, 1,000 up to 10,000, then 10,000 (legacy). */
const amountStep = (from: number): number => {
  if (from < REPORT_RANGE_STEPS.smallAmountLimit) return REPORT_RANGE_STEPS.smallAmount
  if (from < REPORT_RANGE_STEPS.mediumAmountLimit) return REPORT_RANGE_STEPS.mediumAmount
  return REPORT_RANGE_STEPS.largeAmount
}

/** Funds Donated: the ranges up to the largest member total (legacy). */
export const amountRangeOptions = (maxAmount: number): Option[] => {
  const options: Option[] = []
  for (let from = 0; from < maxAmount; from += amountStep(from)) {
    const to = from + amountStep(from)
    options.push({ value: toRangeValue(from, to), label: `${formatMoney(from)} To ${formatMoney(to)}` })
  }
  return options
}

/** The text of a whole number of years ("Below 1 Year", "1 Year", "3 Years"). */
export const associationText = (years: number): string => {
  if (years < 1) return 'Below 1 Year'
  return years === 1 ? '1 Year' : `${String(years)} Years`
}

/** Donor's Association: Below 1 Year, then 1 to the largest whole years of membership (legacy). */
export const associationOptions = (yearCount: number): Option[] =>
  Array.from({ length: Math.max(yearCount, 0) + 1 }, (_, years) => ({ value: intToText(years), label: associationText(years) }))

/** The donor's name with the legacy " * " of an OptionC user. */
export const donorNameText = (name: string, isOptionCUser: boolean): string => (isOptionCUser ? `${name} * ` : name)

//#endregion

//#region Donation reports

export const defaultDonationValues = (today: string): DonationReportFilterValues => ({
  donorTypeId: REPORT_DONOR_TYPE_IDS.individual, eventId: '', eventStatusId: '', categoryId: '', groupId: '', donorId: '', dateFrom: today, dateTo: today,
})

const toDonorType = (text: string): ReportDonorType => (text === REPORT_DONOR_TYPE_IDS.group ? 2 : 1)

export const toEventDonationFilter = (kind: ReportKind, values: DonationReportFilterValues): EventDonationFilter => ({
  kind,
  donorTypeId: toDonorType(values.donorTypeId),
  eventId: toPositiveInt(values.eventId),
  eventStatusId: toPositiveInt(values.eventStatusId),
  ...toDateFilter(values.dateFrom, values.dateTo),
})

export const toOrganizationDonationFilter = (kind: ReportKind, values: DonationReportFilterValues): OrganizationDonationFilter => ({
  kind,
  donorTypeId: toDonorType(values.donorTypeId),
  categoryId: toPositiveInt(values.categoryId),
  ...toDateFilter(values.dateFrom, values.dateTo),
})

export const toFamilyDonationFilter = (kind: ReportKind, groupId: number, values: DonationReportFilterValues): FamilyDonationFilter => ({
  kind, groupId, ...toDateFilter(values.dateFrom, values.dateTo),
})

export const toIndividualDonationFilter = (kind: ReportKind, donorId: number, values: DonationReportFilterValues): IndividualDonationFilter => ({
  kind, donorId, ...toDateFilter(values.dateFrom, values.dateTo),
})

/** The events of the Events filter, narrowed to the chosen status (legacy: the events list followed the status). */
export const eventOptions = (events: ReportEvent[], statusText: string): Option[] => {
  const statusId = toPositiveInt(statusText)
  return events.filter((event) => statusId === undefined || event.statusId === statusId).map((event) => ({ value: idToText(event.eventId), label: event.eventName }))
}

export const categoryOptions = (categories: ReportCategory[]): Option[] =>
  categories.map((category) => ({ value: idToText(category.categoryId), label: category.categoryName }))

export const donorOptions = (donors: ReportDonor[]): Option[] =>
  donors.map((donor) => ({ value: idToText(donor.userId), label: donor.name, description: donor.email }))

export const familyGroups = (groups: ReportGroup[]): ReportGroup[] => groups.filter((group) => group.isFamilyGroup)

export const familyGroupOptions = (groups: ReportGroup[]): Option[] =>
  familyGroups(groups).map((group) => ({ value: idToText(group.groupId), label: group.groupName }))

/** `'-'` for an empty value. */
export const orDash = (value: string | number | null | undefined): string => (value === null || value === undefined || value === '' ? '-' : String(value))

/** The event of a row, or its category for an organisation donation. */
/**
 * The Payment Type of an online donation as a name: the legacy column `Donor.Donations.PaymentMethod` holds 'Credit Card', 'Credit' or '4'
 * for a card and 'eCheck' or '5' for an eCheck (phase 3 rule); '0', empty or anything else has no method recorded and shows '-'.
 */
export const paymentTypeLabel = (value: string | null | undefined): string => {
  const text = (value ?? '').trim().toLowerCase()
  if (text === '4' || text === 'credit card' || text === 'credit') return 'Credit Card'
  if (text === '5' || text === 'echeck') return 'eCheck'
  return '-'
}

export const eventOrCategory = (row: { isOrgDonation: boolean; eventName: string | null; categoryName: string | null }): string =>
  orDash(row.isOrgDonation ? row.categoryName : row.eventName)

/** Yes / No of the Is Inkind column. */
export const yesNo = (value: boolean): string => (value ? 'Yes' : 'No')

/** The row key of a donation report row: its source (1 online, 2 in hand), record and gift line. */
export const donationRowKey = (row: DonationReportRow): string => `${String(row.sourceId)}-${String(row.recordId)}-${String(row.lineId)}`

/** How a donation report groups its rows (the server sorts them by these keys). */
export type DonationGrouping = 'event' | 'category' | 'none'

/** A subtotal line shown under the last row of a group on the page: the group's total over the whole filter, not only the page. */
export interface DonationSubtotal {
  key: string
  label: string
  amount: number
}

const outerKey = (grouping: DonationGrouping, row: DonationReportRow): string =>
  grouping === 'event' ? idToText(row.eventId) : idToText(row.categoryId)

/**
 * The subtotal lines of a page of a grouped report: under the last row of each run of one group (Group mode) and of one event or category, the
 * name and the total the API sent (`groupTotal`, `eventTotal`, `categoryTotal`). Keyed by the row itself (the rows of the page).
 */
export const donationSubtotals = (rows: DonationReportRow[], grouping: DonationGrouping, isGroupMode: boolean): Map<DonationReportRow, DonationSubtotal[]> => {
  const result = new Map<DonationReportRow, DonationSubtotal[]>()
  if (grouping === 'none') return result
  rows.forEach((row, position) => {
    const next = rows.at(position + 1)
    const outerEnds = next === undefined || outerKey(grouping, next) !== outerKey(grouping, row)
    const groupEnds = next === undefined || outerEnds || next.groupId !== row.groupId
    const lines: DonationSubtotal[] = []
    if (isGroupMode && groupEnds) lines.push({ key: 'group', label: `Group Total - ${orDash(row.groupName)}`, amount: row.groupTotal ?? 0 })
    if (outerEnds) {
      lines.push(grouping === 'event'
        ? { key: 'event', label: `Event Total - ${orDash(row.eventName)}`, amount: row.eventTotal ?? 0 }
        : { key: 'category', label: `Category Total - ${orDash(row.categoryName)}`, amount: row.categoryTotal ?? 0 })
    }
    if (lines.length > 0) result.set(row, lines)
  })
  return result
}

//#endregion

//#region Donor Groups

/** The Group picker: optgroups Family Groups, then Friends Groups (legacy); the placeholder is All. */
export const groupPickerOptions = (groups: GroupReportGroup[]): Option[] => [
  ...groups.filter((group) => group.isFamilyGroup).map((group) => ({ value: idToText(group.groupId), label: group.groupName, group: 'Family Groups' })),
  ...groups.filter((group) => !group.isFamilyGroup).map((group) => ({ value: idToText(group.groupId), label: group.groupName, group: 'Friends Groups' })),
]

export const groupTypeText = (isFamilyGroup: boolean): string => (isFamilyGroup ? 'Family Groups' : 'Friends Groups')

//#endregion
