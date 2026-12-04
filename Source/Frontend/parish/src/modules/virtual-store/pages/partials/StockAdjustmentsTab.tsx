import { StockBulkAdjustmentGrid } from './StockBulkAdjustmentGrid'

export interface StockAdjustmentsTabProps {
  pageTitle: string
}

/** The Stock Adjustment tab: the grid that adjusts many items at once. Every adjustment records the difference and its own reason. */
export function StockAdjustmentsTab({ pageTitle }: StockAdjustmentsTabProps) {
  //#region Render
  return <StockBulkAdjustmentGrid pageTitle={pageTitle} />
  //#endregion
}
