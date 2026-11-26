import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { virtualStoreService } from '../services/virtualStoreService'
import type {
  StoreCatalogQuery, StoreCategoryInput, StoreCategoryQuery, StoreItemAnnouncement, StoreItemInput, StoreItemMainImageInput, StoreItemQuantitiesInput, StoreItemQuantityInput, StoreItemQuery,
  StoreItemStatusInput, StoreSettingInput,
} from '../types/VirtualStore.types'

/** Query keys of the Virtual Store module; a list key holds the whole query. */
export const virtualStoreKeys = {
  all: ['virtual-store'] as const,
  catalogBanner: ['virtual-store', 'catalog-banner'] as const,
  catalogItems: (query: StoreCatalogQuery) => ['virtual-store', 'catalog-items', query] as const,
  catalogItem: (id: number) => ['virtual-store', 'catalog-item', id] as const,
  catalogHighlights: ['virtual-store', 'catalog-highlights'] as const,
  catalogOptions: ['virtual-store', 'catalog-options'] as const,
  catalogImage: (itemId: number, id: number) => ['virtual-store', 'catalog-image', itemId, id] as const,
  categories: (query: StoreCategoryQuery) => ['virtual-store', 'categories', query] as const,
  items: (query: StoreItemQuery) => ['virtual-store', 'items', query] as const,
  item: (id: number) => ['virtual-store', 'item', id] as const,
  itemOptions: ['virtual-store', 'item-options'] as const,
  overview: ['virtual-store', 'overview'] as const,
  itemImage: (itemId: number, id: number) => ['virtual-store', 'item-image', itemId, id] as const,
  itemHistory: (id: number) => ['virtual-store', 'item-history', id] as const,
  print: (query: StoreItemQuery) => ['virtual-store', 'print', query] as const,
  setting: ['virtual-store', 'setting'] as const,
}

//#region Catalogue (members)

export const useCatalogBanner = () =>
  useQuery({ queryKey: virtualStoreKeys.catalogBanner, queryFn: () => virtualStoreService.catalogBanner(), select: (result) => result.data })

export const useCatalogItems = (query: StoreCatalogQuery, enabled: boolean) =>
  useQuery({ queryKey: virtualStoreKeys.catalogItems(query), queryFn: () => virtualStoreService.catalogItems(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** One item of the catalogue, read every time the details page opens. */
export const useCatalogItem = (id: number | undefined) =>
  useQuery({ queryKey: virtualStoreKeys.catalogItem(id ?? 0), queryFn: () => virtualStoreService.catalogItem(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

export const useCatalogHighlights = (enabled: boolean) =>
  useQuery({ queryKey: virtualStoreKeys.catalogHighlights, queryFn: () => virtualStoreService.catalogHighlights(), select: (result) => result.data, enabled })

export const useCatalogOptions = (enabled: boolean) =>
  useQuery({ queryKey: virtualStoreKeys.catalogOptions, queryFn: () => virtualStoreService.catalogOptions(), select: (result) => result.data, enabled })

/** One photo of the catalogue as a `Blob`; `imageId` is the main photo of a card or one of the gallery. */
export const useCatalogImage = (itemId: number, imageId: number | null) =>
  useQuery({ queryKey: virtualStoreKeys.catalogImage(itemId, imageId ?? 0), queryFn: () => virtualStoreService.catalogImage(itemId, imageId ?? 0), enabled: imageId !== null })

//#endregion

//#region Categories

export const useStoreCategories = (query: StoreCategoryQuery) =>
  useQuery({ queryKey: virtualStoreKeys.categories(query), queryFn: () => virtualStoreService.categories(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** An add (no id) or an update answers with the `ApiResult`; everything refetches. */
export function useSaveStoreCategory() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: StoreCategoryInput): Promise<ApiResult<number | null>> => (input.id === undefined ? virtualStoreService.createCategory(input) : virtualStoreService.updateCategory(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }),
  })
}

export function useDeleteStoreCategory() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => virtualStoreService.removeCategory(id), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

//#endregion

//#region Items

export const useStoreItems = (query: StoreItemQuery) =>
  useQuery({ queryKey: virtualStoreKeys.items(query), queryFn: () => virtualStoreService.items(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One item with its photos and row version, read every time the form opens. */
export const useStoreItem = (id: number | undefined) =>
  useQuery({ queryKey: virtualStoreKeys.item(id ?? 0), queryFn: () => virtualStoreService.item(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

export const useStoreItemOptions = () =>
  useQuery({ queryKey: virtualStoreKeys.itemOptions, queryFn: () => virtualStoreService.itemOptions(), select: (result) => result.data })

/** The figures of the Virtual Store dashboard tab (every change of the module refetches them). */
export const useStoreOverview = () =>
  useQuery({ queryKey: virtualStoreKeys.overview, queryFn: () => virtualStoreService.overview(), select: (result) => result.data })

/** One photo of an item as a `Blob` (the staff endpoint: it also reads a photo of an item that is not published). */
export const useStoreItemImage = (itemId: number, imageId: number | null) =>
  useQuery({ queryKey: virtualStoreKeys.itemImage(itemId, imageId ?? 0), queryFn: () => virtualStoreService.itemImage(itemId, imageId ?? 0), enabled: imageId !== null })

/** The last 20 changes of an item. */
export const useStoreItemHistory = (id: number | undefined) =>
  useQuery({ queryKey: virtualStoreKeys.itemHistory(id ?? 0), queryFn: () => virtualStoreService.itemHistory(id ?? 0), select: (result) => result.data, enabled: id !== undefined })

/** An add (no id) or an update answers with the `ApiResult`; everything refetches. */
export function useSaveStoreItem() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: StoreItemInput): Promise<ApiResult<number | null>> => (input.id === undefined ? virtualStoreService.createItem(input) : virtualStoreService.updateItem(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }),
  })
}

/** Publish, Unpublish, Archive, Restore, Feature or Unfeature one or many items. */
export function useUpdateStoreItemStatus() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreItemStatusInput): Promise<ApiResult<null>> => virtualStoreService.updateItemStatus(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export function useUpdateStoreItemQuantity() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreItemQuantityInput): Promise<ApiResult<null>> => virtualStoreService.updateItemQuantity(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export function useUpdateStoreItemQuantities() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreItemQuantitiesInput): Promise<ApiResult<null>> => virtualStoreService.updateItemQuantities(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export function useUpdateStoreMainImage() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreItemMainImageInput): Promise<ApiResult<null>> => virtualStoreService.updateMainImage(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export function useAddStoreItemImage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ itemId, file }: { itemId: number; file: File }): Promise<ApiResult<number>> => virtualStoreService.addItemImage(itemId, file),
    onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }),
  })
}

export function useRemoveStoreItemImage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ itemId, id }: { itemId: number; id: number }): Promise<ApiResult<null>> => virtualStoreService.removeItemImage(itemId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }),
  })
}

export function useDeleteStoreItem() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => virtualStoreService.removeItem(id), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** The query used as a placeholder while the print page has no list to print (the print is not read then). */
const NO_QUERY: StoreItemQuery = { pageNumber: 1, pageSize: 1 }

/** The print of the list (every row, at most 2,000) for the print page; a refusal (too many rows) is the query's error. */
export const useStoreItemsPrint = (query: StoreItemQuery | undefined) =>
  useQuery({ queryKey: virtualStoreKeys.print(query ?? NO_QUERY), queryFn: () => virtualStoreService.printItems(query ?? NO_QUERY), select: (result) => result.data, enabled: query !== undefined, gcTime: 0, retry: false })

/** The title and text the Announce button hands to the announcement form; the API refuses an item that is not published (409). */
export function useStoreItemAnnouncement() {
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<StoreItemAnnouncement>> => virtualStoreService.itemAnnouncement(id) })
}

/** The `.xlsx` of the list. */
export function useStoreItemsExport() {
  return useMutation({ mutationFn: (query: StoreItemQuery): Promise<Blob> => virtualStoreService.exportItems(query) })
}

//#endregion

//#region Settings

export const useStoreSetting = (enabled: boolean) =>
  useQuery({ queryKey: virtualStoreKeys.setting, queryFn: () => virtualStoreService.setting(), select: (result) => result.data, enabled })

export function useSaveStoreSetting() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreSettingInput): Promise<ApiResult<null>> => virtualStoreService.saveSetting(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

//#endregion
