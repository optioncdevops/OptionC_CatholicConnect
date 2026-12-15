import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useDelivery } from '../hooks/useStoreDelivery'
import { useOrder } from '../hooks/useStoreOrders'
import { STORE_FULFILMENT_LABEL } from '../utils/storeDeliveryUtils'
import { isDeliveryOrder, storePackingSlipStateFrom } from '../utils/storeOrdersUtils'
import { STORE_PATHS } from '../utils/virtualStoreUtils'

const PAGE_TITLE = 'Print Packing Slip'

/**
 * The print page of the packing slip of an order (`/store-packing-slip-print`, the order and the page to go back to in `location.state`): the order number and date, who it is for, how it
 * is collected or where it goes, and the items to pick with their quantity and an empty box to tick. It carries no prices and no payment details, so it can travel with the parcel. The
 * address of a delivery order is read through the delivery endpoint; a user without the delivery right still gets the slip, without the address. The browser prints the sheet and nothing is stored.
 */
export default function StorePackingSlipPrintPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const printState = storePackingSlipStateFrom(location.state)
  const { data: order, isLoading, error } = useOrder(printState?.orderId)
  const delivery = useDelivery(order && isDeliveryOrder(order.header.fulfilmentType) ? printState?.orderId : undefined)
  //#endregion

  //#region Render
  if (!printState) return <Navigate to={STORE_PATHS.list} replace />
  if (isLoading) return <PageSpinner />

  const back = <Button id="btnBackToStoreOrders" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(printState.backTo, { state: { tab: printState.backTab ?? 'orders' } }) }}>Back</Button>
  if (error || !order)
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Stack>
    )

  const header = order.header
  const address = delivery.data?.header
  return (
    <PrintableDocument
      id="docPackingSlip"
      title="Packing Slip"
      printButtonId="btnPrintPackingSlipSheet"
      actions={back}
      fields={[
        { id: 'txtPackingOrderNumber', label: 'Order Number', value: header.orderNumber },
        { id: 'txtPackingPlacedOn', label: 'Placed On', value: formatDateTime(header.createdAt) },
        { id: 'txtPackingMember', label: 'For', value: header.memberName },
        { id: 'txtPackingPhone', label: 'Phone', value: header.memberPhone },
        ...(header.isGift ? [
          { id: 'txtPackingGiftFor', label: 'Gift For', value: header.giftRecipientName },
          { id: 'txtPackingGiftPhone', label: 'Gift Phone', value: header.giftRecipientPhone },
          { id: 'txtPackingGiftMessage', label: 'Gift Message', value: header.giftMessage },
        ] : []),
        { id: 'txtPackingFulfilment', label: 'Fulfilment', value: STORE_FULFILMENT_LABEL[header.fulfilmentType] },
        ...(address ? [
          { id: 'txtPackingRecipient', label: 'Deliver To', value: address.recipientName },
          { id: 'txtPackingAddress', label: 'Address', value: [address.addressLine1, address.addressLine2, `${address.city}, ${address.state} ${address.zip}`].filter(Boolean).join(', ') },
          { id: 'txtPackingRecipientPhone', label: 'Recipient Phone', value: address.phone },
          { id: 'txtPackingInstructions', label: 'Delivery Instructions', value: address.instructions },
        ] : []),
      ]}
      tables={[
        {
          id: 'tblPackingItems',
          title: 'Items To Pack',
          headers: ['Item Name', 'Quantity', 'Packed'],
          rows: order.lines.map((line) => [line.itemCode ? `${line.itemCode} - ${line.itemName}` : line.itemName, String(line.quantity), '[   ]']),
        },
      ]}
      notes={header.notes}
      notesLabel="Order Notes"
      issued={`Printed For Order ${header.orderNumber}`}
    />
  )
  //#endregion
}
