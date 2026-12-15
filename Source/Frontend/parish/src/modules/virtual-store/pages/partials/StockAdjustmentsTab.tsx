import { StockBulkAdjustmentGrid } from './StockBulkAdjustmentGrid'

export interface StockAdjustmentsTabProps {
  pageTitle: string
  /** The search text the grid opens with (the name of the item chosen on another tab). */
  initialSearch: string
}

/** The Stock Adjustment tab: the grid that adjusts many items at once. Every adjustment records the difference and its own reason. */
export function StockAdjustmentsTab({ pageTitle, initialSearch }: StockAdjustmentsTabProps) {
  //#region Render
  return <StockBulkAdjustmentGrid pageTitle={pageTitle} initialSearch={initialSearch} />
  //#endregion
}
