import type { PagedResult, PageQuery } from '@app/api/unwrapEnvelope'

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

//#region Schedule edit

/** What Make Donation edits (`location.state`): a schedule (from My Giving) or a money pledge (from My Commitments). */
export type ScheduleKey = { scheduleId: number } | { donationId: number }

/** The values of a schedule or money pledge opened for edit (`Giving/GetSchedule`). */
export interface ScheduleValues {
  scheduleId: number
  donationId: number
  /** A money pledge (frequency 2): only it may become One Time (Immediate) and be paid now. */
  isMoneyPledge: boolean
  donationFrequency: DonationFrequency
  amount: number
  transactionOn: string | null
  effectiveFrom: string | null
  authorizedUntil: string | null
  recurringDays: string | null
  recurringDate: number | null
  donorTypeId: number
  groupId: number | null
  prayerIntention: string
  isStopped: boolean
}

/** Make Donation in edit mode: the form of the record's event or organisation, whether it can still be changed, and its values. */
export interface ScheduleForm extends DonationForm {
  isEditable: boolean
  schedule: ScheduleValues
}

/** The body of `Giving/UpdateSchedule` (the record travels in the query string): the values a donor types, no target or category. */
export type DonationValuesInput = Omit<DonationInput, 'eventId' | 'organizationId' | 'categoryId'>

/** The body of `Giving/StopSchedule`. */
export interface ScheduleStopInput {
  scheduleId: number
  stopOn: string
  comments: string | null
}

/** The Stop Recurring dialog: Stop On (`yyyy-MM-dd`) and the comment. */
export interface StopFormValues {
  stopOn: string
  comments: string
}

//#endregion

//#region My Giving and Failed Donations

/** A page of a list that carries the total amount of the whole filter. */
export interface GivingPage<T> extends PagedResult<T> {
  totalAmount: number
}

/** The event and organisation columns of every My Giving and Failed Donations row. */
export interface GivingEventColumns {
  eventId: number
  eventName: string
  organizationName: string
}

/** One row of My Giving, Single Transaction (`Giving/GetSingleGiving`): an online one-time donation, or an in-hand cash donation, gift line or check. */
export interface SingleGiving extends GivingEventColumns {
  /** 1 online, 2 in hand. */
  sourceId: number
  recordId: number
  lineId: number
  isOrgDonation: boolean
  categoryName: string
  groupId: number
  groupName: string
  donatedOn: string | null
  donationTypeId: number
  donationTypeName: string
  isInKind: boolean
  giftName: string
  quantity: number | null
  chequeNumber: string
  paymentStatusId: number
  statusName: string
  statusGroupId: number
  amount: number
}

/** One instalment of a schedule (`Giving/GetRecurringGiving`), funded ones included. */
export interface Instalment {
  scheduleId: number
  donationId: number
  transactionOn: string | null
  amount: number
  paymentStatusId: number
  statusName: string
  failedReason: string | null
}

/** One schedule of My Giving, Recurring Transaction, with its instalments. */
export interface RecurringGiving extends GivingEventColumns {
  scheduleId: number
  donorTypeId: number
  groupId: number
  groupName: string
  donationFrequency: number
  amount: number
  effectiveFrom: string | null
  authorizedUntil: string | null
  isStopped: boolean
  stoppedOn: string | null
  stopComment: string
  isActive: boolean
  instalmentCount: number
  paidCount: number
  nextInstalmentOn: string | null
  instalments: Instalment[]
}

/** One row of Failed Donations (`Giving/GetFailedDonations`): a rejected online donation or a rejected in-hand check. */
export interface FailedDonation extends GivingEventColumns {
  recordId: number
  categoryName: string
  referenceId: string
  chequeNumber: string
  chequeDate: string | null
  failedReason: string
  failedOn: string | null
  amount: number
}

/** The query of `Giving/GetSingleGiving`: Donor Type and the filters of the Single Transaction tab (empty = all). */
export interface SingleGivingQuery extends PageQuery {
  donorTypeId: number
  isOnline?: boolean
  donationTypeId?: number
  statusGroupId?: number
}

/** The query of `Giving/GetRecurringGiving`: Donor Type and the active or inactive list. */
export interface RecurringGivingQuery extends PageQuery {
  donorTypeId: number
  isActive: boolean
}

/** The query of `Giving/GetFailedDonations`: 1 Online Donations, 2 In-Hand Checks. */
export interface FailedDonationQuery extends PageQuery {
  listKind: number
}

/** The filters of My Giving as the selects hold them (text; empty = all). */
export interface MyGivingFilterValues {
  donorTypeId: string
  isOnline: string
  donationTypeId: string
  statusGroupId: string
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

//#region Event images

/** An image of the event of Make Donation (from `EventDonor/GetEventDetails`), read through `EventDonor/GetImage`. */
export interface DonationEventImage {
  eventImageId: number
  sortOrder: number
}

/** The part of `EventDonor/GetEventDetails` Make Donation reads: the images of the event. */
export interface DonationEventImages {
  eventId: number
  images: DonationEventImage[]
}

//#endregion

//#region Post-donation survey

/** One option of a question of the post-donation survey. */
export interface DonationSurveyOption {
  optionId: number
  questionId: number
  optionText: string
}

/** One question of the post-donation survey: 1 Textbox, 2 Single Choice, 3 Multiple Choice. */
export interface DonationSurveyQuestion {
  questionId: number
  questionText: string
  questionType: number
  isRemoved: boolean
  options: DonationSurveyOption[]
}

/** The survey an event offers the donor after a donation (`SurveyAnswer/GetForEvent`; null when none). */
export interface DonationSurvey {
  surveyId: number
  surveyTitle: string
  eventId: number
  eventName: string
  questions: DonationSurveyQuestion[]
}

/** One answered question of `SurveyAnswer/Save` (the text for a Textbox, the options for a choice). */
export interface DonationSurveyAnswer {
  questionId: number
  answerText?: string
  optionIds?: number[]
}

/** The body of `SurveyAnswer/Save`: only the answered questions. */
export interface DonationSurveyInput {
  surveyId: number
  eventId: number
  answers: DonationSurveyAnswer[]
}

/** One question of the survey dialog: the text, the chosen option of a single choice, the chosen options of a multiple choice. */
export interface DonationSurveyLine {
  questionId: number
  questionType: number
  answerText: string
  optionId: string
  optionIds: string[]
}

/** The values of the survey dialog. */
export interface DonationSurveyFormValues {
  answers: DonationSurveyLine[]
}

//#endregion

//#region Payment page return

/** The query MattMoney returns the browser with (`/payment-return`), posted unchanged to `PaymentAccount/Return` (the server checks the signature). */
export interface PaymentReturnInput {
  paymentId: number
  partnerUserId: number
  mmUserId: number
  resultCode: number
  refId: string
  totalAmount: string
  accountType: number | null
  paymentStatus: number | null
  t: number
  sig: string
}

/** The answer of `PaymentAccount/Return`: the donation (0 for an account set-up), its status after the return, and whether the account is stored. */
export interface PaymentReturnResult {
  donationId: number
  paymentStatusId: number
  hasPaymentAccount: boolean
}

//#endregion
