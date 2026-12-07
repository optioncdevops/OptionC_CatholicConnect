import { useMemo } from 'react'
import { Wallet } from '@app/components/icons/fontAwesome'
import type { Control } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FormSection } from '@app/components/form'
import { FormRadioGroup } from '@app/components/formControls'
import { Show, Text } from '@app/components/layout'
import { Alert, Icon, LinkButton, Skeleton } from '@app/components/ui'
import { usePaymentMethods } from '../../hooks/usePaymentMethods'
import type { DonationFormValues } from '../../types/Giving.types'
import { paymentChoiceOptions } from '../../utils/paymentMethodUtils'
import { GIVING_MESSAGES } from '../../validators/Giving.validator'

interface DonationPaymentSectionProps {
  control: Control<DonationFormValues>
  /** The organisation the donation goes to (its saved methods are listed). */
  organizationId: number | undefined
  /** The donation is a schedule: its instalments are charged later to the Primary method. */
  isSchedule: boolean
  /** The account label of the new card or bank account typed in the dialog ("Visa | XXXX-1111"); `undefined` while none is typed. */
  newLabel: string | undefined
  /** Opens the add dialog again to type other details. */
  onChangeNew: () => void
  pageTitle: string
}

/**
 * Payment Method of Make Donation: one of the donor's saved methods of the organisation given to (Primary marked), or "Add New Card / eCheck"
 * (the page opens the add dialog; the details are sent with the donation and kept nowhere else). A schedule notes that its instalments are
 * charged to the Primary method.
 */
export function DonationPaymentSection({ control, organizationId, isSchedule, newLabel, onChangeNew, pageTitle }: DonationPaymentSectionProps) {
  //#region Hooks
  const methods = usePaymentMethods(organizationId)
  const options = useMemo(() => paymentChoiceOptions(methods.data ?? [], newLabel), [methods.data, newLabel])
  //#endregion

  //#region Render
  return (
    <FormSection id="sectionPaymentMethod" icon={<Icon as={Wallet} />} title="Payment Method">
      <Show when={methods.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(methods.error)}</Alert>
      </Show>
      <Show when={!methods.isLoading} fallback={<Skeleton height="md" />}>
        <FormRadioGroup id="rdoPaymentMethod" control={control} name="paymentChoice" legend="Payment Method" required options={options} />
      </Show>
      <Show when={newLabel}>
        <LinkButton id="lnkChangeNewPaymentMethod" onClick={onChangeNew}>Change New Card / eCheck</LinkButton>
      </Show>
      <Show when={isSchedule}>
        <Text id="txtRecurringPaymentNote" tone="muted">{GIVING_MESSAGES.recurringChargedToPrimary}</Text>
      </Show>
    </FormSection>
  )
  //#endregion
}
