import type { TableState } from '@app/components/dataTable'
import { isoDatePart, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, intToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { Announcement, AnnouncementFormValues, AnnouncementInput, AnnouncementLookup, AnnouncementQuery, AnnouncementUpdateInput } from '../types/Announcement.types'

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined`. */
export const announcementIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid: the table state and, when both dates are chosen, the range of the previous announcements. */
export const toAnnouncementQuery = (state: TableState, range: { from: string; to: string } | undefined): AnnouncementQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  fromDate: range && range.from !== '' && range.to !== '' ? range.from : undefined,
  toDate: range && range.from !== '' && range.to !== '' ? range.to : undefined,
})

/** The options of the Post To select. The audience ids may be negative (All -1, Family Head -4, Ministries Head -6). */
export const audienceOptions = (items: AnnouncementLookup[]) => items.map((item) => ({ value: intToText(item.id), label: item.name }))

/** A new form. */
export const emptyAnnouncement = (): AnnouncementFormValues => ({ audienceIds: [], title: '', dateFrom: '', dateTo: '', content: '' })

/** A new form filled with the title and the text another page handed over in `location.state` (`{ title, content }`, the Announce button of the Parish Store); a missing or other state gives the empty form. */
export const announcementPrefillFromState = (state: unknown): AnnouncementFormValues => {
  if (typeof state !== 'object' || state === null) return emptyAnnouncement()
  const title = 'title' in state && typeof state.title === 'string' ? state.title : ''
  const content = 'content' in state && typeof state.content === 'string' ? state.content : ''
  return { ...emptyAnnouncement(), title, content }
}

/** Fills the edit form from the API row. */
export const toAnnouncementFormValues = (announcement: Announcement): AnnouncementFormValues => ({
  audienceIds: announcement.audiences.map((audience) => intToText(audience.id)),
  title: announcement.title,
  dateFrom: isoDatePart(announcement.dateFrom),
  dateTo: isoDatePart(announcement.dateTo),
  content: announcement.content,
})

/** The JSON body of an add. */
export const toAnnouncementInput = (v: AnnouncementFormValues): AnnouncementInput => ({
  title: v.title.trim(),
  content: v.content.trim(),
  dateFrom: v.dateFrom,
  dateTo: emptyToUndefined(v.dateTo),
  audienceIds: v.audienceIds.map((id) => toNumberOrUndefined(id)).filter((id): id is number => id !== undefined && id !== 0),
})

/** The JSON body of an update. */
export const toAnnouncementUpdateInput = (id: number, v: AnnouncementFormValues): AnnouncementUpdateInput => ({ ...toAnnouncementInput(v), id })

/** The longest range of the previous announcements in days after the From date (the API allows a 366-day range: From and To included). */
export const ANNOUNCEMENT_RANGE_MAX_DAYS = 365

/** The range the Previous Announcements switch starts with: the longest range that ends today, so the list changes at once. */
export const previousAnnouncementRange = (): { from: string; to: string } => {
  const to = todayIsoDate()
  return { from: shiftIsoDate(to, 0, -ANNOUNCEMENT_RANGE_MAX_DAYS), to }
}

/** The range with To pulled back to From plus the maximum, when both dates are chosen and To lies further out. */
export const clampAnnouncementRange = (range: { from: string; to: string }): { from: string; to: string } => {
  if (range.from === '' || range.to === '') return range
  const last = shiftIsoDate(range.from, 0, ANNOUNCEMENT_RANGE_MAX_DAYS)
  return last !== '' && range.to > last ? { ...range, to: last } : range
}
