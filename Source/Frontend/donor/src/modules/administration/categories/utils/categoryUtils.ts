import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import type { Category, CategoryCreateInput, CategoryFormValues, CategoryStatusInput, CategoryUpdateInput } from '../types/Category.types'

/** The path of the category page (the menu path of "Charitable Organization Donation"). */
export const CATEGORY_PATHS = Object.freeze({ list: '/charitable-organization-donation' } as const)

/** The paged query of a server-bound table (rule F-14); the API sorts by name only, so the sort column is sent as it is. */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The global row has no action (the API refuses a change of it); every row of the organisation, Active or Inactive, can be edited, activated,
 * deactivated and deleted (owner review 2026-12-02). */
export const canChangeCategory = (category: Category): boolean => !category.isGlobal

/** The text of the Status column. */
export const categoryStatusLabel = (category: Category): string => (category.isActive ? 'Active' : 'Inactive')

/** The badge colour of the Status column. */
export const categoryStatusTone = (category: Category): BadgeTone => (category.isActive ? 'success' : 'neutral')

/** The body of an Activate (true) or Deactivate (false). */
export const toStatusInput = (category: Category, isActive: boolean): CategoryStatusInput => ({ categoryId: category.categoryId, isActive })

/** The values of the dialog: empty for an add, the row's name for an edit. */
export const toFormValues = (category: Category | null): CategoryFormValues => ({ categoryName: category?.categoryName ?? '' })

export const toCreateInput = (values: CategoryFormValues): CategoryCreateInput => ({ categoryName: values.categoryName.trim() })

export const toUpdateInput = (categoryId: number, values: CategoryFormValues): CategoryUpdateInput => ({ categoryId, categoryName: values.categoryName.trim() })
