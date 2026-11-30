import type { Option } from '@app/components/form'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { EventPhotoQuery, PhotoEventPick, PhotoEventPickQuery, PhotoGalleryState, PhotoOrder } from '../types/PhotoGallery.types'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const PHOTO_PICK_PAGE_SIZE = 25

/** The sort key of the API for the upload time. */
const CREATED_AT = 'createdAt'

/** The gallery when it opens: the first page of 10, newest first. */
export const INITIAL_GALLERY_STATE: PhotoGalleryState = { pageIndex: 0, pageSize: 10, order: 'newest' }

/** The two orders of the gallery, in the order shown. */
export const PHOTO_ORDERS: readonly { value: PhotoOrder; label: string; id: string }[] = [
  { value: 'newest', label: 'Newest First', id: 'rdoPhotoOrderNewest' },
  { value: 'oldest', label: 'Oldest First', id: 'rdoPhotoOrderOldest' },
]

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The query of the photo list from the event and the gallery state: newest first is the API default, oldest first is `createdAt` ascending. */
export const toPhotoQuery = (eventId: number | undefined, state: PhotoGalleryState): EventPhotoQuery => ({
  eventId: eventId ?? 0,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  sortBy: CREATED_AT,
  sortDescending: state.order === 'newest',
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toPhotoEventPickQuery = (search: string): PhotoEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: PHOTO_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toPhotoEventOptions = (items: readonly PhotoEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))
