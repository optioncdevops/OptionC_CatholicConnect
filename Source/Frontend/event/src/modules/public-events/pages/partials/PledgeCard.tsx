import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { Heart } from '@app/components/icons/fontAwesome'
import { Text } from '@app/components/layout'
import { Button, Icon, PrimaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDonate } from '../../hooks/usePublicEvents'
import type { PledgeFormValues } from '../../types/PublicEvent.types'
import { emptyPledge, toPledgeInput } from '../../utils/publicEventUtils'
import { PLEDGE_FIELD_LIMITS, pledgeSchema } from '../../validators/PublicEvent.validator'

export interface PledgeCardProps {
  /** The title of the page: the title of every toast and of the refusal (rule F-11). */
  pageTitle: string
  eventId: number
  /** The currency of the event, as the hint of the amount shows it. */
  currencyCode: string
}

/**
 * The pledge form of a fundraising event (defect D76): a visitor gives a name, an e-mail address, an amount and an optional message; nothing is charged and the organiser sees the pledge under
 * Money > Pledges. The page shows the card only for an event that raises funds, has its Donation module on and is not completed; the API checks all of that again and answers the message shown here.
 */
export function PledgeCard({ pageTitle, eventId, currencyCode }: PledgeCardProps) {
  //#region Hooks
  const donate = useDonate()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<PledgeFormValues>({ resolver: zodResolver(pledgeSchema), defaultValues: emptyPledge() })
  //#endregion

  //#region Handlers
  const onValid = async (values: PledgeFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await donate.mutateAsync(toPledgeInput(eventId, values)))
      reset(emptyPledge())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<PledgeFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionPledge" title="Make A Pledge">
      <Form id="formPledge" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <Text>Support this event with a pledge. Nothing is charged now: the organizer receives your pledge and follows up with you.</Text>
        <FormRequiredNote id="txtPledgeRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtPledgeFirstName" name="firstName" label="First Name" required placeholder="Enter first name" maxLength={PLEDGE_FIELD_LIMITS.name} />
          <FormTextField control={control} id="txtPledgeLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={PLEDGE_FIELD_LIMITS.name} />
          <FormTextField control={control} id="txtPledgeEmail" name="email" label="Email" type="email" required placeholder="Enter email" maxLength={PLEDGE_FIELD_LIMITS.email} />
          <FormTextField
            control={control}
            id="txtPledgeAmount"
            name="amount"
            label={`Amount (${currencyCode})`}
            type="number"
            required
            placeholder="Enter amount"
            min={PLEDGE_FIELD_LIMITS.amountMin}
            max={PLEDGE_FIELD_LIMITS.amountMax}
            step={PLEDGE_FIELD_LIMITS.amountStep}
          />
          <FormSpan>
            <FormTextarea control={control} id="txtaPledgeMessage" name="message" label="Message" placeholder="Enter message" rows={3} maxLength={PLEDGE_FIELD_LIMITS.message} showCount />
          </FormSpan>
        </FormGrid>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Heart} />} id="btnPledge" type="submit" variant="primary" loading={isSubmitting}>Pledge Now</Button>
        </FormActions>
      </Form>
    </PrimaryCard>
  )
  //#endregion
}
