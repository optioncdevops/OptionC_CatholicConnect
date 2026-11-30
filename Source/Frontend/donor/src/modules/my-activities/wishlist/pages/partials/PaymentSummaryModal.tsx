import { useMemo } from 'react'
import { Check } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { FormActions } from '@app/components/form'
import { Row, Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { formatMoney } from '@app/utilities/money'
import type { WishlistPaymentOutcome, WishlistPaymentRow } from '../../types/Wishlist.types'
import { paymentStatusLabel } from '../../utils/wishlistUtils'

interface PaymentSummaryModalProps {
  /** The answer of Pay; `null` closes the dialog. */
  outcome: WishlistPaymentOutcome | null
  onClose: () => void
}

/**
 * Payment Statement Summary (legacy dialog after Pay): the API's message and one row per event paid with Event, Amount (the amount the donor
 * typed), Payment Status and Payment Details (the API's text or the provider's reason), and the total. It closes only through Close.
 */
export function PaymentSummaryModal({ outcome, onClose }: PaymentSummaryModalProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<WishlistPaymentRow>[]>(() => [
    { id: 'event', header: 'Event', accessorFn: (row) => row.eventName, enableSorting: false },
    { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), enableSorting: false, meta: { align: 'right' } },
    { id: 'status', header: 'Payment Status', accessorFn: (row) => paymentStatusLabel(row.paymentStatusId), enableSorting: false },
    { id: 'details', header: 'Payment Details', accessorFn: (row) => row.paymentDetails, enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgPaymentSummary"
      open={outcome !== null}
      onClose={onClose}
      title="Payment Statement Summary"
      size="lg"
      footer={(
        <FormActions variant="inline">
          <Button id="btnClosePaymentSummary" variant="primary" startIcon={<Icon as={Check} />} onClick={onClose}>Close</Button>
        </FormActions>
      )}
    >
      {outcome && (
        <Stack gap={4}>
          <Text id="txtPaymentSummaryMessage" weight="semibold">{outcome.message}</Text>
          <DataTable
            level="secondary"
            id="tblPaymentSummary"
            columns={columns}
            data={outcome.result.rows}
            getRowId={(row) => String(row.eventId)}
            searchable={false}
            columnMenu={false}
            emptyTitle="No Payments"
          />
          <Row justify="end" gap={2}>
            <Text weight="semibold">Total:</Text>
            <Text id="txtPaymentSummaryTotal" weight="semibold">{formatMoney(outcome.result.totalAmount)}</Text>
          </Row>
        </Stack>
      )}
    </Modal>
  )
  //#endregion
}
