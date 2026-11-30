import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import type { BadgeTone } from '@app/components/ui'
import { ApiError } from '@app/config/httpClient'
import { toInputDate } from '@app/utilities/dateFormat'
import { idToText, intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  AmountChoice, DonationFormCategory, DonationSurvey, DonationSurveyFormValues, DonationSurveyInput, DonationSurveyQuestion, DonationFormGroup, DonationFormValues, DonationFrequency, DonationInput, DonationSaved, DonationTarget,
  DonationValuesInput, MyGivingFilterValues, PaymentReturnInput, ScheduleKey, ScheduleStopInput, ScheduleValues, SingleGiving, SingleGivingQuery, StopFormValues,
} from '../types/Giving.types'
import {
  DONATION_SURVEY_TYPES, DONATION_TYPE_IDS, FREQUENCY_IDS, GIVING_FIELD_LIMITS, ONLINE_FILTER_IDS, PAY_AS_IDS, STATUS_GROUP_IDS, allowedDonationTypes, isRecurringFrequency, isSurveyLineAnswered,
} from '../validators/Giving.validator'

/** The paths of the giving screens: Make Donation (no menu row, legacy), My Giving (whose menu right governs Make Donation) and Failed Donations. */
export const GIVING_PATHS = Object.freeze({
  donation: '/donation',
  access: '/my-giving',
  myGiving: '/my-giving',
  failed: '/failed-donation',
  subscription: '/subscription',
  pledge: '/my-commitments/pledge',
} as const)

/** The amount buttons (legacy $100 / $200 / $500 / Others). */
export const AMOUNT_OPTIONS: Option<AmountChoice>[] = [
  { value: '100', label: '$100' },
  { value: '200', label: '$200' },
  { value: '500', label: '$500' },
  { value: 'other', label: 'Other' },
]

/** The Donation Frequency options (legacy labels, "Anually" corrected). */
export const FREQUENCY_OPTIONS: readonly Option[] = Object.freeze([
  { value: FREQUENCY_IDS.oneTime, label: 'One Time (Immediate)' },
  { value: FREQUENCY_IDS.scheduled, label: 'One Time (Schedule)' },
  { value: FREQUENCY_IDS.weekly, label: 'Weekly' },
  { value: FREQUENCY_IDS.monthly, label: 'Monthly' },
  { value: FREQUENCY_IDS.annual, label: 'Annually' },
])

/** The weekdays, Monday first: the value is the position in the seven-character mask the API takes. */
export const WEEKDAY_OPTIONS: readonly Option[] = Object.freeze(
  ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'].map((label, index) => ({ value: String(index), label, id: `chk${label}` })),
)

/** Choose Date: the days 1 to 28. */
export const DAY_OF_MONTH_OPTIONS: readonly Option[] = Object.freeze(
  Array.from({ length: GIVING_FIELD_LIMITS.dayOfMonthMax }, (_, index) => ({ value: String(index + 1), label: String(index + 1) })),
)

/** The frequencies an edit may choose: One Time (Immediate) only for a money pledge (paid now), never for a recurring schedule. */
export const editFrequencyOptions = (isMoneyPledge: boolean): Option[] =>
  FREQUENCY_OPTIONS.filter((option) => isMoneyPledge || option.value !== FREQUENCY_IDS.oneTime)

/** The Pay As options: Group only when the donor has joined groups (legacy). */
export const payAsOptions = (hasGroups: boolean): Option[] => [
  { value: PAY_AS_IDS.individual, label: 'Individual' },
  ...(hasGroups ? [{ value: PAY_AS_IDS.group, label: 'Group' }] : []),
]

/** The groups under "Family Groups" and "Friends Groups", each in the API's order. */
export const groupOptions = (groups: readonly DonationFormGroup[]): Option[] => [
  ...groups.filter((group) => group.isFamilyGroup).map((group) => ({ value: idToText(group.groupId), label: group.groupName, group: 'Family Groups' })),
  ...groups.filter((group) => !group.isFamilyGroup).map((group) => ({ value: idToText(group.groupId), label: group.groupName, group: 'Friends Groups' })),
]

/** The categories of an organisation donation, in the API's order (by name). */
export const categoryOptions = (categories: readonly DonationFormCategory[]): Option[] =>
  categories.map((category) => ({ value: idToText(category.categoryId), label: category.categoryName }))

/** The target Make Donation was opened for, from `location.state` (`{ eventId }` or `{ organizationId }`); `undefined` without one. */
export const targetFromState = (state: unknown): DonationTarget | undefined => {
  if (typeof state !== 'object' || state === null) return undefined
  if ('eventId' in state && typeof state.eventId === 'number' && state.eventId > 0) return { eventId: state.eventId }
  if ('organizationId' in state && typeof state.organizationId === 'number' && state.organizationId > 0) return { organizationId: state.organizationId }
  return undefined
}

/** The record Make Donation edits, from `location.state` (`{ scheduleId }` or `{ donationId }`); `undefined` without one. */
export const scheduleKeyFromState = (state: unknown): ScheduleKey | undefined => {
  if (typeof state !== 'object' || state === null) return undefined
  if ('scheduleId' in state && typeof state.scheduleId === 'number' && state.scheduleId > 0) return { scheduleId: state.scheduleId }
  if ('donationId' in state && typeof state.donationId === 'number' && state.donationId > 0) return { donationId: state.donationId }
  return undefined
}

/** The query key part of an edited record: `schedule-12` or `pledge-345`. */
export const scheduleKeyText = (key: ScheduleKey): string => ('scheduleId' in key ? `schedule-${String(key.scheduleId)}` : `pledge-${String(key.donationId)}`)

/** The query key part of a target: `event-27` or `organization-1040`. */
export const targetKey = (target: DonationTarget): string => ('eventId' in target ? `event-${String(target.eventId)}` : `organization-${String(target.organizationId)}`)

/** An empty form: $100, One Time (Immediate), today's dates, Individual, no prayer. */
export const emptyDonationForm = (today: string): DonationFormValues => ({
  amountChoice: '100',
  otherAmount: undefined,
  frequency: FREQUENCY_IDS.oneTime,
  transactionOn: today,
  effectiveFrom: today,
  authorizedUntil: '',
  weekDays: [],
  dayOfMonth: '',
  donorTypeId: PAY_AS_IDS.individual,
  groupId: '',
  categoryId: '',
  hasPrayer: false,
  prayerIntention: '',
})

/** The amount of the form: the chosen button, or the typed Other amount (0 when empty). */
export const chosenAmount = (values: Pick<DonationFormValues, 'amountChoice' | 'otherAmount'>): number =>
  (values.amountChoice === 'other' ? values.otherAmount ?? 0 : toPositiveInt(values.amountChoice) ?? 0)

/** The seven-character weekday mask (Monday first, '1' = a chosen day) of the chosen weekday positions. */
export const toRecurringDays = (weekDays: readonly string[]): string =>
  WEEKDAY_OPTIONS.map((option) => (weekDays.includes(option.value) ? '1' : '0')).join('')

/**
 * The values a donor typed (the body of `Giving/UpdateSchedule`, and the common part of a save): the amount, Pay As, and only the fields of
 * the chosen frequency (`frequency` overrides the form's: an organisation donation is always one-time); the prayer intention only when ticked
 * and not blank.
 */
export const toDonationValues = (values: DonationFormValues, frequency: string = values.frequency): DonationValuesInput => {
  const recurring = isRecurringFrequency(frequency)
  const isGroup = values.donorTypeId === PAY_AS_IDS.group
  const prayer = values.hasPrayer ? values.prayerIntention.trim() : ''
  return {
    donorTypeId: isGroup ? 2 : 1,
    groupId: isGroup ? toPositiveInt(values.groupId) ?? null : null,
    amount: chosenAmount(values),
    donationFrequency: (toPositiveInt(frequency) ?? 1) as DonationFrequency,
    transactionOn: frequency === FREQUENCY_IDS.scheduled ? values.transactionOn : null,
    effectiveFrom: recurring ? values.effectiveFrom : null,
    authorizedUntil: recurring ? values.authorizedUntil : null,
    recurringDays: frequency === FREQUENCY_IDS.weekly ? toRecurringDays(values.weekDays) : null,
    recurringDate: recurring && frequency !== FREQUENCY_IDS.weekly ? toPositiveInt(values.dayOfMonth) ?? null : null,
    prayerIntention: prayer === '' ? null : prayer,
  }
}

/** The body of `Giving/SaveDonation`: the target and the typed values (an organisation donation is always one-time with its category). */
export const toDonationInput = (target: DonationTarget, values: DonationFormValues): DonationInput => {
  const isOrganization = 'organizationId' in target
  return {
    eventId: 'eventId' in target ? target.eventId : null,
    organizationId: isOrganization ? target.organizationId : null,
    categoryId: isOrganization ? toPositiveInt(values.categoryId) ?? null : null,
    ...toDonationValues(values, isOrganization ? FREQUENCY_IDS.oneTime : values.frequency),
  }
}

/** The amount button of a stored amount: $100, $200, $500, else Other with the amount typed. */
const amountFields = (amount: number): Pick<DonationFormValues, 'amountChoice' | 'otherAmount'> => {
  const choice = AMOUNT_OPTIONS.find((option) => option.value !== 'other' && toPositiveInt(option.value) === amount)
  return choice ? { amountChoice: choice.value, otherAmount: undefined } : { amountChoice: 'other', otherAmount: amount }
}

/** A stored date for the form, never before `today` (an edit sends dates from today: the API refuses earlier ones). */
const notBefore = (value: string | null, today: string): string => {
  const date = toInputDate(value)
  return date === '' || date < today ? today : date
}

/**
 * The form values of a schedule or money pledge opened for edit: its amount, frequency, dates (moved to today when they lie in the past), the
 * weekdays of its mask, its day of month, Pay As and its prayer intention.
 */
export const toScheduleFormValues = (schedule: ScheduleValues, today: string): DonationFormValues => ({
  ...amountFields(schedule.amount),
  frequency: String(schedule.donationFrequency),
  transactionOn: notBefore(schedule.transactionOn, today),
  effectiveFrom: notBefore(schedule.effectiveFrom, today),
  authorizedUntil: toInputDate(schedule.authorizedUntil),
  weekDays: WEEKDAY_OPTIONS.filter((_, index) => schedule.recurringDays?.charAt(index) === '1').map((option) => option.value),
  dayOfMonth: intToText(schedule.recurringDate),
  donorTypeId: schedule.donorTypeId === 2 ? PAY_AS_IDS.group : PAY_AS_IDS.individual,
  groupId: idToText(schedule.groupId),
  categoryId: '',
  hasPrayer: schedule.prayerIntention !== '',
  prayerIntention: schedule.prayerIntention,
})

/** The labels of the payment statuses (`Donor.PaymentStatus`; 7 is "Pending", legacy "On Reserve"). */
const PAYMENT_STATUS_LABELS: Readonly<Record<number, string>> = Object.freeze({
  0: 'New', 1: 'Processing', 2: 'Rejected', 3: 'Funded', 4: 'Cancelled', 5: 'Reversal', 6: 'Disputed', 7: 'Pending',
})

/** The label of a payment status code, or `-` for an unknown one. */
export const paymentStatusLabel = (statusId: number): string => PAYMENT_STATUS_LABELS[statusId] ?? '-'

/** The save answer carried by a refused save (a rejected payment answers 422 with the donation), or `undefined`. */
export const savedFromError = (error: unknown): DonationSaved | undefined => {
  if (!(error instanceof ApiError) || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  const data = error.body.resultData
  return typeof data === 'object' && data !== null && 'donationId' in data && 'paymentStatusId' in data ? (data as DonationSaved) : undefined
}

//#region My Giving and Failed Donations

/** The Donor Type options (legacy "Individual" / "Group Donors"). */
export const DONOR_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: PAY_AS_IDS.individual, label: 'Individual' },
  { value: PAY_AS_IDS.group, label: 'Group' },
])

/** Is Online Donation (legacy All / Yes / No). */
export const ONLINE_FILTER_OPTIONS: readonly Option[] = Object.freeze([
  { value: ONLINE_FILTER_IDS.yes, label: 'Yes' },
  { value: ONLINE_FILTER_IDS.no, label: 'No' },
])

/** Donation Type (legacy labels; "By cheque" written "By Check"). */
const DONATION_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: DONATION_TYPE_IDS.cash, label: 'By Cash' },
  { value: DONATION_TYPE_IDS.gift, label: 'By Gift' },
  { value: DONATION_TYPE_IDS.cheque, label: 'By Check' },
  { value: DONATION_TYPE_IDS.creditCard, label: 'By CC' },
  { value: DONATION_TYPE_IDS.eCheck, label: 'By eCheck' },
])

/** The Donation Type options an Is Online Donation choice allows. */
export const donationTypeOptions = (isOnline: string): Option[] => {
  const allowed = allowedDonationTypes(isOnline)
  return DONATION_TYPE_OPTIONS.filter((option) => allowed.includes(option.value))
}

/** Payment Status (legacy Processing / Funded / Cancelled). */
export const STATUS_GROUP_OPTIONS: readonly Option[] = Object.freeze([
  { value: STATUS_GROUP_IDS.processing, label: 'Processing' },
  { value: STATUS_GROUP_IDS.funded, label: 'Funded' },
  { value: STATUS_GROUP_IDS.cancelled, label: 'Cancelled' },
])

/** The filters My Giving opens with: individual donations, everything else open. */
export const DEFAULT_MY_GIVING_FILTER: MyGivingFilterValues = Object.freeze({ donorTypeId: PAY_AS_IDS.individual, isOnline: '', donationTypeId: '', statusGroupId: '' })

/** The paging, sort and search of a table as the API takes them (page numbers from 1; no search when blank). */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the Single Transaction tab: the page and the filters that are set. */
export const toSingleGivingQuery = (state: TableState, filter: MyGivingFilterValues): SingleGivingQuery => ({
  ...toPageQuery(state),
  donorTypeId: toPositiveInt(filter.donorTypeId) ?? 1,
  isOnline: filter.isOnline === '' ? undefined : filter.isOnline === ONLINE_FILTER_IDS.yes,
  donationTypeId: toPositiveInt(filter.donationTypeId),
  statusGroupId: toPositiveInt(filter.statusGroupId),
})

/** The label of a frequency code (2 to 5 for a schedule), or `-`. */
export const frequencyLabel = (frequency: number): string => FREQUENCY_OPTIONS.find((option) => option.value === String(frequency))?.label ?? '-'

/** The stable row key of a Single Transaction row (its source, record and line). */
export const singleRowKey = (row: SingleGiving): string => `${String(row.sourceId)}-${String(row.recordId)}-${String(row.lineId)}`

/** "Yes" / "No". */
export const yesNo = (value: boolean): string => (value ? 'Yes' : 'No')

/** A text or number for a cell, `-` when empty. */
export const orDash = (value: string | number | null | undefined): string => (value === null || value === undefined || value === '' ? '-' : String(value))

/** The event of a row, or "Organization" for an organisation donation (legacy). */
export const eventOrOrganization = (row: { eventId: number; eventName: string }): string => (row.eventId > 0 ? orDash(row.eventName) : 'Organization')

/** The badge colour of a status group: Processing amber, Funded green, Cancelled red. */
export const statusGroupTone = (statusGroupId: number): BadgeTone => {
  if (statusGroupId === 2) return 'success'
  if (statusGroupId === 3) return 'danger'
  return 'warning'
}

/** The badge colour of a payment status code (`Donor.PaymentStatus`): Funded green; Rejected, Cancelled, Reversal, Disputed red; others amber. */
export const paymentStatusTone = (statusId: number): BadgeTone => {
  if (statusId === 3) return 'success'
  if (statusId === 2 || statusId === 4 || statusId === 5 || statusId === 6) return 'danger'
  return 'warning'
}

/** An empty Stop Recurring form: Stop On today, no comment. */
export const emptyStopForm = (today: string): StopFormValues => ({ stopOn: today, comments: '' })

/** The body of `Giving/StopSchedule`. */
export const toStopInput = (scheduleId: number, values: StopFormValues): ScheduleStopInput => {
  const comments = values.comments.trim()
  return { scheduleId, stopOn: values.stopOn, comments: comments === '' ? null : comments }
}

//#endregion

/** The live questions of the post-donation survey (a removed question is never answered). */
export const liveSurveyQuestions = (survey: DonationSurvey): DonationSurveyQuestion[] => survey.questions.filter((question) => !question.isRemoved)

/** An empty survey dialog for the live questions. */
export const emptySurveyAnswers = (questions: readonly DonationSurveyQuestion[]): DonationSurveyFormValues => ({
  answers: questions.map((question) => ({ questionId: question.questionId, questionType: question.questionType, answerText: '', optionId: '', optionIds: [] })),
})

/** The options of a survey question as choices (the value is the option id). */
export const surveyQuestionOptions = (question: DonationSurveyQuestion): Option[] =>
  question.options.map((option) => ({ value: idToText(option.optionId), label: option.optionText }))

/** The title of a survey question: "Question 1". */
export const surveyQuestionLabel = (index: number): string => `Question ${String(index + 1)}`

/** The body of `SurveyAnswer/Save`: only the answered questions, the text for a Textbox and the options for a choice. */
export const toDonationSurveyInput = (survey: DonationSurvey, values: DonationSurveyFormValues): DonationSurveyInput => ({
  surveyId: survey.surveyId,
  eventId: survey.eventId,
  answers: values.answers.filter(isSurveyLineAnswered).map((line) => {
    if (line.questionType === DONATION_SURVEY_TYPES.singleChoice) return { questionId: line.questionId, optionIds: [toPositiveInt(line.optionId) ?? 0] }
    if (line.questionType === DONATION_SURVEY_TYPES.multipleChoice) return { questionId: line.questionId, optionIds: line.optionIds.map((id) => toPositiveInt(id) ?? 0) }
    return { questionId: line.questionId, answerText: line.answerText.trim() }
  }),
})

/** Opens the MattMoney page in this tab (a full-page redirect, contract 2: the page returns to `/payment-return`). */
export const openPaymentPage = (url: string): void => { window.location.assign(url) }

/** The return query of the MattMoney page as the API takes it; the text values are kept exactly as signed. */
export const paymentReturnFromQuery = (query: URLSearchParams): PaymentReturnInput => ({
  paymentId: toPositiveInt(query.get('PaymentId')) ?? 0,
  partnerUserId: toPositiveInt(query.get('PartnerUserId')) ?? 0,
  mmUserId: toPositiveInt(query.get('MMUserId')) ?? 0,
  resultCode: toPositiveInt(query.get('ResultCode')) ?? 0,
  refId: query.get('RefId') ?? '',
  totalAmount: query.get('TotalAmount') ?? '',
  accountType: toPositiveInt(query.get('AccountType')) ?? null,
  paymentStatus: toPositiveInt(query.get('PaymentStatus')) ?? null,
  t: toPositiveInt(query.get('t')) ?? 0,
  sig: query.get('sig') ?? '',
})

/** Where the return page leads: the giving list. */
export const PAYMENT_RETURN_PATHS = Object.freeze({ return: '/payment-return', myGiving: '/my-giving', wishlist: '/wishlist' } as const)
