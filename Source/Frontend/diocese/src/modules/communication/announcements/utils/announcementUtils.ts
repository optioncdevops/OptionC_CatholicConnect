import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import { plainTextToRichText, richTextToPlain } from '@app/utilities/richText'
import { emptyToUndefined, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { Announcement, AnnouncementAudience, AnnouncementDateRange, AnnouncementFormValues, AnnouncementInput, AnnouncementQuery } from '../types/Announcement.types'

/** The page title and toast title of the Announcements screens. */
export const ANNOUNCEMENT_TITLE = 'Announcements'

/** The routes of the Announcements screens (rule F-22): the list (also the menu route that carries the feature right), the add and edit form and the view (the id travels in `location.state`). */
export const ANNOUNCEMENT_PATHS = Object.freeze({ list: '/announcements', add: '/add-announcement', edit: '/edit-announcement', view: '/view-announcement' } as const)

/** The title as shown on the list, the view and the delete dialog: any tags removed and the common entities decoded, as the legacy page shows it (the stored title is unchanged). */
export const displayAnnouncementTitle = (title: string | null | undefined): string => richTextToPlain(title)

/** The range the list asks for when the filter is All: the widest dates a form takes (1900 to 2100), so every announcement is listed (the API reads no range as "current only"). */
export const ANNOUNCEMENT_ALL_RANGE: AnnouncementDateRange = Object.freeze({ from: '1900-01-01', to: '2100-12-31' })

/** The range the list query sends for a filter's dates: All (no dates) becomes the widest range. */
export const toAnnouncementRange = (range: AnnouncementDateRange): AnnouncementDateRange => (range.from === '' && range.to === '' ? ANNOUNCEMENT_ALL_RANGE : range)

/** The table state the list opens with: the first page, latest start date first. */
export const INITIAL_ANNOUNCEMENT_TABLE_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'dateFrom', desc: true }] }

/** The id an edit screen received in `location.state` (`navigate(path, { state: { id } })`), or `undefined` when there is none or it is not a positive whole number. */
export const announcementIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The list query from the table state and the applied range of the previous announcements (`undefined` for the current announcements): the page, the sort, the search and the two dates. */
export const toAnnouncementQuery = (state: TableState, range: AnnouncementDateRange | undefined): AnnouncementQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  fromDate: range?.from,
  toDate: range?.to,
})

/** The Post To value of the special audience "All" (every user of the diocese): posting to it asks first. */
export const ANNOUNCEMENT_AUDIENCE_ALL = '-1'

/** True when the chosen audiences include "All". */
export const postsToEveryone = (audienceIds: string[]): boolean => audienceIds.includes(ANNOUNCEMENT_AUDIENCE_ALL)

/** The names of the chosen audiences for the preview ("All, Parish"), in the order of the options. */
export const audienceNames = (audiences: AnnouncementAudience[], audienceIds: string[]): string => audiences.filter((audience) => audienceIds.includes(String(audience.id))).map((audience) => audience.name).join(', ')

/** The options of the Post To select: the value is the audience id as text (a role is positive, a special audience negative). */
export const toAudienceOptions = (audiences: AnnouncementAudience[]) => audiences.map((audience) => ({ value: String(audience.id), label: audience.name }))

/** A new announcement form: starting today, no end, no audience, empty texts. */
export const emptyAnnouncement = (): AnnouncementFormValues => ({ title: '', content: '', dateFrom: todayIsoDate(), dateTo: '', audienceIds: [] })

/** Fills the edit form from the API record: the dates `yyyy-MM-dd` (no end is an empty field), the audiences as the ids of the options and the text as HTML (a text saved as plain text keeps its lines as paragraphs). */
export const toAnnouncementFormValues = (announcement: Announcement): AnnouncementFormValues => ({
  title: announcement.title,
  content: plainTextToRichText(announcement.content),
  dateFrom: isoDatePart(announcement.dateFrom),
  dateTo: isoDatePart(announcement.dateTo),
  audienceIds: announcement.audiences.map((audience) => String(audience.id)),
})

/** The body of an add or update call: the texts trimmed, an empty Date To becomes `null`, the audience ids become numbers. */
export const toAnnouncementInput = (values: AnnouncementFormValues): AnnouncementInput => ({
  title: values.title.trim(),
  content: values.content.trim(),
  dateFrom: values.dateFrom,
  dateTo: emptyToUndefined(values.dateTo) ?? null,
  audienceIds: values.audienceIds.map((id) => toNumberOrUndefined(id)).filter((id): id is number => id !== undefined),
})
