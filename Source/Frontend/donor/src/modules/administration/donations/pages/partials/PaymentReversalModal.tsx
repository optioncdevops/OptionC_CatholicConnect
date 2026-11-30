import { useState } from 'react'
import { Ban, RotateCcw, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormActions } from '@app/components/form'
import { Fact, Grid, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal, Skeleton } from '@app/components/ui'
import { formatMoney } from '@app/utilities/money'
import { useReversal, useReversePayment } from '../../hooks/useDonations'
import type { ReversalKind } from '../../types/Donation.types'
import { methodTypeLabel, paymentStatusLabel, providerMessageFromError } from '../../utils/donationUtils'
import { DONATION_MESSAGES } from '../../validators/Donation.validator'

interface PaymentReversalModalProps {
  /** The online donation to void or refund; `undefined` closes the dialog. */
  donationId: number | undefined
  pageTitle: string
  onClose: () => void
}

/** The body of the dialog; mounted only while it is open, so every opening reads the donation again and starts without a provider message. */
function PaymentReversalBody({ donationId, pageTitle, onClose }: { donationId: number; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const reversal = useReversal(donationId)
  const reverse = useReversePayment()
  //#endregion

  //#region States
  const [providerMessage, setProviderMessage] = useState<string>()
  const [running, setRunning] = useState<ReversalKind>()
  const data = reversal.data
  //#endregion

  //#region Handlers
  const handleReverse = async (kind: ReversalKind) => {
    setProviderMessage(undefined)
    setRunning(kind)
    try {
      notify.result(pageTitle, await reverse.mutateAsync({ kind, donationId }))
      onClose()
    } catch (e) {
      notify.failure(pageTitle, e)
      setProviderMessage(providerMessageFromError(e))
    } finally {
      setRunning(undefined)
    }
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={reversal.error}>
        <Alert tone="warning" title={pageTitle}>{errorMessage(reversal.error)}</Alert>
      </Show>
      <Show when={reversal.isLoading}>
        <Skeleton height="lg" />
      </Show>
      {data && (
        <>
          <Text>{DONATION_MESSAGES.reversalQuestion}</Text>
          <Grid cols={2}>
            <Fact id="txtReversalAmount" label="Amount" value={formatMoney(data.amount)} />
            <Fact id="txtReversalStatus" label="Payment Status" value={paymentStatusLabel(data.paymentStatusId)} />
            <Fact id="txtReversalMethod" label="Payment Method" value={methodTypeLabel(data.methodType)} />
          </Grid>
          <Show when={!data.canVoid && !data.canRefund}>
            <Alert tone="info" title={pageTitle}>{data.isPending ? DONATION_MESSAGES.reversalInProgress : DONATION_MESSAGES.reversalNotAvailable}</Alert>
          </Show>
        </>
      )}
      <Show when={providerMessage}>
        <Fact id="txtReversalProviderMessage" label="Provider Message" value={providerMessage} />
      </Show>
      <FormActions variant="inline">
        <Button id="btnVoidPayment" variant="danger" startIcon={<Icon as={Ban} />} disabled={!data?.canVoid || running === 'refund'} loading={running === 'void'} onClick={() => { void handleReverse('void') }}>Void Payment</Button>
        <Button id="btnRefundPayment" variant="danger" startIcon={<Icon as={RotateCcw} />} disabled={!data?.canRefund || running === 'void'} loading={running === 'refund'} onClick={() => { void handleReverse('refund') }}>Refund Payment</Button>
        <Button id="btnCancelReversal" variant="outline" startIcon={<Icon as={X} />} disabled={running !== undefined} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Stack>
  )
  //#endregion
}

/**
 * Void / Refund of an online donation (Admin, from the Donation History): reads what can be reversed (`Payment/GetReversal`; a cash, check or
 * legacy donation answers 404 and its message is shown), shows the amount (always the full amount, there are no partial refunds), and offers
 * Void Payment (before settlement) and Refund Payment (after) as the API allows. A refusal of MattMoney shows its message here; the toast shows
 * the API's message and the lists are read again.
 */
export function PaymentReversalModal({ donationId, pageTitle, onClose }: PaymentReversalModalProps) {
  return (
    <Modal id="dlgPaymentReversal" open={donationId !== undefined} onClose={onClose} title="Void / Refund Payment" size="md">
      {donationId !== undefined && <PaymentReversalBody donationId={donationId} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
