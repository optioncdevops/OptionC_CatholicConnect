import { FormSection } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import { Alert } from '@app/components/ui'

export interface CartPaymentSectionProps {
  /** How long an order that waits for its online payment is held, in minutes. */
  holdMinutes: number
}

/** The payment part of My Cart. The store takes payment online by card only, so there is nothing to choose: the section says what happens after Place Order And Pay. The card or bank details are asked in the payment dialog after the order is placed. */
export function CartPaymentSection({ holdMinutes }: CartPaymentSectionProps) {
  //#region Render
  return (
    <FormSection id="sectionCartPayment" title="Payment" description="You pay for this order online by card.">
      <Stack gap={3}>
        <Alert tone="info" title="Pay Online Now">
          <Text id="txtCartPaymentOnline">{`After you place the order you pay by card or eCheck in a payment form. The order is held for ${String(holdMinutes)} minutes until it is paid.`}</Text>
        </Alert>
      </Stack>
    </FormSection>
  )
  //#endregion
}
