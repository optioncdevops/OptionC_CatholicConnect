import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Category, CategoryCreateInput, CategoryFormValues, CategoryUpdateInput } from '../types/Category.types'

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

/** The legacy grid rule: the global row and a deleted row have no Edit or Delete (the API refuses them too). */
export const canChangeCategory = (category: Category): boolean => !category.isGlobal && !category.isDeleted

/** The name as the list shows it: a deleted row gets " *" after the name (legacy grid). */
export const categoryDisplayName = (category: Category): string => (category.isDeleted ? `${category.categoryName} *` : category.categoryName)

/** The values of the dialog: empty for an add, the row's name for an edit. */
export const toFormValues = (category: Category | null): CategoryFormValues => ({ categoryName: category?.categoryName ?? '' })

export const toCreateInput = (values: CategoryFormValues): CategoryCreateInput => ({ categoryName: values.categoryName.trim() })

export const toUpdateInput = (categoryId: number, values: CategoryFormValues): CategoryUpdateInput => ({ categoryId, categoryName: values.categoryName.trim() })
