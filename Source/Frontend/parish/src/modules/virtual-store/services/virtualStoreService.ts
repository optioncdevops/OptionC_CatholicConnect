import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  StoreCatalogBanner, StoreCatalogCategory, StoreCatalogHighlights, StoreCatalogItem, StoreCatalogItemDetail, StoreCatalogQuery, StoreCategory, StoreCategoryInput, StoreCategoryQuery, StoreUnit, StoreUnitInput, StoreUnitQuery,
  StoreItem, StoreItemAnnouncement, StoreItemHistory, StoreItemInput, StoreItemMainImageInput, StoreItemOptions, StoreItemPrint, StoreItemQuantitiesInput, StoreItemQuantityInput, StoreItemQuery,
  StoreItemRow, StoreItemStatusInput, StoreOverview, StoreSetting, StoreSettingInput, StoreBulkAdjustmentInput, StoreInventoryPrint, StoreLowStockQuery, StoreMovementReport,
  StoreMovementReportQuery, StoreReversalInput, StoreStockBalanceQuery, StoreStockBalanceRow, StoreBulkStockInInput, StoreStockItemOption, StoreStockItemOptionsQuery, StoreStockMovement,
  StoreStockMovementQuery, StoreStockPost, StoreStockSummary,
} from '../types/VirtualStore.types'

const categoryRoute = (action: string) => apiPath('parish', 'StoreCategory', action)
const unitRoute = (action: string) => apiPath('parish', 'StoreUnit', action)
const itemRoute = (action: string) => apiPath('parish', 'StoreItem', action)
const catalogRoute = (action: string) => apiPath('parish', 'StoreCatalog', action)
const settingRoute = (action: string) => apiPath('parish', 'StoreSetting', action)
const inventoryRoute = (action: string) => apiPath('parish', 'StoreInventory', action)

/**
 * The Parish Store (Parish API; menu feature 117, the settings feature 118): `StoreCategoryController` and `StoreItemController` for the staff (Read/Write),
 * `StoreCatalogController` for everyone with the right (Read Only is enough: the Member), `StoreSettingController` for the Store Settings tab. The parish and the
 * user are the token's, never sent. Every list is bound on the server; the photos are read back through the API; a print answers every row (at most 2,000) and an
 * export the `.xlsx` file (at most 20,000 rows).
 */
export const virtualStoreService = {
  //#region Catalogue (members)
  catalogBanner: async (): Promise<ApiResult<StoreCatalogBanner>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreCatalogBanner>>(catalogRoute('GetCatalogBanner'))),

  catalogItems: async (query: StoreCatalogQuery): Promise<ApiResult<PagedResult<StoreCatalogItem>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreCatalogItem>>>(catalogRoute('GetCatalogItems'), { params: query })),

  catalogItem: async (id: number): Promise<ApiResult<StoreCatalogItemDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreCatalogItemDetail>>(catalogRoute('GetCatalogItem'), { params: { id } })),

  catalogHighlights: async (): Promise<ApiResult<StoreCatalogHighlights>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreCatalogHighlights>>(catalogRoute('GetCatalogHighlights'))),

  catalogOptions: async (): Promise<ApiResult<StoreCatalogCategory[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreCatalogCategory[]>>(catalogRoute('GetCatalogOptions'))),

  catalogImage: async (itemId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(catalogRoute('GetCatalogImage'), { params: { itemId, id }, responseType: 'blob' }),
  //#endregion

  //#region Units
  units: async (query: StoreUnitQuery): Promise<ApiResult<PagedResult<StoreUnit>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreUnit>>>(unitRoute('GetStoreUnits'), { params: query })),

  createUnit: async (input: StoreUnitInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(unitRoute('SaveStoreUnit'), input)),

  updateUnit: async (input: StoreUnitInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(unitRoute('UpdateStoreUnit'), input)),

  removeUnit: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(unitRoute('DeleteStoreUnit'), { params: { id } })),
  //#endregion

  //#region Categories
  categories: async (query: StoreCategoryQuery): Promise<ApiResult<PagedResult<StoreCategory>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreCategory>>>(categoryRoute('GetStoreCategories'), { params: query })),

  createCategory: async (input: StoreCategoryInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(categoryRoute('SaveStoreCategory'), input)),

  updateCategory: async (input: StoreCategoryInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(categoryRoute('UpdateStoreCategory'), input)),

  removeCategory: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(categoryRoute('DeleteStoreCategory'), { params: { id } })),
  //#endregion

  //#region Items
  items: async (query: StoreItemQuery): Promise<ApiResult<PagedResult<StoreItemRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreItemRow>>>(itemRoute('GetStoreItems'), { params: query })),

  item: async (id: number): Promise<ApiResult<StoreItem>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreItem>>(itemRoute('GetStoreItem'), { params: { id } })),

  itemOptions: async (): Promise<ApiResult<StoreItemOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreItemOptions>>(itemRoute('GetStoreItemOptions'))),

  overview: async (): Promise<ApiResult<StoreOverview>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreOverview>>(itemRoute('GetStoreItemOverview'))),

  itemImage: async (itemId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(itemRoute('GetStoreItemImage'), { params: { itemId, id }, responseType: 'blob' }),

  itemHistory: async (id: number): Promise<ApiResult<StoreItemHistory[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreItemHistory[]>>(itemRoute('GetStoreItemHistory'), { params: { id } })),

  itemAnnouncement: async (id: number): Promise<ApiResult<StoreItemAnnouncement>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreItemAnnouncement>>(itemRoute('GetStoreItemAnnouncement'), { params: { id } })),

  printItems: async (query: StoreItemQuery): Promise<ApiResult<StoreItemPrint>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreItemPrint>>(itemRoute('PrintStoreItems'), { params: query })),

  exportItems: async (query: StoreItemQuery): Promise<Blob> =>
    await httpClient.get<Blob>(itemRoute('ExportStoreItems'), { params: query, responseType: 'blob' }),

  createItem: async (input: StoreItemInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(itemRoute('SaveStoreItem'), input)),

  updateItem: async (input: StoreItemInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(itemRoute('UpdateStoreItem'), input)),

  updateItemStatus: async (input: StoreItemStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(itemRoute('UpdateStoreItemStatus'), input)),

  updateItemQuantity: async (input: StoreItemQuantityInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(itemRoute('UpdateStoreItemQuantity'), input)),

  updateItemQuantities: async (input: StoreItemQuantitiesInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(itemRoute('UpdateStoreItemQuantities'), input)),

  updateMainImage: async (input: StoreItemMainImageInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(itemRoute('UpdateStoreItemMainImage'), input)),

  addItemImage: async (itemId: number, file: File): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(itemRoute('SaveStoreItemImage'), toFormData({ itemId, file }))),

  removeItem: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(itemRoute('DeleteStoreItem'), { params: { id } })),

  removeItemImage: async (itemId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(itemRoute('DeleteStoreItemImage'), { params: { itemId, id } })),
  //#endregion

  //#region Settings
  setting: async (): Promise<ApiResult<StoreSetting>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreSetting>>(settingRoute('GetStoreSetting'))),

  saveSetting: async (input: StoreSettingInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(settingRoute('SaveStoreSetting'), input)),
  //#endregion

  //#region Inventory (the stock ledger, feature 119)
  stockBalance: async (query: StoreStockBalanceQuery): Promise<ApiResult<PagedResult<StoreStockBalanceRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreStockBalanceRow>>>(inventoryRoute('GetStockBalance'), { params: query })),

  stockSummary: async (): Promise<ApiResult<StoreStockSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreStockSummary>>(inventoryRoute('GetStockSummary'))),

  stockMovements: async (query: StoreStockMovementQuery): Promise<ApiResult<PagedResult<StoreStockMovement>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreStockMovement>>>(inventoryRoute('GetStockMovements'), { params: query })),

  movementReport: async (query: StoreMovementReportQuery): Promise<ApiResult<StoreMovementReport>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreMovementReport>>(inventoryRoute('GetMovementReport'), { params: query })),

  lowStock: async (query: StoreLowStockQuery): Promise<ApiResult<PagedResult<StoreStockBalanceRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreStockBalanceRow>>>(inventoryRoute('GetLowStock'), { params: query })),

  stockItemOptions: async (query: StoreStockItemOptionsQuery): Promise<ApiResult<StoreStockItemOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreStockItemOption[]>>(inventoryRoute('GetStockItemOptions'), { params: query })),

  printStockBalance: async (query: StoreStockBalanceQuery): Promise<ApiResult<StoreInventoryPrint<StoreStockBalanceRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreInventoryPrint<StoreStockBalanceRow>>>(inventoryRoute('PrintStockBalance'), { params: query })),

  printStockMovements: async (query: StoreStockMovementQuery): Promise<ApiResult<StoreInventoryPrint<StoreStockMovement>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreInventoryPrint<StoreStockMovement>>>(inventoryRoute('PrintStockMovements'), { params: query })),

  printLowStock: async (query: StoreLowStockQuery): Promise<ApiResult<StoreInventoryPrint<StoreStockBalanceRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreInventoryPrint<StoreStockBalanceRow>>>(inventoryRoute('PrintLowStock'), { params: query })),

  stockInBulk: async (input: StoreBulkStockInInput): Promise<ApiResult<StoreStockPost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreStockPost>>(inventoryRoute('SaveBulkStockIn'), input)),

  adjustBulk: async (input: StoreBulkAdjustmentInput): Promise<ApiResult<StoreStockPost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreStockPost>>(inventoryRoute('SaveBulkAdjustment'), input)),

  reverse: async (input: StoreReversalInput): Promise<ApiResult<StoreStockPost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreStockPost>>(inventoryRoute('ReverseMovement'), input)),
  //#endregion
}
