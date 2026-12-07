import type { TableState } from '@app/components/dataTable'
import { formatAmount } from '@app/utilities/format'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Option } from '@app/components/form'
import type { Sponsor, SponsorChoice, SponsorFormState, SponsorFormValues, SponsorInput, SponsorQuery, SponsorshipType } from '../types/Sponsor.types'
import { SPONSOR_CODES } from '../validators/Sponsor.validator'

/** The types of donation of the API, in the order shown. */
export const DONATION_TYPES: readonly SponsorChoice[] = [
  { value: SPONSOR_CODES.amount, label: 'Amount', id: 'rdoDonationTypeAmount' },
  { value: SPONSOR_CODES.inKind, label: 'In Kind Gifts', id: 'rdoDonationTypeInKind' },
]

/** The address of the sponsor list of an event. */
export const sponsorListPath = (eventId: number): string => `/sponsors?eventId=${String(eventId)}#sectionSponsors`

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

/** The label of a code of a fixed list (`1` of the types of sponsorship is `Title Sponsor`); `''` for an unknown code. */
const labelOf = (choices: readonly SponsorChoice[], code: number): string => choices.find((choice) => choice.value === idToText(code))?.label ?? ''

/** The label of the type of sponsorship of a sponsor: the name of its row of the Sponsorship Types list. */
export const sponsorshipLabel = (sponsor: Sponsor): string => sponsor.sponsorshipTypeName

/** The types of sponsorship of the organisation as the options of a select (the id as text); the saved type of an edit stays an option when the list does not hold it. */
export const toSponsorshipTypeOptions = (types: readonly SponsorshipType[] | undefined, sponsor?: Sponsor): Option[] => {
  const options = (types ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))
  const missing = sponsor !== undefined && !options.some((option) => option.value === idToText(sponsor.sponsorshipType))
  return missing ? [{ value: idToText(sponsor.sponsorshipType), label: sponsor.sponsorshipTypeName }, ...options] : options
}

/** The label of the type of donation of a sponsor. */
export const donationLabel = (sponsor: Sponsor): string => labelOf(DONATION_TYPES, sponsor.donationType)

/** What the sponsor gives: the amount (`1500.5`) for a donation of type Amount, the count and the item (`20 x Chairs`) for In Kind Gifts. */
export const donationText = (sponsor: Sponsor): string =>
  idToText(sponsor.donationType) === SPONSOR_CODES.amount ? (sponsor.amount === null ? '' : formatAmount(sponsor.amount)) : [idToText(sponsor.itemCount), sponsor.itemName ?? ''].filter(Boolean).join(' x ')

/** A new form: giving an amount, nothing typed and no type of sponsorship chosen yet. */
export const emptySponsor = (): SponsorFormValues => ({ name: '', sponsorshipType: '', donationType: SPONSOR_CODES.amount, itemName: '' })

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
