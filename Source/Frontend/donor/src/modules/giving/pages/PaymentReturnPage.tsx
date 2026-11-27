import { useEffect, useRef, useState } from 'react'
import { HandCoins, Heart } from '@app/components/icons/fontAwesome'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { usePaymentReturn } from '../hooks/useGiving'
import { PAYMENT_RETURN_PATHS, paymentReturnFromQuery } from '../utils/givingUtils'

const PAGE_TITLE = 'Payment Result'

/** What the page shows once the server has answered: its message, and whether it is a success. */
interface ReturnOutcome {
  message: string
  succeeded: boolean
}

/**
 * The return of the MattMoney page (`/payment-return`, not in the menu; legacy MVC `/donation` and `addtowishlist` in an iframe). MattMoney
 * redirects the browser here with the signed result (`PaymentId`, `PartnerUserId`, `MMUserId`, `ResultCode`, `RefId`, `TotalAmount`, `t`, `sig` ...); the page
 * posts the query unchanged once to `PaymentAccount/Return`, which checks the signature and its age, stores the donor's MattMoney account and the
 * payment's reference, and answers the message shown here and in the toast. The final payment status comes only from MattMoney's signed
 * callback, so a completed payment reads "Your Payment Is Being Processed." until it arrives.
 */
export default function PaymentReturnPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [query] = useSearchParams()
  const record = usePaymentReturn()
  const sent = useRef(false)
  //#endregion

  //#region States
  const [outcome, setOutcome] = useState<ReturnOutcome | null>(null)
  //#endregion

  //#region Effects
  useEffect(() => {
    if (sent.current) return
    sent.current = true
    record.mutate(paymentReturnFromQuery(query), {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setOutcome({ message: result.statusMessage, succeeded: true })
      },
      onError: (e) => {
        notify.failure(PAGE_TITLE, e)
        setOutcome({ message: errorMessage(e), succeeded: false })
      },
    })
  }, [query, record])
  //#endregion

  //#region Render
  if (outcome === null) return <PageSpinner />
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={outcome.succeeded}>
        <Alert tone="success" title={PAGE_TITLE}>{outcome.message}</Alert>
      </Show>
      <Show when={!outcome.succeeded}>
        <Alert tone="warning" title={PAGE_TITLE}>{outcome.message}</Alert>
      </Show>
      <Row gap={2} justify="center">
        <Button id="btnGoToMyGiving" variant="primary" startIcon={<Icon as={HandCoins} />} onClick={() => { void navigate(PAYMENT_RETURN_PATHS.myGiving) }}>Go To My Giving</Button>
        <Button id="btnGoToWishlist" variant="outline" startIcon={<Icon as={Heart} />} onClick={() => { void navigate(PAYMENT_RETURN_PATHS.wishlist) }}>Go To My Wishlist</Button>
      </Row>
    </Stack>
  )
  //#endregion
}
