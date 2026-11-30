import { CreditCard } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Button, Icon } from '@app/components/ui'
import { useStartPayment } from '../../hooks/useStorePayment'
import { newSubmissionKey } from '../../utils/storeInventoryUtils'
import { goToHostedPage, toStartPaymentInput } from '../../utils/storePaymentUtils'

export interface PayNowButtonProps {
  orderId: number
  pageTitle: string
  /** Id of the button; the dialog and the return page each have their own. */
  id: string
  /** The button text: Pay Now, or Try Again after a payment that did not go through. */
  label?: string
  variant?: 'primary' | 'outline'
}

/** Starts a new payment attempt for an order that waits for its payment and sends the browser to the hosted payment page (card details are entered only there). A refusal is shown as a toast. */
export function PayNowButton({ orderId, pageTitle, id, label = 'Pay Now', variant = 'primary' }: PayNowButtonProps) {
  //#region Hooks
  const start = useStartPayment()
  //#endregion

  //#region Handlers
  const pay = () => {
    start.mutate(toStartPaymentInput(orderId, newSubmissionKey()), { onSuccess: (result) => { goToHostedPage(result.data) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Render
  return <Button id={id} variant={variant} startIcon={<Icon as={CreditCard} />} loading={start.isPending} onClick={pay}>{label}</Button>
  //#endregion
}
