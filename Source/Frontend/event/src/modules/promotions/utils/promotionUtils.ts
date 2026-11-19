import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Invitation, InvitationFormValues, InvitationInput, InvitationQuery, PromotionEventPick, PromotionEventPickQuery } from '../types/Promotion.types'
import { splitRecipients } from '../validators/Promotion.validator'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const PROMOTION_PICK_PAGE_SIZE = 25

/** How long a Copy button shows Copied before it shows Copy again (milliseconds). */
export const COPIED_RESET_MS = 2000

/** The recipient status Sent of the API (1 is Not Sent). */
const STATUS_SENT = 2

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toPromotionEventPickQuery = (search: string): PromotionEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: PROMOTION_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toPromotionEventOptions = (items: readonly PromotionEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The query of the history from the event and the table state (sort keys `createdAt` and `email`; newest first when none is chosen). */
export const toInvitationQuery = (eventId: number | undefined, state: TableState): InvitationQuery => ({
  eventId: eventId ?? 0,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The status of a recipient as the history shows it. */
export const statusText = (invitation: Invitation): string => (invitation.status === STATUS_SENT ? 'Sent' : 'Not Sent')

/** A new Send Invitation form: nothing typed. */
export const emptyInvitation = (): InvitationFormValues => ({ subject: '', message: '', recipients: '' })

/** The body of a send: the trimmed subject, the message or `null`, the recipients split into a list. */
export const toInvitationInput = (values: InvitationFormValues): InvitationInput => ({
  subject: values.subject.trim(),
  message: emptyToUndefined(values.message) ?? null,
  recipients: splitRecipients(values.recipients),
})

/** The address of a page of the module for an event (`/marketing?eventId=12`). */
export const promotionPath = (page: 'marketing' | 'send-invitations', eventId: number): string => `/${page}?eventId=${String(eventId)}`

/** Puts a text on the clipboard of the browser; rejects when the browser refuses. */
export const copyText = (text: string): Promise<void> => navigator.clipboard.writeText(text)
