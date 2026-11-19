import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** One page of the photos of an event with the event header the page needs (`PhotoGallery/GetPhotos`). */
export interface EventPhotoPage extends PagedResult<EventPhoto> {
  eventName: string
  /** True when the event is Completed: every write is refused (409), the gallery is read only. */
  isCompleted: boolean
  /** False when the Photo Gallery module is switched off in the Event Settings of the event: every write is refused (409), the gallery is read only. */
  isModuleEnabled: boolean
  totalPages: number
}

/** A photo of an event (`Event.EventPhoto`). */
export interface EventPhoto {
  id: number
  /** The stored file name (a cache key, never a URL). */
  fileName: string
  /** When it was uploaded (UTC, without a zone suffix). */
  createdAt: string
}

/** The query of the photo list: the event and the page; newest first unless `sortBy=createdAt&sortDescending=false` (oldest first). No search. */
export interface EventPhotoQuery extends PageQuery {
  eventId: number
}

/** The two orders of the gallery. */
export type PhotoOrder = 'newest' | 'oldest'

/** The page and the order of the gallery the page keeps. */
export interface PhotoGalleryState {
  pageIndex: number
  pageSize: number
  order: PhotoOrder
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface PhotoEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface PhotoEventPickQuery extends PageQuery {
  tab: 0
}
