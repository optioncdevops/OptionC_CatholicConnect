//#region Make Donation form

/** What Make Donation is opened for (`location.state`): an event donation or an organisation donation. */
export type DonationTarget = { eventId: number } | { organizationId: number }

/** The header of the form (`Giving/GetDonationForm`): the event, or only the organisation of an organisation donation (`eventId` 0). */
export interface DonationFormHeader {
  eventId: number
  eventName: string
  organizationId: number
  organizationName: string
  startDate: string | null
  endDate: string | null
  startTime: string | null
  endTime: string | null
  location: string
  description: string
  statusId: number | null
  hasItems: boolean
  isOrganizationDonation: boolean
}

/** One of the caller's joined groups (Pay As Group). */
export interface DonationFormGroup {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
}

/** A category of an organisation donation (the organisation's or the global one). */
export interface DonationFormCategory {
  categoryId: number
  categoryName: string
  isGlobal: boolean
}

/** The Make Donation form: the header, whether Pay is enabled (the payment gateway decides), the joined groups and the categories. */
export interface DonationForm {
  header: DonationFormHeader
  canPay: boolean
  groups: DonationFormGroup[]
  categories: DonationFormCategory[]
}

//#endregion

//#region Save

/** The donation frequencies: 1 One Time (Immediate), 2 One Time (Schedule), 3 Weekly, 4 Monthly, 5 Annually. */
export type DonationFrequency = 1 | 2 | 3 | 4 | 5

/** The body of `Giving/SaveDonation`: no donor, provider id or return address (the API takes them from the token and the database). */
export interface DonationInput {
  eventId: number | null
  organizationId: number | null
  categoryId: number | null
  donorTypeId: 1 | 2
  groupId: number | null
  amount: number
  donationFrequency: DonationFrequency
  transactionOn: string | null
  effectiveFrom: string | null
  authorizedUntil: string | null
  recurringDays: string | null
  recurringDate: number | null
  prayerIntention: string | null
}

/** The answer of a save: the donation, the schedule, the instalments and, for a one-time donation, the payment result. */
export interface DonationSaved {
  outcome: number
  donationId: number
  scheduleId: number
  instalmentCount: number
  organizationId: number
  paymentStatusId: number
  providerReference: string | null
  failedReason: string | null
  redirectUrl: string | null
}

//#endregion

//#region Form values

/** The amount buttons: $100, $200, $500 or Other (typed). */
export type AmountChoice = '100' | '200' | '500' | 'other'

/** The values of the Make Donation form (selects and dates as text, `yyyy-MM-dd`). */
export interface DonationFormValues {
  amountChoice: AmountChoice
  otherAmount: number | undefined
  frequency: string
  transactionOn: string
  effectiveFrom: string
  authorizedUntil: string
  weekDays: string[]
  dayOfMonth: string
  donorTypeId: string
  groupId: string
  categoryId: string
  hasPrayer: boolean
  prayerIntention: string
}

/** The result shown in the payment dialog after Pay: the API's message and, when it saved something, its answer. */
export interface PaymentOutcome {
  title: string
  message: string
  saved?: DonationSaved
  amount: number
}

//#endregion
