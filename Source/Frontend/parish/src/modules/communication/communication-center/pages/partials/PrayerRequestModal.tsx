import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Send } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Row } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCommunicationAction } from '../../hooks/useCommunicationCenter'
import { communicationCenterService } from '../../services/communicationCenterService'
import type { PrayerRequestFormValues } from '../../types/CommunicationCenter.types'
import { emptyPrayerRequest, PRAYER_CATEGORY_OPTIONS, PRAYER_VISIBILITY_OPTIONS, toPrayerRequestInput } from '../../utils/communicationCenterUtils'
import { COMMUNICATION_FIELD_LIMITS, prayerRequestSchema } from '../../validators/CommunicationCenter.validator'

interface PrayerRequestFormProps {
  pageTitle: string
  onClose: () => void
}

/** The prayer request form; closes the dialog once the API accepts it. */
function PrayerRequestForm({ pageTitle, onClose }: PrayerRequestFormProps) {
  //#region Hooks
  const submit = useCommunicationAction(communicationCenterService.savePrayer)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<PrayerRequestFormValues>({ resolver: zodResolver(prayerRequestSchema), defaultValues: emptyPrayerRequest() })
  //#endregion

  //#region Handlers
  const handleValid = async (values: PrayerRequestFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await submit.mutateAsync(toPrayerRequestInput(values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<PrayerRequestFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formPrayerRequest" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <Row justify="end"><FormRequiredNote id="txtPrayerRequiredNote" placement="inline" /></Row>
      <FormGrid cols={2}>
        <FormTextField control={control} id="txtPrayFor" name="prayFor" label="Pray For" placeholder="Enter pray for (for example my mother, Margaret)" maxLength={COMMUNICATION_FIELD_LIMITS.prayFor} autoFocus />
        <FormSelect control={control} id="ddlPrayerCategory" name="category" label="Category" required placeholder="Select category" options={PRAYER_CATEGORY_OPTIONS} clearable={false} />
      </FormGrid>
      <FormTextarea control={control} id="txtaIntention" name="intention" label="Your Intention" required placeholder="Share as much or as little as you like" rows={4} maxLength={COMMUNICATION_FIELD_LIMITS.intention} showCount />
      <FormGrid cols={2}>
        <FormSelect control={control} id="ddlPrayerVisibility" name="visibility" label="Who May See It" required placeholder="Select who may see it" options={PRAYER_VISIBILITY_OPTIONS} clearable={false} searchable={false} />
        <FormTextField control={control} id="dtpValidUntil" name="validUntil" label="Valid Until" type="date" required placeholder="Select valid until" hint="The chosen people see the request until this date." />
      </FormGrid>
      <FormCheckbox control={control} id="chkIncludeAtMass" name="includeAtMass" label="Also Include In The Prayers Of The Faithful At Sunday Mass" />
      <FormCheckbox control={control} id="chkPriestContact" name="priestContact" label="I Would Like A Priest To Contact Me" />
      <FormActions>
        <Button id="btnSubmitPrayerRequest" type="submit" startIcon={<Icon as={Send} />} loading={isSubmitting}>Save</Button>
        <Button id="btnCancelPrayerRequest" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface PrayerRequestModalProps {
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** "Submit A Prayer Request" in a dialog, opened from the page header's Prayer Request button. */
export function PrayerRequestModal({ open, pageTitle, onClose }: PrayerRequestModalProps) {
  //#region Render
  return (
    <Modal id="dlgPrayerRequest" open={open} onClose={onClose} title="Submit A Prayer Request" size="lg">
      {open && <PrayerRequestForm pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
