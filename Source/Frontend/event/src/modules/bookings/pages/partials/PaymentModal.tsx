import { FrameEmbed, Modal } from '@app/components/ui'
import { usePaymentOutcomeListener } from '../../hooks/useBookings'
import type { PaymentOutcome } from '../../types/Booking.types'

export interface PaymentModalProps {
  /** The address of the payment provider's page, or null while the window is closed. */
  url: string | null
  onClose: () => void
  /** Called with the outcome the return page sends from the frame when the provider has sent the participant back. */
  onOutcome: (outcome: PaymentOutcome) => void
}

/**
 * The payment window of the booking confirmation, as the legacy portal had it: the provider's payment page in a frame inside a dialog. When the provider
 * sends the participant back, the return page inside the frame tells the API and then posts the API's answer here (same origin only).
 */
export function PaymentModal({ url, onClose, onOutcome }: PaymentModalProps) {
  //#region Hooks
  usePaymentOutcomeListener(url !== null, onOutcome)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgPayment" open={url !== null} onClose={onClose} title="Pay For Your Booking" size="xl">
      {url !== null && <FrameEmbed id="frmPayment" src={url} title="Payment" />}
    </Modal>
  )
  //#endregion
}
