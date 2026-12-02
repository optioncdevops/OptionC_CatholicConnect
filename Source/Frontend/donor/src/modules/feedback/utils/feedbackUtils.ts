import type { Option } from '@app/components/formControls'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  FeedbackBase, FeedbackDonor, FeedbackEvent, FeedbackFilter, FeedbackFilterValues, FeedbackFormValues, FeedbackOrganization, FeedbackReplyFormValues,
  FeedbackReplyInput, FeedbackSaveInput,
} from '../types/Feedback.types'
import { FEEDBACK_TYPE_IDS } from '../validators/Feedback.validator'

/** The feedback paths: the page itself (Admin 211 and Donor 307) and the dashboard Cancel goes back to (legacy). */
export const FEEDBACK_PATHS = Object.freeze({ list: '/feedback', dashboard: '/dashboard' } as const)

/** The roles of the Donor app (`Donor.Role`): the Admin of an organisation and a Donor. */
export const FEEDBACK_ROLES = Object.freeze({ admin: 2, donor: 3 } as const)

/** The feedback types of the Feedback Type select (legacy order). */
export const FEEDBACK_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: idToText(FEEDBACK_TYPE_IDS.appreciation), label: 'Appreciation' },
  { value: idToText(FEEDBACK_TYPE_IDS.improvement), label: 'Improvement' },
  { value: idToText(FEEDBACK_TYPE_IDS.positiveNotes), label: 'Positive Notes' },
])

/** A new Add Feedback form: Appreciation preselected, as the legacy. */
export const emptyFeedback = (): FeedbackFormValues => ({ organizationId: '', eventId: '', feedbackTypeId: idToText(FEEDBACK_TYPE_IDS.appreciation), feedback: '' })

/** The body of `Feedback/Save`. */
export const toSaveInput = (values: FeedbackFormValues): FeedbackSaveInput => ({
  organizationId: toPositiveInt(values.organizationId) ?? 0,
  eventId: toPositiveInt(values.eventId) ?? null,
  feedbackTypeId: toPositiveInt(values.feedbackTypeId) ?? 0,
  feedback: values.feedback.trim(),
})

/** A new reply form. */
export const emptyReply = (): FeedbackReplyFormValues => ({ response: '' })

/** The body of `Feedback/Reply`. */
export const toReplyInput = (feedbackId: number, values: FeedbackReplyFormValues): FeedbackReplyInput => ({ feedbackId, response: values.response.trim() })

/** The organisations as options. */
export const organizationOptions = (organizations: readonly FeedbackOrganization[]): Option[] =>
  organizations.map((organization) => ({ value: idToText(organization.organizationId), label: organization.organizationName }))

/** The events as options. */
export const eventOptions = (events: readonly FeedbackEvent[]): Option[] => events.map((event) => ({ value: idToText(event.eventId), label: event.eventName }))

/** The donors as options. */
export const donorOptions = (donors: readonly FeedbackDonor[]): Option[] => donors.map((donor) => ({ value: idToText(donor.donorId), label: donor.donorName }))

/** The header of an organisation or a donor section: the name and replied / total ("St. Mary 1/3"). */
export const countTitle = (name: string, respondedCount: number, totalCount: number): string => `${name} ${String(respondedCount)}/${String(totalCount)}`

/** The title of a donor's own feedback: "Appreciation On 06 Nov 2026, 14:05". */
export const myFeedbackTitle = (row: FeedbackBase): string => `${row.feedbackTypeName} On ${formatDateTime(row.postedOn)}`

/** The title of a feedback on the Admin page: "Appreciation Added By John Doe On 06 Nov 2026, 14:05". */
export const organizationFeedbackTitle = (row: FeedbackBase & { postedByName: string }): string =>
  `${row.feedbackTypeName} Added By ${row.postedByName} On ${formatDateTime(row.postedOn)}`

/** The label over a reply: "Replied By Jane Doe On 07 Nov 2026". */
export const repliedByLabel = (row: FeedbackBase): string => `Replied By ${row.respondedByName ?? '-'} On ${formatDate(row.respondedOn)}`

/** True when the feedback has a reply. */
export const isReplied = (row: FeedbackBase): boolean => row.response !== null && row.response !== ''

/** The filters of the Admin page on first load: All, and today for both dates (legacy pickers). */
export const defaultFilterValues = (today: string): FeedbackFilterValues => ({ donorId: '', eventId: '', feedbackTypeId: '', startDate: today, endDate: today })

/** The filters as the API reads them (`''` = All, left out). */
export const toFilter = (values: FeedbackFilterValues): FeedbackFilter => ({
  donorId: toPositiveInt(values.donorId),
  eventId: toPositiveInt(values.eventId),
  feedbackTypeId: toPositiveInt(values.feedbackTypeId),
  startDate: emptyToUndefined(values.startDate),
  endDate: emptyToUndefined(values.endDate),
})
