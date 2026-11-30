import type { PageQuery } from '@app/api/unwrapEnvelope'

/** A category of the organisation or the global one (`Category/GetList`, `Category/GetById`); the global row ("General") is read-only. */
export interface Category {
  categoryId: number
  categoryName: string
  isDeleted: boolean
  isGlobal: boolean
}

/** The query of the category list: the paged query plus whether the deleted rows are listed. */
export interface CategoryListQuery extends PageQuery {
  includeDeleted: boolean
}

/** An entry of `Category/GetPicker`: the organisation's and the global rows, not deleted. */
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
