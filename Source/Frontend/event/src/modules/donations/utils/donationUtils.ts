import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Donation, DonationEventPick, DonationEventPickQuery, DonationFormValues, DonationInput, DonationLookup, DonationQuery, Pledge } from '../types/Donation.types'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const DONATION_PICK_PAGE_SIZE = 25

/** The decimals of an amount. */
const AMOUNT_DECIMALS = 2

const amountFormat = new Intl.NumberFormat('en-US', { minimumFractionDigits: AMOUNT_DECIMALS, maximumFractionDigits: AMOUNT_DECIMALS })

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The query of the donation list from the event and the table state (sort keys `date`, `name`, `amount`; the API sorts by date, newest first, by default). */
export const toDonationQuery = (eventId: number | undefined, state: TableState): DonationQuery => ({
  eventId: eventId ?? 0,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toDonationEventPickQuery = (search: string): DonationEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: DONATION_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toDonationEventOptions = (items: readonly DonationEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The payment types of the parish as the options of the Payment Type select (the id as text). */
export const toPaymentTypeOptions = (items: readonly DonationLookup[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** An amount as the page shows it: two decimals with thousands separators and the currency code of the event (`1,250.00 USD`). */
export const amountText = (amount: number, currencyCode: string): string => `${amountFormat.format(amount)} ${currencyCode}`.trim()

/** What is still to raise towards the target: the target less the funds raised, never below zero. */
export const remainingToRaise = (targetAmount: number, fundsRaised: number): number => Math.max(0, targetAmount - fundsRaised)

/** The name of the visitor of a pledge as the list shows it: the first name, then the last name. */
export const pledgeName = (pledge: Pledge): string => `${pledge.firstName} ${pledge.lastName}`.trim()

/** A new donation form: nothing typed. */
export const emptyDonation = (): DonationFormValues => ({ name: '', paymentTypeId: '', donationDate: '' })

/** Fills the edit form from the API donation. */
export const toDonationFormValues = (donation: Donation): DonationFormValues => ({
  name: donation.name,
  paymentTypeId: idToText(donation.paymentTypeId),
  amount: donation.amount,
  donationDate: isoDatePart(donation.donationDate),
})

/** The body of an add or an update of a donation. */
export const toDonationInput = (values: DonationFormValues): DonationInput => ({
  name: values.name.trim(),
  paymentTypeId: toPositiveInt(values.paymentTypeId) ?? 0,
  amount: values.amount ?? 0,
  donationDate: values.donationDate,
})
