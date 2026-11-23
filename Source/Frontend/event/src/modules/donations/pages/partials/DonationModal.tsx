import { useMemo, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormNativeSelect, FormRequiredNote, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useCreateDonation, useDonationForm, useUpdateDonation } from '../../hooks/useDonations'
import type { DonationForm, DonationFormValues } from '../../types/Donation.types'
import { emptyDonation, toDonationFormValues, toDonationInput, toPaymentTypeOptions } from '../../utils/donationUtils'
import { DONATION_FIELD_LIMITS, donationSchema } from '../../validators/Donation.validator'

export interface DonationModalProps {
  eventId: number
  /** The id of the donation to edit; `null` for an add. */
  donationId: number | null
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  onClose: () => void
}

interface DonationFormBodyProps extends DonationModalProps {
  /** The form the API answered: the header, the donation and the payment types. */
  form: DonationForm
}

/** The fields of the donation dialog, built once the API has answered (the default values need the donation). */
function DonationFormBody({ eventId, form, canChange, pageTitle, onClose }: DonationFormBodyProps) {
  //#region Hooks
  const create = useCreateDonation()
  const update = useUpdateDonation()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<DonationFormValues>({
    resolver: zodResolver(donationSchema),
    defaultValues: form.donation ? toDonationFormValues(form.donation) : emptyDonation(),
  })
  //#endregion

  //#region Functions
  const paymentTypeOptions = useMemo(() => toPaymentTypeOptions(form.paymentTypes), [form.paymentTypes])
  const guard = useUnsavedChangesGuard(isDirty, onClose)
  //#endregion

  //#region Handlers
  const onValid = async (values: DonationFormValues) => {
    setFormError(undefined)
    try {
      const input = toDonationInput(values)
      notify.result(pageTitle, form.donation
        ? await update.mutateAsync({ eventId, id: form.donation.id, input })
        : await create.mutateAsync({ eventId, input }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<DonationFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formDonation" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtDonationRequiredNote" placement="inline" />
      <FormGrid cols={2}>
        <FormTextField control={control} id="txtDonationName" name="name" label="Donor Name" required autoFocus placeholder="Enter donor name" maxLength={DONATION_FIELD_LIMITS.name} disabled={!canChange} />
        <FormTextField
          control={control}
          id="txtDonationAmount"
          name="amount"
          label="Amount"
          type="number"
          required
          placeholder="Enter amount"
          hint={form.currencyCode === '' ? undefined : `In ${form.currencyCode}.`}
          min={DONATION_FIELD_LIMITS.amountMin}
          max={DONATION_FIELD_LIMITS.amountMax}
          step={DONATION_FIELD_LIMITS.amountStep}
          disabled={!canChange}
        />
        <FormNativeSelect control={control} id="ddlDonationPaymentType" name="paymentTypeId" label="Payment Type" required placeholder="Select payment type" hint={paymentTypeOptions.length === 0 ? 'Add payment types in Support Data.' : undefined} options={paymentTypeOptions} disabled={!canChange} />
        <FormTextField control={control} id="dtpDonationDate" name="donationDate" label="Donation Date" type="date" required placeholder="Select donation date" max={form.today} disabled={!canChange} />
      </FormGrid>
      <FormActions variant="inline">
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveDonation" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelDonation" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardDonation" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}

/**
 * The donation dialog, one for an add and an edit: Donor Name, Amount, Payment Type and Donation Date (not after today in the event's time zone).
 * It reads the form from the API when it opens (the payment types of the parish and the date limit); the API checks every rule again.
 */
export function DonationModal(props: DonationModalProps) {
  //#region Hooks
  const form = useDonationForm(props.eventId, props.donationId ?? 0)
  //#endregion

  //#region Render
  const title = props.donationId === null ? 'Add Donation' : (props.canChange ? 'Edit Donation' : 'View Donation')
  return (
    <Modal id="dlgDonation" open onClose={props.onClose} title={title} size="lg">
      <Show when={form.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={form.error}>
        <Alert tone="danger" title={props.pageTitle}>{errorMessage(form.error)}</Alert>
      </Show>
      <Show when={form.data}>
        {form.data ? <DonationFormBody {...props} form={form.data} /> : null}
      </Show>
    </Modal>
  )
  //#endregion
}
