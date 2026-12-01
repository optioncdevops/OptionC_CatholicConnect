import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { emptyToUndefined, idToText, toPascalCase, toPositiveInt } from '@app/utilities/valueConvert'
import type { BadgeChoice, BadgeEventPick, BadgeEventPickQuery, BadgeFormState, BadgePeopleQuery, BadgePerson, BadgeRoleFilter, BadgeTemplate, BadgeTemplateFormValues, BadgeTemplateInput } from '../types/Badge.types'
import { BADGE_ALIGNMENT, BADGE_DEFAULT_COLOR, BADGE_DEFAULT_FONT_SIZE, BADGE_FIELD_LIMITS, BADGE_PLACEHOLDERS } from '../validators/Badge.validator'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const BADGE_PICK_PAGE_SIZE = 25

/** How long the object URL of an opened document stays valid: the new tab has loaded it long before. */
const DOCUMENT_URL_LIFETIME_MS = 60_000

/** The role filter of the people table, in the order shown. */
export const BADGE_ROLE_FILTERS: Option<BadgeRoleFilter>[] = [
  { value: 'all', label: 'All', id: 'filterBadgeRoleAll' },
  { value: 'participants', label: 'Participants', id: 'filterBadgeRoleParticipants' },
  { value: 'speakers', label: 'Speakers', id: 'filterBadgeRoleSpeakers' },
]

/** The alignment choice of the form, in the order shown. */
export const BADGE_ALIGNMENT_CHOICES: readonly BadgeChoice[] = [
  { value: BADGE_ALIGNMENT.left, label: 'Left', id: 'rdoBadgeAlignmentLeft' },
  { value: BADGE_ALIGNMENT.center, label: 'Center', id: 'rdoBadgeAlignmentCenter' },
  { value: BADGE_ALIGNMENT.right, label: 'Right', id: 'rdoBadgeAlignmentRight' },
]

/** The role number of the API for a filter: `0` all, `1` participants, `2` speakers. */
export const roleOfFilter = (filter: BadgeRoleFilter): number => (filter === 'participants' ? 1 : filter === 'speakers' ? 2 : 0)

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The address of the print page of an event. */
export const badgeListPath = (eventId: number): string => `/badges?eventId=${String(eventId)}#sectionBadges`

/** The address of the template list of an event. */
export const badgeTemplatesPath = (eventId: number): string => `/badge-templates?eventId=${String(eventId)}`

/** The event of the router state, or `undefined` when the state holds no valid event (a page opened without the list). */
export const toBadgeFormState = (state: unknown): BadgeFormState | undefined => {
  const value = state as Partial<BadgeFormState> | null | undefined
  const eventId = toPositiveInt(idToText(value?.eventId))
  return eventId === undefined ? undefined : { eventId }
}

/** The query of the people list from the event, the role filter and the table state (sort keys `name`, `role`). */
export const toBadgePeopleQuery = (eventId: number | undefined, filter: BadgeRoleFilter, state: TableState): BadgePeopleQuery => ({
  eventId: eventId ?? 0,
  role: roleOfFilter(filter),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toBadgeEventPickQuery = (search: string, tab: 0 | 1 = 0): BadgeEventPickQuery => ({
  tab,
  pageNumber: 1,
  pageSize: BADGE_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toBadgeEventOptions = (items: readonly BadgeEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The templates as the options of the template select (the id as text); a system template says so. */
export const toBadgeTemplateOptions = (items: readonly BadgeTemplate[] | undefined): Option[] =>
  (items ?? []).map((item) => ({ value: idToText(item.id), label: item.isSystem ? `${item.title} (System)` : item.title }))

/**
 * The keys chosen across pages after the table reported the selected rows of the page on screen: the keys of the other pages stay, the keys of this
 * page become exactly the reported ones. A key is kept once.
 */
export const mergeSelection = (current: readonly string[], pageItems: readonly BadgePerson[], selectedRows: readonly BadgePerson[]): string[] => {
  const onPage = new Set(pageItems.map((item) => item.key))
  const merged = new Set(current.filter((key) => !onPage.has(key)))
  for (const row of selectedRows) merged.add(row.key)
  return [...merged]
}

/** A new form: black text, size 24, centred, no image. */
export const emptyBadgeTemplate = (): BadgeTemplateFormValues => ({
  title: '',
  bodyText: '',
  textColor: BADGE_DEFAULT_COLOR,
  fontSize: BADGE_DEFAULT_FONT_SIZE,
  alignment: BADGE_ALIGNMENT.center,
  image: [],
})

/** The body of a save; the title and the text are trimmed, the colour is sent in lower case, the image only when one was chosen. */
export const toTemplateInput = (values: BadgeTemplateFormValues): BadgeTemplateInput => ({
  title: values.title.trim(),
  bodyText: values.bodyText.trim(),
  textColor: values.textColor.toLowerCase(),
  fontSize: values.fontSize ?? BADGE_DEFAULT_FONT_SIZE,
  alignment: toPositiveInt(values.alignment) ?? 2,
  image: values.image[0],
})

/** True when the badge text has text but none of the placeholders the API replaces: every badge would print the same text, whoever it is for. */
export const lacksPlaceholder = (text: string): boolean => text.trim() !== '' && !BADGE_PLACEHOLDERS.some((placeholder) => text.toUpperCase().includes(placeholder))

/** The text with the placeholder added at the end; the text is left as it is when the placeholder would not fit in the limit. */
export const appendPlaceholder = (text: string, placeholder: string): string =>
  text.length + placeholder.length > BADGE_FIELD_LIMITS.bodyText ? text : `${text}${placeholder}`

/** The id of the button that inserts a placeholder (`[NAME]` becomes `btnInsertName`). */
export const placeholderButtonId = (placeholder: string): string => `btnInsert${toPascalCase(placeholder)}`

/**
 * Opens a document the API sent (a blob of `text/html`) in a new browser tab, where the person uses the browser's Print; the document is never put in
 * the page. The shared `openInNewTab` refuses a `blob:` address, so the link is built here the same way (new tab, `noopener`, `noreferrer`); the object
 * URL is revoked a minute later.
 */
export const openBadgeDocument = (file: Blob): void => {
  const url = URL.createObjectURL(file)
  const link = document.createElement('a')
  link.href = url
  link.target = '_blank'
  link.rel = 'noopener noreferrer'
  document.body.appendChild(link)
  link.click()
  link.remove()
  globalThis.setTimeout(() => { URL.revokeObjectURL(url) }, DOCUMENT_URL_LIFETIME_MS)
}
