import { Stack } from '@app/components/layout'
import { StockAdjustmentForm } from './StockAdjustmentForm'
import { StockBulkAdjustmentGrid } from './StockBulkAdjustmentGrid'

export interface StockAdjustmentsTabProps {
  pageTitle: string
  /** The item the single form opens with, or undefined. */
  initialItemId?: number
}

/** The Adjustments tab: one item counted on its own, and the grid that adjusts many items at once. Every adjustment records the difference and the reason. */
export function StockAdjustmentsTab({ pageTitle, initialItemId }: StockAdjustmentsTabProps) {
  //#region Render
  return (
    <Stack gap={6}>
      <StockAdjustmentForm key={initialItemId ?? 0} pageTitle={pageTitle} initialItemId={initialItemId} />
      <StockBulkAdjustmentGrid pageTitle={pageTitle} />
    </Stack>
  )
  //#endregion
}
