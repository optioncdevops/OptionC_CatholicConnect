/** An activity as the list receives it (`ActivitySummaryResult`): the organizer names are one text from the server. */
export interface ActivitySummary {
  id: number
  title: string
  startsAt: string
  status: number
  sponsoredBy: string | null
  expenses: number
  organizerNames: string | null
}

/** An organizer of an activity (`ActivityOrganizerResult`). */
export interface ActivityOrganizer {
  userId: number
  name: string
}

/** One activity with its owner's facts and organizers (`ActivityResult`): `status` is 1 Planned to 6 Cancelled; `ownerEstablishedOn` and `ownerIsActive` are the owner's. */
export interface Activity extends ActivitySummary {
  objective: string | null
  participantsMen: number
  participantsWomen: number
  participantsChildren: number
  resultsAchieved: string | null
  ownerName: string
  ownerEstablishedOn: string
  ownerIsActive: boolean
  organizers: ActivityOrganizer[]
}

/** A person who may organize an activity (`ActivityPersonResult`): `personGroup` names the kind of account (Pastor, Staff, ...). */
export interface ActivityPersonOption {
  id: number
  name: string
  personGroup: string
}

/** The owner of an activity as the form needs it (`ActivityOwnerResult`): its name, establishment date and whether it is active. */
export interface ActivityOwnerInfo {
  name: string
  establishedOn: string
  isActive: boolean
}

/** The lists of the activity form (`ActivityOptionsResult`): the owner (`null` when it is not found) and the people matching the typed search. */
export interface ActivityOptions {
  owner: ActivityOwnerInfo | null
  people: ActivityPersonOption[]
}

/** What the activity form sends (`ActivityBaseDTO`); the owner id (add) or the activity id (update) is added by the service. */
export interface ActivityInput {
  title: string
  startsAt: string
  status: number
  objective: string | null
  sponsoredBy: string | null
  participantsMen: number
  participantsWomen: number
  participantsChildren: number
  expenses: number
  resultsAchieved: string | null
  organizerIds: number[]
}

/** The values of the activity form: the date and the time are two inputs, the three counts and the expenses are numbers (`undefined` while empty), the organizers are the ids as text. */
export interface ActivityFormValues {
  title: string
  startDate: string
  startTime: string
  status: string
  objective: string
  sponsoredBy: string
  participantsMen?: number | undefined
  participantsWomen?: number | undefined
  participantsChildren?: number | undefined
  expenses?: number | undefined
  resultsAchieved: string
  organizerIds: string[]
}
