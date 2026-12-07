import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Category, CategoryCreateInput, CategoryCreated, CategoryListQuery, CategoryPickerItem, CategoryStatusInput, CategoryUpdateInput } from '../types/Category.types'

const route = (action: string) => apiPath('donor', 'Category', action)

/**
 * The donation categories of the signed-in Admin's organisation and the global "General" (Donor API, `CategoryController`, Admin only; the
 * organisation is the token's). The list is paged, searched (anywhere in the name) and sorted by name on the server (rule F-14), every not-deleted
 * category with its status; ids travel in the query string of GET and DELETE. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const categoryService = {
  list: async (query: CategoryListQuery): Promise<ApiResult<PagedResult<Category>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Category>>>(route('GetList'), { params: query })),

  get: async (categoryId: number): Promise<ApiResult<Category>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Category>>(route('GetById'), { params: { categoryId } })),

  create: async (input: CategoryCreateInput): Promise<ApiResult<CategoryCreated>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<CategoryCreated>>(route('Create'), input)),

  update: async (input: CategoryUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('Update'), input)),

  /** Activates or deactivates a category (an Inactive one stays on the list and leaves the pickers; donations keep the id and show the name). */
  changeStatus: async (input: CategoryStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ChangeStatus'), input)),

  /** Deletes a category (soft): it leaves the list and the pickers; donations keep the id and show the name. */
  remove: async (categoryId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('Delete'), { params: { categoryId } })),

  /** The organisation's and the global categories, Active and not deleted, by name, returned whole (the donation screens' picker). */
  picker: async (): Promise<ApiResult<CategoryPickerItem[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CategoryPickerItem[]>>(route('GetPicker'))),
}
