import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  ExistingUser,
  ExistingUserQuery,
  Speaker,
  SpeakerEventPick,
  SpeakerEventPickQuery,
  SpeakerFormState,
  SpeakerFormValues,
  SpeakerInput,
  SpeakerKind,
  SpeakerQuery,
} from '../types/Speaker.types'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server searches of the pickers (events, existing users). */
export const SPEAKER_PICK_PAGE_SIZE = 25

/** The two kinds of speaker of the form, in the order shown. */
export const SPEAKER_KINDS: readonly { value: SpeakerKind; label: string; id: string }[] = [
  { value: 'new', label: 'New', id: 'rdoSpeakerKindNew' },
  { value: 'existing', label: 'Existing User', id: 'rdoSpeakerKindExisting' },
]

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The address of the speaker list of an event. */
export const speakerListPath = (eventId: number): string => `/speakers?eventId=${String(eventId)}#sectionSpeakers`

/** The edit identity of the router state, or `undefined` when the state holds no valid event (a page opened without the list). */
export const toSpeakerFormState = (state: unknown): SpeakerFormState | undefined => {
  const value = state as Partial<SpeakerFormState> | null | undefined
  const eventId = toPositiveInt(idToText(value?.eventId))
  if (eventId === undefined) return undefined
  return { eventId, id: toPositiveInt(idToText(value?.id)) }
}

/** The query of the speaker list from the event and the table state (sort keys `name`, `email`). */
export const toSpeakerQuery = (eventId: number | undefined, state: TableState): SpeakerQuery => ({
  eventId: eventId ?? 0,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the "Existing User" picker: the typed text, the first page. */
export const toExistingUserQuery = (eventId: number, search: string): ExistingUserQuery => ({
  eventId,
  pageNumber: 1,
  pageSize: SPEAKER_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toSpeakerEventPickQuery = (search: string): SpeakerEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: SPEAKER_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toSpeakerEventOptions = (items: readonly SpeakerEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/**
 * The users of the search as options of a select: a user who is already a speaker of the event is disabled (the API would answer 409), except
 * the user of the speaker being edited, who is listed first when the search does not hold it, so the select can always show the chosen name.
 */
export const toExistingUserOptions = (items: readonly ExistingUser[] | undefined, speaker?: Speaker): Option[] => {
  const ownUserId = speaker?.userId ?? undefined
  const options = (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name, description: item.email, disabled: item.isSpeaker && item.id !== ownUserId }))
  const missing = speaker !== undefined && ownUserId !== undefined && !options.some((option) => option.value === idToText(ownUserId))
  return missing ? [{ value: idToText(ownUserId), label: speakerName(speaker), description: speaker.email, disabled: false }, ...options] : options
}

/** The name of a speaker as one text (`Ann Alpha`). */
export const speakerName = (speaker: Pick<Speaker, 'firstName' | 'lastName'>): string => `${speaker.firstName} ${speaker.lastName}`.trim()

/** The longest profile text a speaker card shows; the whole profile is on the edit page. */
const PROFILE_EXCERPT_LENGTH = 120

/** The profile of a speaker for a card: the first 120 characters, with an ellipsis when it is longer; empty when the speaker has none. */
export const profileExcerpt = (profile: string | null): string => {
  const text = (profile ?? '').trim()
  return text.length > PROFILE_EXCERPT_LENGTH ? `${text.slice(0, PROFILE_EXCERPT_LENGTH).trimEnd()}...` : text
}

/** A new form: a typed speaker, nothing filled. */
export const emptySpeaker = (): SpeakerFormValues => ({ kind: 'new', userId: '', firstName: '', lastName: '', email: '', jobTitle: '', organization: '', profile: '' })

/** Fills the edit form from the API speaker. */
export const toFormValues = (speaker: Speaker): SpeakerFormValues => ({
  kind: speaker.isExistingUser ? 'existing' : 'new',
  userId: idToText(speaker.userId),
  firstName: speaker.firstName,
  lastName: speaker.lastName,
  email: speaker.email,
  jobTitle: speaker.jobTitle ?? '',
  organization: speaker.organization ?? '',
  profile: speaker.profile ?? '',
})

/** The body of an add or an update: an "Existing User" sends the user and empty names (the API copies them), a "New" speaker the typed ones. */
export const toInput = (values: SpeakerFormValues): SpeakerInput => {
  const existing = values.kind === 'existing'
  return {
    userId: existing ? (toPositiveInt(values.userId) ?? null) : null,
    firstName: existing ? '' : values.firstName.trim(),
    lastName: existing ? '' : values.lastName.trim(),
    email: existing ? '' : values.email.trim(),
    jobTitle: emptyToUndefined(values.jobTitle) ?? null,
    organization: emptyToUndefined(values.organization) ?? null,
    profile: emptyToUndefined(values.profile) ?? null,
  }
}
