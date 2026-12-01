import { Check } from '@app/components/icons/fontAwesome'
import { FormActions } from '@app/components/form'
import { Fact, Grid, Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { formatMoney } from '@app/utilities/money'
import type { PaymentOutcome } from '../../types/Giving.types'
import { paymentStatusLabel } from '../../utils/givingUtils'

interface PaymentResultModalProps {
  outcome: PaymentOutcome | null
  /** True while closing reads the survey the event offers (the Close button waits). */
  closing?: boolean
  onClose: () => void
}

/**
 * The "Payment Details" dialog after Pay (legacy modal "Payment Details"): the API's message unchanged and, when the API saved something, the
 * amount, the payment status, the provider's reference, the reason of a rejection and, for a schedule, the number of instalments. It closes
 * only through its Close button (which, for an event, first reads the post-donation survey).
 */
export function PaymentResultModal({ outcome, closing, onClose }: PaymentResultModalProps) {
  //#region Render
  const saved = outcome?.saved
  return (
    <Modal
      id="dlgPaymentResult"
      open={outcome !== null}
      onClose={onClose}
      title="Payment Details"
      size="md"
      footer={(
        <FormActions variant="inline">
          <Button id="btnClosePaymentResult" variant="primary" startIcon={<Icon as={Check} />} loading={closing} onClick={onClose}>Close</Button>
        </FormActions>
      )}
    >
      {outcome && (
        <Stack gap={4}>
          <Text id="txtPaymentMessage" weight="semibold">{outcome.message}</Text>
          {saved && (
            <Grid cols={2}>
              <Fact id="txtPaymentAmount" label="Amount" value={formatMoney(outcome.amount)} />
              <Fact id="txtPaymentStatus" label="Payment Status" value={paymentStatusLabel(saved.paymentStatusId)} />
              <Fact id="txtPaymentReference" label="Transaction Reference" value={saved.providerReference} />
              <Fact id="txtPaymentInstalments" label="Instalments" value={saved.scheduleId > 0 ? String(saved.instalmentCount) : undefined} />
              <Fact id="txtPaymentFailedReason" label="Failed Reason" value={saved.failedReason} />
            </Grid>
          )}
          {!saved && outcome.failedReason && <Fact id="txtPaymentFailedReason" label="Failed Reason" value={outcome.failedReason} />}
        </Stack>
      )}
    </Modal>
  )
  //#endregion
}
