import { useCallback, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { STORE_SALES_PATHS } from '../../utils/storeSalesUtils'
import { NewSaleModal } from './NewSaleModal'
import { OrderQueueTab } from './OrderQueueTab'
import { SaleReceiptModal } from './SaleReceiptModal'

export interface StoreSalesTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Orders feature (123): an order can be moved on, completed, extended or cancelled. */
  canWriteOrders: boolean
  /** True with Read on the Store Delivery feature (125): a delivery order opens in the delivery dialog. */
  canOpenDelivery: boolean
  /** True with Write on the Store Delivery feature (125): the delivery dialog can pack, ship, hand over or return the order. */
  canWriteDelivery: boolean
  /** The count of presses of the Add Sale button of the page header: the New Sale dialog opens when it changes. */
  saleRequest: number
}

/**
 * The Receipts tab of the staff page: one grid for everything that happens to an order, receipt, pickup order and delivery order alike. The Status column says where the order is (New, Packed, Ready For Pickup,
 * Shipped, Out For Delivery, Delivered, Completed ...) and the Status filter picks one; a delivery order opens in the delivery dialog, any other in the order dialog. The Add Sale button of the page header (right 120
 * Write) opens the New Sale dialog for a sale over the counter, whose receipt opens when it is recorded. The delivery zones are in Store Settings.
 */
export function StoreSalesTab({ pageTitle, canWriteOrders, canOpenDelivery, canWriteDelivery, saleRequest }: StoreSalesTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [saleOpen, setSaleOpen] = useState(false)
  const [handledRequest, setHandledRequest] = useState(saleRequest)
  const [receiptId, setReceiptId] = useState<number>()
  //#endregion

  //#region Handlers
  if (saleRequest !== handledRequest) {
    setHandledRequest(saleRequest)
    setSaleOpen(true)
  }

  const print = useCallback((saleId: number) => { void navigate(STORE_SALES_PATHS.print, { state: { saleId, backTo: '/virtual-store' } }) }, [navigate])
  const sold = (saleId: number) => { setSaleOpen(false); setReceiptId(saleId) }
  //#endregion

  //#region Render
  return (
    <>
      <OrderQueueTab pageTitle={pageTitle} canWrite={canWriteOrders} canOpenDelivery={canOpenDelivery} canWriteDelivery={canWriteDelivery} />
      <NewSaleModal open={saleOpen} pageTitle={pageTitle} onClose={() => { setSaleOpen(false) }} onSold={sold} />
      <SaleReceiptModal saleId={receiptId} pageTitle={pageTitle} onPrint={print} onClose={() => { setReceiptId(undefined) }} />
    </>
  )
  //#endregion
}
