import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** One page of the sponsors of an event with the event header the page needs (`Sponsor/GetSponsors`). */
export interface SponsorPage extends PagedResult<Sponsor> {
  eventName: string
  /** True when the event is Completed: every write is refused (409), the page is read only. */
  isCompleted: boolean
  /** False when the Sponsors module is switched off in the Event Settings of the event: every write is refused (409), the page is read only. */
  isModuleEnabled: boolean
  totalPages: number
}

/** A sponsor of an event (`Event.Sponsor`), a list row and the answer of `Sponsor/GetSponsorById`. */
export interface Sponsor {
  id: number
  /** The stored logo name (a cache key, never a URL); `null` when the sponsor has no logo. */
  logoFileName: string | null
  name: string
  /** 1 Title Sponsor, 2 Associate Sponsor. */
  sponsorshipType: number
  /** 1 Amount, 2 In Kind Gifts. */
  donationType: number
  /** The amount of a donation of type 1; `null` for type 2. */
  amount: number | null
  /** The item of a donation of type 2; `null` for type 1. */
  itemName: string | null
  itemCount: number | null
}

/** The query of the sponsor list: the event and the page, sort (`name`, `sponsorshipType`) and search (start of the name). */
export interface SponsorQuery extends PageQuery {
  eventId: number
}

/** The body of `Sponsor/SaveSponsor` and `Sponsor/UpdateSponsor`; the event and the sponsor ids travel in the query string. */
export interface SponsorInput {
  name: string
  sponsorshipType: number
  donationType: number
  amount: number | null
  itemName: string | null
  itemCount: number | null
}

/** The values of the sponsor form; the two types are the texts of the select and the radio group. */
export interface SponsorFormValues {
  name: string
  sponsorshipType: string
  donationType: string
  amount?: number
  itemName: string
  itemCount?: number
}

/** One choice of a fixed list of the API (type of sponsorship, type of donation): the value as text and its label. */
export interface SponsorChoice {
  value: string
  label: string
  id: string
}

/** The edit identity in the router state of `/add-sponsor` (the event only) and `/edit-sponsor` (the event and the sponsor). */
export interface SponsorFormState {
  eventId: number
  id?: number
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface SponsorEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface SponsorEventPickQuery extends PageQuery {
  tab: 0
}
