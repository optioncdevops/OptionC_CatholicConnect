import { z } from 'zod'
import { shiftIsoDate } from '@app/utilities/dateFormat'

/**
 * The limits of Make Donation: the API's `DonationSaveDTOValidator` (`GivingLimits`: amount 1.00 to 999,999.99 with two decimals, day of month
 * 1 to 28, prayer intention 200 (`Donor.Prayers.PrayerIntention` varchar(250), the legacy text area 200), weekly range at least 6 days, monthly 1
 * month, annual 1 year, at most 5 years). The API validator is authoritative.
 */
export const GIVING_FIELD_LIMITS = Object.freeze({
  amountMin: 1,
  amountMax: 999_999.99,
  dayOfMonthMin: 1,
  dayOfMonthMax: 28,
  prayerIntention: 200,
  weeklyMinDays: 6,
  monthlyMinMonths: 1,
  annualMinMonths: 12,
  rangeMaxMonths: 60,
  /** Stop Recurring comment (`GivingLimits.StopCommentsMaxLength`, the legacy text area). */
  stopComments: 200,
} as const)

/** The frequency values (as text): 1 One Time (Immediate), 2 One Time (Schedule), 3 Weekly, 4 Monthly, 5 Annually. */
export const FREQUENCY_IDS = Object.freeze({ oneTime: '1', scheduled: '2', weekly: '3', monthly: '4', annual: '5' } as const)

/** The Pay As values (as text). */
export const PAY_AS_IDS = Object.freeze({ individual: '1', group: '2' } as const)

/** The texts of Make Donation: the API's own texts, Title Case sentences that name the field. */
export const GIVING_MESSAGES = Object.freeze({
  amountRange: 'Amount Must Be Between 1.00 And 999,999.99.',
  amountDecimals: 'Amount Can Have At Most Two Decimals.',
  frequencyInvalid: 'Select A Valid Donation Frequency.',
  scheduledDateRequired: 'Date Is Required.',
  scheduledDateInPast: 'Date Cannot Be Before Today.',
  effectiveFromRequired: 'Effective From Is Required.',
  effectiveFromInPast: 'Effective From Cannot Be Before Today.',
  authorizedUntilRequired: 'Authorized Until Date Is Required.',
  rangeInvalid: 'Enter A Valid Date Range.',
  rangeTooLong: 'Authorized Until Date Must Be Within 5 Years Of Effective From.',
  weekDaysRequired: 'Please Select At Least One Day From The Week Days.',
  dayOfMonthRange: 'Choose Date Must Be Between 1 And 28.',
  groupRequired: 'Group Is Required.',
  categoryRequired: 'Category Is Required.',
  /** The API's text (`PaymentMethodChoiceRequired`). */
  paymentChoiceRequired: 'Select A Payment Method Or Add A New One.',
  /** The note under Payment Method of a schedule (the instalments are charged later). */
  recurringChargedToPrimary: 'Recurring Payments Are Charged To Your Primary Payment Method.',
  prayerIntentionTooLong: `Prayer Intention Must Be At Most ${String(GIVING_FIELD_LIMITS.prayerIntention)} Characters.`,
  /** The API's refusal when the organisation cannot take payments (shown beside a disabled Pay, as the legacy note). */
  paymentNotAvailable: 'Online Payment Is Not Available For This Organization.',
  /** The API's refusal of an edit of a stopped schedule or a pledge that is no longer open (shown beside a disabled Update). */
  scheduleNotEditable: 'This Donation Can No Longer Be Changed.',
  stopOnRequired: 'Stop On Is Required.',
  stopOnInPast: 'Stop On Cannot Be Before Today.',
  stopCommentsTooLong: `Comments Must Be At Most ${String(GIVING_FIELD_LIMITS.stopComments)} Characters.`,
} as const)

/** My Giving, Is Online Donation (legacy values): 1 Yes (online only), 2 No (in hand only); empty = all. */
export const ONLINE_FILTER_IDS = Object.freeze({ yes: '1', no: '2' } as const)

/** My Giving, Donation Type (the API's `donationTypeId`): 1 cash, 2 gift, 3 check, 4 credit card, 5 eCheck. */
export const DONATION_TYPE_IDS = Object.freeze({ cash: '1', gift: '2', cheque: '3', creditCard: '4', eCheck: '5' } as const)

/** My Giving, Payment Status (the API's `statusGroupId`): 1 Processing, 2 Funded, 3 Cancelled. */
export const STATUS_GROUP_IDS = Object.freeze({ processing: '1', funded: '2', cancelled: '3' } as const)

/** Failed Donations tabs (the API's `listKind`): 1 Online Donations, 2 In-Hand Checks. */
export const FAILED_LIST_IDS = Object.freeze({ online: 1, cheque: 2 } as const)

/** The donation types an Is Online Donation choice allows (legacy narrowing): Yes = credit card and eCheck, No = cash, gift and check. */
export const allowedDonationTypes = (isOnline: string): readonly string[] => {
  if (isOnline === ONLINE_FILTER_IDS.yes) return [DONATION_TYPE_IDS.creditCard, DONATION_TYPE_IDS.eCheck]
  if (isOnline === ONLINE_FILTER_IDS.no) return [DONATION_TYPE_IDS.cash, DONATION_TYPE_IDS.gift, DONATION_TYPE_IDS.cheque]
  return Object.values(DONATION_TYPE_IDS)
}

/** True when Payment Status can filter the chosen donation type (legacy: disabled for cash and gifts, which are always funded). */
export const statusFilterApplies = (donationTypeId: string): boolean => donationTypeId !== DONATION_TYPE_IDS.cash && donationTypeId !== DONATION_TYPE_IDS.gift

/** The schema of the Stop Recurring dialog (the API's texts): Stop On required and not before `today` (`yyyy-MM-dd`), the comment at most 200. */
export const stopSchema = (today: string) =>
  z.object({
    stopOn: z.string().superRefine((value, ctx) => {
      if (value === '') ctx.addIssue({ code: 'custom', message: GIVING_MESSAGES.stopOnRequired })
      else if (value < today) ctx.addIssue({ code: 'custom', message: GIVING_MESSAGES.stopOnInPast })
    }),
    comments: z.string().max(GIVING_FIELD_LIMITS.stopComments, GIVING_MESSAGES.stopCommentsTooLong),
  })

/** True when the frequency is weekly, monthly or annual (Effective From and Authorized Until). */
export const isRecurringFrequency = (frequency: string): boolean =>
  frequency === FREQUENCY_IDS.weekly || frequency === FREQUENCY_IDS.monthly || frequency === FREQUENCY_IDS.annual

/** The earliest Authorized Until of a range starting `from` (`yyyy-MM-dd`): + 6 days weekly, + 1 month monthly, + 1 year annual. */
export const minimumAuthorizedUntil = (frequency: string, from: string): string => {
  if (frequency === FREQUENCY_IDS.weekly) return shiftIsoDate(from, 0, GIVING_FIELD_LIMITS.weeklyMinDays)
  return shiftIsoDate(from, frequency === FREQUENCY_IDS.monthly ? GIVING_FIELD_LIMITS.monthlyMinMonths : GIVING_FIELD_LIMITS.annualMinMonths)
}

/** The latest Authorized Until of a range starting `from`: 5 years later. */
export const maximumAuthorizedUntil = (from: string): string => shiftIsoDate(from, GIVING_FIELD_LIMITS.rangeMaxMonths)

/**
 * The dates the Authorized Until picker offers, equal to the schema: from the frequency minimum after Effective From to 5 years after it; before
 * Effective From is chosen, from `today` (`yyyy-MM-dd`) with no upper bound.
 */
export const authorizedUntilBounds = (frequency: string, effectiveFrom: string, today: string): { min: string; max: string | undefined } =>
  effectiveFrom === '' ? { min: today, max: undefined } : { min: minimumAuthorizedUntil(frequency, effectiveFrom), max: maximumAuthorizedUntil(effectiveFrom) }

/**
 * True when the donation needs a Payment Method (the API's `PaymentChoiceDTOValidator`): every new donation of any frequency (a schedule is
 * charged later to the Primary method), and an edit only when it is One Time (Immediate) (a money pledge paid now).
 */
export const needsPayment = (isEdit: boolean, frequency: string): boolean => !isEdit || frequency === FREQUENCY_IDS.oneTime

/** True when the amount has at most two decimals. */
const hasTwoDecimalsAtMost = (value: number): boolean => Math.abs(value * 100 - Math.round(value * 100)) < 1e-6

/**
 * The schema of Make Donation, a preview of the API validator with the same texts. `today` is `yyyy-MM-dd`; `isOrganization` hides the
 * frequency (always one-time) and requires a category; `isEdit` limits the Payment Method to an edit paid now (`needsPayment`); the amount is
 * the chosen button or the typed Other amount.
 */
export const donationSchema = (today: string, isOrganization: boolean, isEdit: boolean) =>
  z
    .object({
      amountChoice: z.enum(['100', '200', '500', 'other']),
      otherAmount: z.number().or(z.undefined()),
      frequency: z.string(),
      transactionOn: z.string(),
      effectiveFrom: z.string(),
      authorizedUntil: z.string(),
      weekDays: z.array(z.string()),
      dayOfMonth: z.string(),
      donorTypeId: z.string(),
      groupId: z.string(),
      categoryId: z.string(),
      hasPrayer: z.boolean(),
      prayerIntention: z.string(),
      paymentChoice: z.string(),
    })
    .superRefine((values, ctx) => {
      const issue = (path: string[], message: string) => { ctx.addIssue({ code: 'custom', path, message }) }

      if (values.amountChoice === 'other') {
        const amount = values.otherAmount
        if (amount === undefined || amount < GIVING_FIELD_LIMITS.amountMin || amount > GIVING_FIELD_LIMITS.amountMax) issue(['otherAmount'], GIVING_MESSAGES.amountRange)
        else if (!hasTwoDecimalsAtMost(amount)) issue(['otherAmount'], GIVING_MESSAGES.amountDecimals)
      }

      if (isOrganization) {
        if (values.categoryId === '') issue(['categoryId'], GIVING_MESSAGES.categoryRequired)
      } else if (!Object.values(FREQUENCY_IDS).some((id) => id === values.frequency)) {
        issue(['frequency'], GIVING_MESSAGES.frequencyInvalid)
      } else if (values.frequency === FREQUENCY_IDS.scheduled) {
        if (values.transactionOn === '') issue(['transactionOn'], GIVING_MESSAGES.scheduledDateRequired)
        else if (values.transactionOn < today) issue(['transactionOn'], GIVING_MESSAGES.scheduledDateInPast)
      } else if (isRecurringFrequency(values.frequency)) {
        if (values.effectiveFrom === '') issue(['effectiveFrom'], GIVING_MESSAGES.effectiveFromRequired)
        else if (values.effectiveFrom < today) issue(['effectiveFrom'], GIVING_MESSAGES.effectiveFromInPast)
        if (values.authorizedUntil === '') issue(['authorizedUntil'], GIVING_MESSAGES.authorizedUntilRequired)
        else if (values.effectiveFrom !== '' && values.authorizedUntil < minimumAuthorizedUntil(values.frequency, values.effectiveFrom)) issue(['authorizedUntil'], GIVING_MESSAGES.rangeInvalid)
        else if (values.effectiveFrom !== '' && values.authorizedUntil > maximumAuthorizedUntil(values.effectiveFrom)) issue(['authorizedUntil'], GIVING_MESSAGES.rangeTooLong)
        if (values.frequency === FREQUENCY_IDS.weekly && values.weekDays.length === 0) issue(['weekDays'], GIVING_MESSAGES.weekDaysRequired)
        if (values.frequency !== FREQUENCY_IDS.weekly && values.dayOfMonth === '') issue(['dayOfMonth'], GIVING_MESSAGES.dayOfMonthRange)
      }

      if (values.donorTypeId === PAY_AS_IDS.group && values.groupId === '') issue(['groupId'], GIVING_MESSAGES.groupRequired)
      if (values.hasPrayer && values.prayerIntention.length > GIVING_FIELD_LIMITS.prayerIntention) issue(['prayerIntention'], GIVING_MESSAGES.prayerIntentionTooLong)
      if (needsPayment(isEdit, isOrganization ? FREQUENCY_IDS.oneTime : values.frequency) && values.paymentChoice === '') issue(['paymentChoice'], GIVING_MESSAGES.paymentChoiceRequired)
    })

/** The answer limits of the post-donation survey (`Survey.DonorAnsweredDetails.Answer` varchar(100), the API's `SurveyAnswerValidator`). */
export const DONATION_SURVEY_LIMITS = Object.freeze({ answerText: 100 } as const)

/** The question types of the post-donation survey: 1 Textbox, 2 Single Choice, 3 Multiple Choice. */
export const DONATION_SURVEY_TYPES = Object.freeze({ textbox: 1, singleChoice: 2, multipleChoice: 3 } as const)

/** The texts of the survey dialog: the API's own texts. */
export const DONATION_SURVEY_MESSAGES = Object.freeze({
  answerAtLeastOne: 'Answer At Least One Question.',
  answerTooLong: `Answer Must Be At Most ${String(DONATION_SURVEY_LIMITS.answerText)} Characters.`,
} as const)

/** True when a line of the survey dialog holds an answer. */
export const isSurveyLineAnswered = (line: { questionType: number; answerText: string; optionId: string; optionIds: string[] }): boolean => {
  if (line.questionType === DONATION_SURVEY_TYPES.singleChoice) return line.optionId !== ''
  if (line.questionType === DONATION_SURVEY_TYPES.multipleChoice) return line.optionIds.length > 0
  return line.answerText.trim() !== ''
}

/** The schema of the survey dialog (legacy "Please answer any one question."): a text answer at most 100 characters, at least one answer. */
export const donationSurveySchema = z.object({
  answers: z.array(z.object({
    questionId: z.number(),
    questionType: z.number(),
    answerText: z.string().trim().max(DONATION_SURVEY_LIMITS.answerText, DONATION_SURVEY_MESSAGES.answerTooLong),
    optionId: z.string(),
    optionIds: z.array(z.string()),
  })).refine((answers) => answers.some(isSurveyLineAnswered), DONATION_SURVEY_MESSAGES.answerAtLeastOne),
})
