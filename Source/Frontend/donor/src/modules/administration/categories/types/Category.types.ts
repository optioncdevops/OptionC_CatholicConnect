import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * A not-deleted category of the organisation or the global one (`Category/GetList`, `Category/GetById`); the global row ("General") is read-only.
 * `isActive` is the status: false = Inactive (still listed and editable, left out of the pickers), true = Active.
 */
export interface Category {
  categoryId: number
  categoryName: string
  isActive: boolean
  isGlobal: boolean
}

/** The query of the category list: the paged query (every category is listed with its status). */
export type CategoryListQuery = PageQuery

/** The body of `Category/ChangeStatus` (Activate / Deactivate). */
export interface CategoryStatusInput {
  categoryId: number
  isActive: boolean
}

/** An entry of `Category/GetPicker`: the organisation's and the global rows, Active and not deleted. */
export interface CategoryPickerItem {
  categoryId: number
  categoryName: string
  isGlobal: boolean
}

/** The body of `Category/Create`. */
export interface CategoryCreateInput {
  categoryName: string
}

/** The body of `Category/Update`. */
export interface CategoryUpdateInput extends CategoryCreateInput {
  categoryId: number
}

/** The answer of `Category/Create`. */
export interface CategoryCreated {
  outcome: number
  categoryId: number
}

/** The values of the category dialog. */
export interface CategoryFormValues {
  categoryName: string
}
