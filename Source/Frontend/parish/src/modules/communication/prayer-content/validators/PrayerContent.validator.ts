import { z } from 'zod'
import { shiftIsoDate } from '@app/utilities/dateFormat'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'

/** Column sizes of the livestream event, video, adoration hour, rosary gathering and other tables; the API validators are authoritative. */
export const PRAYER_CONTENT_FIELD_LIMITS = Object.freeze({
  eventTitle: 200,
  presider: 100,
  whenText: 100,
  tag: 50,
  url: 500,
  videoTitle: 200,
  subtitle: 200,
  category: 50,
  location: 100,
  readingReference: 100,
  readingSummary: 300,
  readingText: 4000,
  readingTextNote: 200,
  planTitle: 150,
  planDescription: 300,
  planItemTitle: 150,
  novenaTitle: 150,
  novenaPrayer: 2000,
  novenaNote: 300,
  novenaFeastNote: 200,
  dayTitle: 200,
  dayShortName: 100,
  daySeason: 100,
  dayColour: 30,
  dayQuote: 500,
  dayQuoteSource: 100,
  dayDetails: 500,
  resourceTitle: 150,
  resourceDescription: 300,
  resourceUrl: 500,
  gatheringTitle: 150,
  gatheringWhen: 150,
  gatheringTag: 30,
} as const)

/** The count and range limits of the reading plan, the novena and the resource sort order; the API validators are authoritative. */
export const PRAYER_CONTENT_RANGE_LIMITS = Object.freeze({
  planMinItems: 1,
  planMaxItems: 366,
  novenaMaxSpanDays: 59,
  sortOrderMin: -32768,
  sortOrderMax: 32767,
} as const)

/** The texts of the form rules (the same as the API validators). */
export const PRAYER_CONTENT_MESSAGES = Object.freeze({
  titleRequired: 'Title Is Required.',
  startsAtRequired: 'Starts At Date And Time Are Required.',
  endsAtRequired: 'Ends At Date And Time Are Required.',
  endsAtNotAfterStart: 'Ends At Must Be After Starts At.',
  webAddressInvalid: (label: string) => `${label} Must Be A Valid Web Address.`,
  kindRequired: 'Kind Is Required.',
  categoryRequired: 'Category Is Required.',
  publishedOnRequired: 'Published On Is Required.',
  durationInvalid: 'Seconds Must Be Between 0 And 59.',
  sortOrderInvalid: 'Sort Order Must Be A Whole Number.',
  dateRequired: 'Date Is Required.',
  startHourRequired: 'Start Hour Is Required.',
  endHourBeforeStart: 'End Hour Cannot Be Before Start Hour.',
  readingDateRequired: 'Reading Date Is Required.',
  referenceRequired: 'Reference Is Required.',
  startDateRequired: 'Start Date Is Required.',
  endDateRequired: 'End Date Is Required.',
  endDateBeforeStart: 'End Date Cannot Be Before Start Date.',
  itemsRequired: 'Add At Least One Passage.',
  itemsTooMany: `A Plan Can Have At Most ${PRAYER_CONTENT_RANGE_LIMITS.planMaxItems} Passages.`,
  novenaSpan: `A Novena Can Last At Most ${PRAYER_CONTENT_RANGE_LIMITS.novenaMaxSpanDays + 1} Days.`,
  prayerRequired: 'Prayer Is Required.',
  dayDateRequired: 'Day Date Is Required.',
  sortOrderRange: `Sort Order Must Be Between ${PRAYER_CONTENT_RANGE_LIMITS.sortOrderMin} And ${PRAYER_CONTENT_RANGE_LIMITS.sortOrderMax}.`,
  tooLong: (label: string, max: number) => `${label} Must Be ${max} Characters Or Fewer.`,
} as const)

/** The seconds part of a video length is a minute fraction. */
const MAX_SECONDS = 59

const optionalText = (label: string, max: number) => z.string().max(max, PRAYER_CONTENT_MESSAGES.tooLong(label, max))

/** An optional address: empty, or an absolute http or https web address (a javascript: or relative address is refused, as the API does). */
const optionalWebAddress = (label: string, max: number) => optionalText(label, max).refine((value) => value.trim() === '' || /^https?:\/\/[^\s/]+/i.test(value.trim()), PRAYER_CONTENT_MESSAGES.webAddressInvalid(label))

/** The schema of the broadcast form. */
export const livestreamEventSchema = z.object({
  title: z.string().trim().min(1, PRAYER_CONTENT_MESSAGES.titleRequired).max(PRAYER_CONTENT_FIELD_LIMITS.eventTitle, PRAYER_CONTENT_MESSAGES.tooLong('Title', PRAYER_CONTENT_FIELD_LIMITS.eventTitle)),
  presider: optionalText('Presider', PRAYER_CONTENT_FIELD_LIMITS.presider),
  startsAt: z.string().min(1, PRAYER_CONTENT_MESSAGES.startsAtRequired),
  endsAt: z.string().min(1, PRAYER_CONTENT_MESSAGES.endsAtRequired),
  whenText: optionalText('Upcoming List Text', PRAYER_CONTENT_FIELD_LIMITS.whenText),
  tag: optionalText('Tag', PRAYER_CONTENT_FIELD_LIMITS.tag),
  streamUrl: optionalWebAddress('Stream Link', PRAYER_CONTENT_FIELD_LIMITS.url),
  replayUrl: optionalWebAddress('Replay Link', PRAYER_CONTENT_FIELD_LIMITS.url),
}).superRefine((v, ctx) => {
  if (v.startsAt !== '' && v.endsAt !== '' && v.endsAt <= v.startsAt) ctx.addIssue({ code: 'custom', path: ['endsAt'], message: PRAYER_CONTENT_MESSAGES.endsAtNotAfterStart })
})

/** The schema of the video form. */
export const parishVideoSchema = z.object({
  kind: z.string().min(1, PRAYER_CONTENT_MESSAGES.kindRequired),
  title: z.string().trim().min(1, PRAYER_CONTENT_MESSAGES.titleRequired).max(PRAYER_CONTENT_FIELD_LIMITS.videoTitle, PRAYER_CONTENT_MESSAGES.tooLong('Title', PRAYER_CONTENT_FIELD_LIMITS.videoTitle)),
  subtitle: optionalText('Subtitle', PRAYER_CONTENT_FIELD_LIMITS.subtitle),
  category: z.string().trim().min(1, PRAYER_CONTENT_MESSAGES.categoryRequired).max(PRAYER_CONTENT_FIELD_LIMITS.category, PRAYER_CONTENT_MESSAGES.tooLong('Category', PRAYER_CONTENT_FIELD_LIMITS.category)),
  minutes: z.string(),
  seconds: z.string().refine((value) => value === '' || (toNumberOrUndefined(value) ?? 0) <= MAX_SECONDS, PRAYER_CONTENT_MESSAGES.durationInvalid),
  videoUrl: optionalWebAddress('Video Link', PRAYER_CONTENT_FIELD_LIMITS.url),
  publishedOn: z.string().min(1, PRAYER_CONTENT_MESSAGES.publishedOnRequired),
  sortOrder: z.string().refine((value) => value === '' || /^-?\d+$/.test(value), PRAYER_CONTENT_MESSAGES.sortOrderInvalid),
})

/** The schema of the adoration hour form; the end hour is only for a new record. */
export const adorationHourSchema = z.object({
  date: z.string().min(1, PRAYER_CONTENT_MESSAGES.dateRequired),
  startHour: z.string().min(1, PRAYER_CONTENT_MESSAGES.startHourRequired),
  endHour: z.string(),
  location: optionalText('Location', PRAYER_CONTENT_FIELD_LIMITS.location),
}).superRefine((v, ctx) => {
  if (v.startHour !== '' && v.endHour !== '' && (toNumberOrUndefined(v.endHour) ?? 0) < (toNumberOrUndefined(v.startHour) ?? 0)) ctx.addIssue({ code: 'custom', path: ['endHour'], message: PRAYER_CONTENT_MESSAGES.endHourBeforeStart })
})

const requiredText = (required: string, label: string, max: number) => z.string().trim().min(1, required).max(max, PRAYER_CONTENT_MESSAGES.tooLong(label, max))

/** The schema of the daily reading form. */
export const dailyReadingSchema = z.object({
  readingDate: z.string().min(1, PRAYER_CONTENT_MESSAGES.readingDateRequired),
  kind: z.string().min(1, PRAYER_CONTENT_MESSAGES.kindRequired),
  reference: requiredText(PRAYER_CONTENT_MESSAGES.referenceRequired, 'Reference', PRAYER_CONTENT_FIELD_LIMITS.readingReference),
  summary: optionalText('Summary', PRAYER_CONTENT_FIELD_LIMITS.readingSummary),
  text: optionalText('Text', PRAYER_CONTENT_FIELD_LIMITS.readingText),
  textNote: optionalText('Text Note', PRAYER_CONTENT_FIELD_LIMITS.readingTextNote),
})

/** The schema of the reading plan form: the dates and 1 to 366 passages. */
export const readingPlanSchema = z.object({
  title: requiredText(PRAYER_CONTENT_MESSAGES.titleRequired, 'Title', PRAYER_CONTENT_FIELD_LIMITS.planTitle),
  description: optionalText('Description', PRAYER_CONTENT_FIELD_LIMITS.planDescription),
  startDate: z.string().min(1, PRAYER_CONTENT_MESSAGES.startDateRequired),
  endDate: z.string().min(1, PRAYER_CONTENT_MESSAGES.endDateRequired),
  isActive: z.boolean(),
  items: z.array(z.object({
    reference: requiredText(PRAYER_CONTENT_MESSAGES.referenceRequired, 'Reference', PRAYER_CONTENT_FIELD_LIMITS.readingReference),
    title: optionalText('Passage Title', PRAYER_CONTENT_FIELD_LIMITS.planItemTitle),
  }))
    .min(PRAYER_CONTENT_RANGE_LIMITS.planMinItems, PRAYER_CONTENT_MESSAGES.itemsRequired)
    .max(PRAYER_CONTENT_RANGE_LIMITS.planMaxItems, PRAYER_CONTENT_MESSAGES.itemsTooMany),
}).superRefine((v, ctx) => {
  if (v.startDate !== '' && v.endDate !== '' && v.endDate < v.startDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: PRAYER_CONTENT_MESSAGES.endDateBeforeStart })
})

/** The schema of the novena form: the end date is not before the start and at most 59 days after it. */
export const novenaSchema = z.object({
  title: requiredText(PRAYER_CONTENT_MESSAGES.titleRequired, 'Title', PRAYER_CONTENT_FIELD_LIMITS.novenaTitle),
  startDate: z.string().min(1, PRAYER_CONTENT_MESSAGES.startDateRequired),
  endDate: z.string().min(1, PRAYER_CONTENT_MESSAGES.endDateRequired),
  prayer: requiredText(PRAYER_CONTENT_MESSAGES.prayerRequired, 'Prayer', PRAYER_CONTENT_FIELD_LIMITS.novenaPrayer),
  note: optionalText('Note', PRAYER_CONTENT_FIELD_LIMITS.novenaNote),
  feastNote: optionalText('Feast Note', PRAYER_CONTENT_FIELD_LIMITS.novenaFeastNote),
  isActive: z.boolean(),
}).superRefine((v, ctx) => {
  if (v.startDate === '' || v.endDate === '') return
  if (v.endDate < v.startDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: PRAYER_CONTENT_MESSAGES.endDateBeforeStart })
  else if (v.endDate > shiftIsoDate(v.startDate, 0, PRAYER_CONTENT_RANGE_LIMITS.novenaMaxSpanDays)) ctx.addIssue({ code: 'custom', path: ['endDate'], message: PRAYER_CONTENT_MESSAGES.novenaSpan })
})

/** The schema of the liturgical day form. */
export const liturgicalDaySchema = z.object({
  dayDate: z.string().min(1, PRAYER_CONTENT_MESSAGES.dayDateRequired),
  title: requiredText(PRAYER_CONTENT_MESSAGES.titleRequired, 'Title', PRAYER_CONTENT_FIELD_LIMITS.dayTitle),
  shortName: optionalText('Short Name', PRAYER_CONTENT_FIELD_LIMITS.dayShortName),
  season: optionalText('Season', PRAYER_CONTENT_FIELD_LIMITS.daySeason),
  colour: optionalText('Color', PRAYER_CONTENT_FIELD_LIMITS.dayColour),
  quote: optionalText('Quote', PRAYER_CONTENT_FIELD_LIMITS.dayQuote),
  quoteSource: optionalText('Quote Source', PRAYER_CONTENT_FIELD_LIMITS.dayQuoteSource),
  details: optionalText('Details', PRAYER_CONTENT_FIELD_LIMITS.dayDetails),
})

/** The schema of the resource form. */
export const resourceSchema = z.object({
  kind: z.string().min(1, PRAYER_CONTENT_MESSAGES.kindRequired),
  title: requiredText(PRAYER_CONTENT_MESSAGES.titleRequired, 'Title', PRAYER_CONTENT_FIELD_LIMITS.resourceTitle),
  description: optionalText('Description', PRAYER_CONTENT_FIELD_LIMITS.resourceDescription),
  url: optionalWebAddress('Link', PRAYER_CONTENT_FIELD_LIMITS.resourceUrl),
  sortOrder: z.string()
    .refine((value) => value === '' || /^-?\d+$/.test(value), PRAYER_CONTENT_MESSAGES.sortOrderInvalid)
    .refine((value) => {
      const n = toNumberOrUndefined(value)
      return n === undefined || (n >= PRAYER_CONTENT_RANGE_LIMITS.sortOrderMin && n <= PRAYER_CONTENT_RANGE_LIMITS.sortOrderMax)
    }, PRAYER_CONTENT_MESSAGES.sortOrderRange),
})

/** The sort order of a form: empty or a whole number inside the smallint range. */
const sortOrderRule = z.string()
  .refine((value) => value === '' || /^-?\d+$/.test(value), PRAYER_CONTENT_MESSAGES.sortOrderInvalid)
  .refine((value) => {
    const n = toNumberOrUndefined(value)
    return n === undefined || (n >= PRAYER_CONTENT_RANGE_LIMITS.sortOrderMin && n <= PRAYER_CONTENT_RANGE_LIMITS.sortOrderMax)
  }, PRAYER_CONTENT_MESSAGES.sortOrderRange)

/** The schema of the rosary gathering form. */
export const rosaryGatheringSchema = z.object({
  title: requiredText(PRAYER_CONTENT_MESSAGES.titleRequired, 'Title', PRAYER_CONTENT_FIELD_LIMITS.gatheringTitle),
  whenText: optionalText('When', PRAYER_CONTENT_FIELD_LIMITS.gatheringWhen),
  tag: optionalText('Tag', PRAYER_CONTENT_FIELD_LIMITS.gatheringTag),
  sortOrder: sortOrderRule,
})
