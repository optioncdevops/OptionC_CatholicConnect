import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup list (a category, an issuer, a language, a role, a parish). */
export interface CircularLookup {
  id: number
  name: string
}

/**
 * One row of the grid (`CircularListResult`); `issueDate`, `effectiveDate` and `acknowledgmentDueDate` are `yyyy-MM-dd`, `publishAt` a UTC instant. `acknowledgedCount`
 * and `targetCount` are the parishes that acknowledged a circular that requires it, out of its target parishes.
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
  acknowledgedCount: number
  targetCount: number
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

/** The acknowledgment counts of a circular over its target parishes (Overdue: pending after the due date). */
export interface CircularAcknowledgmentSummary {
  total: number
  acknowledged: number
  pending: number
  overdue: number
}

/** One circular with its audience, its files and (for a manager, when acknowledgment is required) the acknowledgment summary (`CircularDetailResult`). */
export interface CircularDetail {
  item: CircularItem
  parishes: CircularLookup[]
  roles: CircularLookup[]
  files: CircularFile[]
  acknowledgment: CircularAcknowledgmentSummary | null
}

/** The lists of the form and the filters (`CircularOptionsResult`). */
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

/** The query of the grid (`CircularQueryDTO`): `year` the year of the issue date. */
export interface CircularQuery extends PageQuery {
  categoryId?: number
  issuedById?: number
  year?: number
  status?: number
  languageId?: number
  isFeatured?: boolean
}

/** The filters of the grid as the selects keep them (an id text, `''` for every value). */
export interface CircularFilters {
  categoryId: string
  year: string
  status: string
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
  isAcknowledgmentRequired: boolean
  acknowledgmentDueDate: string
  status: string
  publishAt: string
  expiresAt: string
  isFeatured: boolean
  allParishes: boolean
  parishIds: string[]
  roleIds: string[]
}

/** The JSON body of `SaveCircular` (`CircularDTO`). */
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

/** The JSON body of `SupportData/SaveSupportData` (Data Acquisition): a new circular issuer or category of the diocese, by name (the quick add of Issued By and Category). */
export interface CircularSupportDataInput {
  supportDataId: number
  name: string
}

/** The JSON body of `UpdateCircular` (`CircularUpdateDTO`). */
export interface CircularUpdateInput extends CircularInput {
  id: number
}

/** One target parish of the acknowledgment report: `status` 1 Acknowledged, 2 Pending, 3 Overdue; `acknowledgedAt` UTC; `isLate` acknowledged after the due date. */
export interface CircularAcknowledgmentRow {
  parishId: number
  parishName: string
  status: number
  acknowledgedByName: string | null
  acknowledgedAt: string | null
  isLate: boolean
}

/** The query of the report (`CircularAcknowledgmentQueryDTO`): sorted by `parishName` (default) or `acknowledgedAt`, searched by a parish name prefix. */
export interface CircularAcknowledgmentQuery extends PageQuery {
  circularId: number
  status?: number
}

/** The report (`GetAcknowledgmentReport`): the summary counts and one page of target parishes. */
export interface CircularAcknowledgmentReport {
  summary: CircularAcknowledgmentSummary
  page: PagedResult<CircularAcknowledgmentRow>
}
