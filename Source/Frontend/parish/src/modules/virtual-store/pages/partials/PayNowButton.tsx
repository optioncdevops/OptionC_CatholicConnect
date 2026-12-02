import { useState } from 'react'
import { CreditCard } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Button, Icon } from '@app/components/ui'
import { StorePayModal } from './StorePayModal'

export interface PayNowButtonProps {
  orderId: number
  pageTitle: string
  /** Id of the button; the dialog and the return page each have their own. */
  id: string
  /** The button text: Pay Now, or Try Again after a payment that did not go through. */
  label?: string
  variant?: 'primary' | 'outline'
}

/** Opens the payment dialog for an order that waits for its payment (the card or bank account is typed there and goes to the API only; the API's answer is shown as a toast). */
export function PayNowButton({ orderId, pageTitle, id, label = 'Pay Now', variant = 'primary' }: PayNowButtonProps) {
  //#region States
  const [open, setOpen] = useState(false)
  //#endregion

  //#region Render
  return (
    <>
      <Button id={id} variant={variant} startIcon={<Icon as={CreditCard} />} onClick={() => { setOpen(true) }}>{label}</Button>
      <StorePayModal open={open} orderId={orderId} pageTitle={pageTitle} onClose={() => { setOpen(false) }} onPaid={(result) => { setOpen(false); notify.result(pageTitle, result) }} />
    </>
  )
  //#endregion
}
