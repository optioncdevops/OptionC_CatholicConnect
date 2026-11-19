import { useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, PageSpinner } from '@app/components/ui'
import { isInFrame, postToParent } from '@app/utilities/frameContext'
import { useCompletePayment } from '../hooks/useBookings'
import type { PaymentOutcome } from '../types/Booking.types'
import { paymentOutcomeFromError, paymentOutcomeFromResult, paymentOutcomeTone } from '../utils/bookingUtils'
import { PAYMENT_MESSAGE_TYPE, parsePaymentReturn } from '../validators/Booking.validator'

const PAGE_TITLE = 'Payment'

/**
 * Payment (`/payment-return`): where the payment provider sends the participant back, with the legacy values in the query string (`Id`, `RefId`,
 * `ResultCode`, `ResultDetails`, `TotalAmount`). The page hands them to the API once; only the API decides whether the booking is paid, and its answer is
 * shown unchanged. Inside the payment frame of the booking confirmation it also posts the outcome to that page, which closes the frame; as a page of its own
 * it offers the booking and My Events.
 */
export default function PaymentReturnPage() {
  //#region Hooks
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const { mutate } = useCompletePayment()
  //#endregion

  //#region States
  const input = useMemo(() => parsePaymentReturn(params), [params])
  const sent = useRef(false)
  const [outcome, setOutcome] = useState<PaymentOutcome | null>(null)
  //#endregion

  //#region Effects
  useEffect(() => {
    if (!input || sent.current) return
    sent.current = true
    const show = (value: PaymentOutcome) => {
      setOutcome(value)
      if (isInFrame()) postToParent({ type: PAYMENT_MESSAGE_TYPE, ...value })
      else notify.result(PAGE_TITLE, value)
    }
    mutate(input, {
      onSuccess: (result) => { show(paymentOutcomeFromResult(result)) },
      onError: (e) => { show(paymentOutcomeFromError(e)) },
    })
  }, [input, mutate])
  //#endregion

  //#region Handlers
  const viewBooking = (id: number) => { void navigate('/booking-confirmation', { state: { id } }) }
  const goToMyEvents = () => { void navigate('/my-events') }
  //#endregion

  //#region Render
  if (!input) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <EmptyState title="No Payment Result" description="This page opens when the payment provider sends you back." action={<Button id="btnGoToMyEvents" onClick={goToMyEvents}>My Events</Button>} />
      </Stack>
    )
  }
  if (!outcome) return <PageSpinner />
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Alert tone={paymentOutcomeTone(outcome)} title={PAGE_TITLE}>{outcome.statusMessage}</Alert>
      <Show when={!isInFrame()}>
        <Stack gap={3}>
          <Show when={outcome.bookingId !== null}>
            <Button id="btnViewBooking" onClick={() => { viewBooking(outcome.bookingId ?? 0) }}>View Booking</Button>
          </Show>
          <Button id="btnMyEvents" variant="outline" onClick={goToMyEvents}>My Events</Button>
        </Stack>
      </Show>
    </Stack>
  )
  //#endregion
}
