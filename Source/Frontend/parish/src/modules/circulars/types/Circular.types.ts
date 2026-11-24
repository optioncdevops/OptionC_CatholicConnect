import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup list (a category, an issuer, a language, a role, a parish). */
export interface CircularLookup {
  id: number
  name: string
}

/**
 * One row of the grid (`CircularListResult`); `issueDate`, `effectiveDate` and `acknowledgmentDueDate` are `yyyy-MM-dd`, `publishAt` a UTC instant. `acknowledgedAt` is
 * this parish's acknowledgment of a diocese circular (UTC), or null.
 */
export interface CircularRow {
  id: number
  circularNumber: string
  title: string
  categoryName: string
  issuedByName: string
  languageName: string | null
  issueDate: string
  effectiveDate: string | null
  status: number
  publishAt: string
  isFeatured: boolean
  isDiocese: boolean
  isEditable: boolean
  isSuperseded: boolean
  isAcknowledgmentRequired: boolean
  acknowledgmentDueDate: string | null
  acknowledgedAt: string | null
  /** This parish's acknowledgment as the server decides it: 0 none needed, 1 Acknowledged, 2 Pending, 3 Overdue (pending after the due date). */
  acknowledgmentStatus: number
}

/** The circular itself (the first result set of `GetCircularById`). */
export interface CircularItem {
  id: number
  parishId: number | null
  circularNumber: string
  title: string
  issueDate: string
  issuedById: number
  issuedByName: string
  categoryId: number
  categoryName: string
  languageId: number | null
  languageName: string | null
  shortDescription: string
  content: string | null
  effectiveDate: string | null
  readOutInstruction: string | null
  isAcknowledgmentRequired: boolean
  acknowledgmentDueDate: string | null
  supersedesId: number | null
  supersedesNumber: string | null
  supersededById: number | null
  supersededByNumber: string | null
  status: number
  publishAt: string
  expiresAt: string | null
  isFeatured: boolean
  allParishes: boolean
  isEditable: boolean
  isDiocese: boolean
  hasFile: boolean
}

/** A file of a circular: kind 2 the circular file (one PDF), kind 1 an attachment. */
export interface CircularFile {
  id: number
  kind: number
  originalName: string
  contentType: string
  sizeBytes: number
}

/** This parish's acknowledgment of a diocese circular (`acknowledgedAt` UTC). */
export interface CircularOwnAcknowledgment {
  acknowledgedAt: string
  acknowledgedByName: string
}

/** One circular with its audience, its files and this parish's acknowledgment (`CircularDetailResult`). */
export interface CircularDetail {
  item: CircularItem
  parishes: CircularLookup[]
  roles: CircularLookup[]
  files: CircularFile[]
  acknowledgment: CircularOwnAcknowledgment | null
}

/** The lists of the form and the filters (`CircularOptionsResult`); the parishes are empty in the Parish portal. */
export interface CircularOptions {
  categories: CircularLookup[]
  issuers: CircularLookup[]
  languages: CircularLookup[]
  roles: CircularLookup[]
  parishes: CircularLookup[]
}

/** An earlier circular of the same owner that the circular may supersede (`GetSupersedeOptions`). */
export interface CircularSupersedeOption {
  id: number
  circularNumber: string
  title: string
  issueDate: string
}

/** The query of `GetSupersedeOptions`: a number or title prefix and the circular being edited (left out of the answer). */
export interface CircularSupersedeQuery {
  search?: string
  excludeId?: number
}

/**
 * The query of the grid (`CircularQueryDTO`): `year` the year of the issue date, `source` 0 all, 1 the parish's own, 2 the diocese's, `pendingAcknowledgment` the diocese
 * circulars this parish still has to acknowledge.
 */
export interface CircularQuery extends PageQuery {
  categoryId?: number
  issuedById?: number
  year?: number
  status?: number
  languageId?: number
  isFeatured?: boolean
  source?: number
  pendingAcknowledgment?: boolean
}

/** The filters of the grid as the selects keep them (an id text, `''` for every value). */
export interface CircularFilters {
  categoryId: string
  issuedById: string
  year: string
  status: string
  languageId: string
  featured: string
  source: string
  pendingAcknowledgment: boolean
}

/** The body of `SetCircularStatus`: 2 republish, 3 withdraw. */
export interface CircularStatusInput {
  id: number
  status: number
}

/** The values of the form; the dates are `yyyy-MM-dd`, `publishAt` and `expiresAt` the local `yyyy-MM-ddTHH:mm` of the date-time fields. */
export interface CircularFormValues {
  circularNumber: string
  title: string
  issueDate: string
  issuedById: string
  categoryId: string
  languageId: string
  shortDescription: string
  content: string
  effectiveDate: string
  readOutInstruction: string
  supersedesId: string
  status: string
  publishAt: string
  expiresAt: string
  isFeatured: boolean
  roleIds: string[]
}

/** The JSON body of `SaveCircular` (`CircularDTO`); a parish circular has no acknowledgment and the Parish API ignores `allParishes` and `parishIds`. */
export interface CircularInput {
  circularNumber: string | null
  title: string
  issueDate: string
  issuedById: number
  categoryId: number
  languageId: number | null
  shortDescription: string
  content: string | null
  effectiveDate: string | null
  readOutInstruction: string | null
  isAcknowledgmentRequired: boolean
  acknowledgmentDueDate: string | null
  supersedesId: number | null
  status: number
  publishAt: string
  expiresAt: string | null
  isFeatured: boolean
  allParishes: boolean
  parishIds: number[]
  roleIds: number[]
}

/** The JSON body of `UpdateCircular` (`CircularUpdateDTO`). */
export interface CircularUpdateInput extends CircularInput {
  id: number
}
