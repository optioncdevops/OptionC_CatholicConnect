import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { categoryService } from '../services/categoryService'
import type { CategoryCreateInput, CategoryCreated, CategoryListQuery, CategoryStatusInput, CategoryUpdateInput } from '../types/Category.types'

/** Query keys of the category module: one place, so a mutation invalidates exactly what it changed. */
export const categoryKeys = {
  all: ['categories'] as const,
  list: (query: CategoryListQuery) => ['categories', 'list', query] as const,
}

/** The category list (paged and searched on the server); the previous page stays while the next loads. */
export const useCategoryList = (query: CategoryListQuery) =>
  useQuery({ queryKey: categoryKeys.list(query), queryFn: () => categoryService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Every mutation of the module refetches the category queries it may have changed. */
function useCategoryMutation<TInput, TResult>(mutationFn: (input: TInput) => Promise<ApiResult<TResult>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn, onSuccess: () => client.invalidateQueries({ queryKey: categoryKeys.all }) })
}

export const useCreateCategory = () => useCategoryMutation((input: CategoryCreateInput): Promise<ApiResult<CategoryCreated>> => categoryService.create(input))
export const useUpdateCategory = () => useCategoryMutation((input: CategoryUpdateInput) => categoryService.update(input))
export const useChangeCategoryStatus = () => useCategoryMutation((input: CategoryStatusInput) => categoryService.changeStatus(input))
export const useDeleteCategory = () => useCategoryMutation((categoryId: number) => categoryService.remove(categoryId))
