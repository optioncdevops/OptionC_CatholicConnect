import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { formatAmount } from '@app/utilities/format'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Sponsor, SponsorChoice, SponsorEventPick, SponsorEventPickQuery, SponsorFormState, SponsorFormValues, SponsorInput, SponsorQuery } from '../types/Sponsor.types'
import { SPONSOR_CODES } from '../validators/Sponsor.validator'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const SPONSOR_PICK_PAGE_SIZE = 25

/** The types of sponsorship of the API, in the order shown. */
export const SPONSORSHIP_TYPES: readonly SponsorChoice[] = [
  { value: SPONSOR_CODES.titleSponsor, label: 'Title Sponsor', id: 'ddlSponsorshipTypeTitle' },
  { value: SPONSOR_CODES.associateSponsor, label: 'Associate Sponsor', id: 'ddlSponsorshipTypeAssociate' },
]

/** The types of donation of the API, in the order shown. */
export const DONATION_TYPES: readonly SponsorChoice[] = [
  { value: SPONSOR_CODES.amount, label: 'Amount', id: 'rdoDonationTypeAmount' },
  { value: SPONSOR_CODES.inKind, label: 'In Kind Gifts', id: 'rdoDonationTypeInKind' },
]

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The address of the sponsor list of an event. */
export const sponsorListPath = (eventId: number): string => `/sponsors?eventId=${String(eventId)}`

/** The edit identity of the router state, or `undefined` when the state holds no valid event (a page opened without the list). */
export const toSponsorFormState = (state: unknown): SponsorFormState | undefined => {
  const value = state as Partial<SponsorFormState> | null | undefined
  const eventId = toPositiveInt(idToText(value?.eventId))
  if (eventId === undefined) return undefined
  return { eventId, id: toPositiveInt(idToText(value?.id)) }
}

/** The query of the sponsor list from the event and the table state (sort keys `name`, `sponsorshipType`). */
export const toSponsorQuery = (eventId: number | undefined, state: TableState): SponsorQuery => ({
  eventId: eventId ?? 0,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toSponsorEventPickQuery = (search: string): SponsorEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: SPONSOR_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toSponsorEventOptions = (items: readonly SponsorEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The label of a code of a fixed list (`1` of the types of sponsorship is `Title Sponsor`); `''` for an unknown code. */
const labelOf = (choices: readonly SponsorChoice[], code: number): string => choices.find((choice) => choice.value === idToText(code))?.label ?? ''

/** The label of the type of sponsorship of a sponsor. */
export const sponsorshipLabel = (sponsor: Sponsor): string => labelOf(SPONSORSHIP_TYPES, sponsor.sponsorshipType)

/** The label of the type of donation of a sponsor. */
export const donationLabel = (sponsor: Sponsor): string => labelOf(DONATION_TYPES, sponsor.donationType)

/** What the sponsor gives: the amount (`1500.5`) for a donation of type Amount, the count and the item (`20 x Chairs`) for In Kind Gifts. */
export const donationText = (sponsor: Sponsor, currencyCode = ''): string =>
  idToText(sponsor.donationType) === SPONSOR_CODES.amount ? (sponsor.amount === null ? '' : `${formatAmount(sponsor.amount)} ${currencyCode}`.trim()) : [idToText(sponsor.itemCount), sponsor.itemName ?? ''].filter(Boolean).join(' x ')

/** A new form: a Title Sponsor giving an amount, nothing typed. */
export const emptySponsor = (): SponsorFormValues => ({ name: '', sponsorshipType: SPONSOR_CODES.titleSponsor, donationType: SPONSOR_CODES.amount, itemName: '' })

/** Fills the edit form from the API sponsor. */
export const toFormValues = (sponsor: Sponsor): SponsorFormValues => ({
  name: sponsor.name,
  sponsorshipType: idToText(sponsor.sponsorshipType),
  donationType: idToText(sponsor.donationType),
  amount: sponsor.amount ?? undefined,
  itemName: sponsor.itemName ?? '',
  itemCount: sponsor.itemCount ?? undefined,
})

/** The body of an add or an update: the fields of the chosen type of donation only (the other ones are sent empty, the API stores them empty). */
export const toInput = (values: SponsorFormValues): SponsorInput => {
  const isAmount = values.donationType === SPONSOR_CODES.amount
  return {
    name: values.name.trim(),
    sponsorshipType: toPositiveInt(values.sponsorshipType) ?? 0,
    donationType: toPositiveInt(values.donationType) ?? 0,
    amount: isAmount ? (values.amount ?? null) : null,
    itemName: isAmount ? null : (emptyToUndefined(values.itemName) ?? null),
    itemCount: isAmount ? null : (values.itemCount ?? null),
  }
}
