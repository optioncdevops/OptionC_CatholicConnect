import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup list (a card type or a role). */
export interface ConnectCardLookup {
  id: number
  name: string
}

/** One row of the grid (`ConnectCardListResult`). */
export interface ConnectCardRow {
  id: number
  typeId: number
  typeName: string
  name: string
  dateFrom: string
  dateTo: string
  link: string | null
  hasBackground: boolean
  canEdit: boolean
  showTo: string | null
}

/** One gallery image (`ConnectCardImageResult`). */
export interface ConnectCardImage {
  id: number
  originalFileName: string
  sizeBytes: number
}

/** One card (`ConnectCardResult`). */
export interface ConnectCard {
  id: number
  typeId: number
  typeName: string
  name: string
  dateFrom: string
  dateTo: string
  link: string | null
  content: string | null
  footer: string | null
  backgroundOriginalName: string | null
  hasBackground: boolean
  canEdit: boolean
  audiences: ConnectCardLookup[]
  images: ConnectCardImage[]
}

/** The lists of the form: the card types and the roles a parish may address. */
export interface ConnectCardOptions {
  types: ConnectCardLookup[]
  roles: ConnectCardLookup[]
}

/** The query of the grid: the page and an optional card type. */
export interface ConnectCardQuery extends PageQuery {
  typeId?: number
}

/** The values of the form; `background` holds a chosen image (none on an edit keeps the current one). */
export interface ConnectCardFormValues {
  typeId: string
  name: string
  roleIds: string[]
  dateFrom: string
  dateTo: string
  link: string
  content: string
  footer: string
  background: File[]
  removeBackground: boolean
}

/** The multipart fields of `SaveConnectCard` / `UpdateConnectCard`. */
export interface ConnectCardInput {
  id?: number
  typeId?: number
  name: string
  dateFrom: string
  dateTo: string
  link?: string
  content?: string
  footer?: string
  roleIds: number[]
  background?: File
  removeBackground?: boolean
}