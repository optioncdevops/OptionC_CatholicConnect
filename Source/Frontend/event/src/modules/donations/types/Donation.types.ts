import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** One donation of an event as the list shows it (`DonationResult`). */
export interface Donation {
  id: number
  /** The name of the donor. */
  name: string
  paymentTypeId: number
  paymentTypeName: string
  amount: number
  /** The day the donation was made (`yyyy-MM-dd`, a date-time with a zero time is also read). */
  donationDate: string
  createdAt: string
}

/** The event header every Donations answer carries. */
export interface DonationHeader {
  eventName: string
  /** True when the event is Completed: every write is refused (409), the page is read only. */
  isCompleted: boolean
  /** False when the Donation module is switched off in the Event Settings of the event: every write is refused (409). */
  isModuleEnabled: boolean
  /** The currency of the event (ISO 4217). */
  currencyCode: string
  /** The current date in the event's time zone (`yyyy-MM-dd`): the latest date a donation may carry. */
  today: string
}

/** One page of the donations of an event with the header and the total (`Donation/GetDonations`). */
export interface DonationPage extends PagedResult<Donation>, DonationHeader {
  /** The donations received. */
  totalAmount: number
  /** The cash sponsorships of the event (an in-kind sponsor has no amount). */
  sponsorshipAmount: number
  /** The funds raised: the donations plus the cash sponsorships (a pledge is a promise and is not part of it). */
  fundsRaised: number
  /** The fund raising target of the event; `null` when it is not a fund raising event. */
  targetAmount: number | null
  totalPages: number
}

/** A payment type of the parish (support data node 6) for the Payment Type select. */
export interface DonationLookup {
  id: number
  name: string
}

/** The donation form (`Donation/GetDonationById`): the header, the donation (`null` for the blank form) and the payment types. */
export interface DonationForm extends DonationHeader {
  donation: Donation | null
  paymentTypes: DonationLookup[]
}

/** The query of the donation list: the event and the page, sort (`date`, `name`, `amount`) and search (start of the donor name). */
export interface DonationQuery extends PageQuery {
  eventId: number
}

/** A pledge a visitor made on the public event page (`Donation/GetPledges`): a promise of money, not money received. */
export interface Pledge {
  id: number
  firstName: string
  lastName: string
  email: string
  amount: number
  message: string | null
  createdAt: string
}

/** One page of the pledges of an event with the header and the pledged total (a promise: it is not part of the donations total). */
export interface PledgePage extends PagedResult<Pledge> {
  eventName: string
  isCompleted: boolean
  isModuleEnabled: boolean
  currencyCode: string
  totalAmount: number
  totalPages: number
}

/** The body of `Donation/SaveDonation` and `Donation/UpdateDonation`; the event and the donation id travel in the query string. */
export interface DonationInput {
  name: string
  paymentTypeId: number
  amount: number
  donationDate: string
}

/** The values of the donation form: the payment type is the text of the select, the amount is `undefined` while empty. */
export interface DonationFormValues {
  name: string
  paymentTypeId: string
  amount?: number
  donationDate: string
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface DonationEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface DonationEventPickQuery extends PageQuery {
  tab: 0
}
