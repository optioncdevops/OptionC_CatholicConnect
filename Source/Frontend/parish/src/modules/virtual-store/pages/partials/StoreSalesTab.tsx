import { Stack, Text } from '@app/components/layout'
import { SalesHistoryTab } from './SalesHistoryTab'

export interface StoreSalesTabProps {
  pageTitle: string
}

/**
 * The Receipts tab of the staff page (feature 120): the receipts of the store, newest first. Members order and pay online, so there is no selling over the counter; a receipt is made when the
 * office completes an order. A receipt is never edited or deleted, a return corrects it. The tax, receipt and return settings are in the Store Settings tab.
 */
export function StoreSalesTab({ pageTitle }: StoreSalesTabProps) {
  //#region Render
  return (
    <Stack gap={4}>
      <Text id="txtSalesSubtitle" tone="muted">Every completed order has a receipt with its own number. A mistake is corrected by a return, never by editing the receipt.</Text>
      <SalesHistoryTab pageTitle={pageTitle} />
    </Stack>
  )
  //#endregion
}
