import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveAdorationHour } from '../../hooks/usePrayerContent'
import type { AdorationHourFormValues, AdorationHourRow } from '../../types/PrayerContent.types'
import { HOUR_OPTIONS, emptyAdorationHour, toAdorationHourFormValues, toAdorationHourInput } from '../../utils/prayerContentUtils'
import { PRAYER_CONTENT_FIELD_LIMITS, adorationHourSchema } from '../../validators/PrayerContent.validator'

interface AdorationHourModalProps {
  pageTitle: string
  /** The hour to edit; none adds every missing hour from the start hour to the end hour. */
  row: AdorationHourRow | null
  onClose: () => void
}

/** The Add and Edit dialog of the adoration hours. A new record may span a range of hours; an edit moves one hour. A refused save stays in the dialog. */
export function AdorationHourModal({ pageTitle, row, onClose }: AdorationHourModalProps) {
  //#region Hooks
  const save = useSaveAdorationHour()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AdorationHourFormValues>({
    resolver: zodResolver(adorationHourSchema),
    defaultValues: row ? toAdorationHourFormValues(row) : emptyAdorationHour(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (v: AdorationHourFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toAdorationHourInput(row?.id ?? 0, v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AdorationHourFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgAdorationHour" open onClose={onClose} title={row ? 'Edit Adoration Hour' : 'Add Adoration Hours'} size="md">
      <Form id="formAdorationHour" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} submitting={isSubmitting}>
        <FormRequiredNote id="txtAdorationHourRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          <FormTextField control={control} id="dtpAdorationHourDate" name="date" label="Date" type="date" required placeholder="Select date" />
          <FormTextField control={control} id="txtAdorationHourLocation" name="location" label="Location" placeholder="Enter location" maxLength={PRAYER_CONTENT_FIELD_LIMITS.location} />
          <FormSelect control={control} id="ddlAdorationHourStart" name="startHour" label="Start Hour" required placeholder="Select start hour" options={HOUR_OPTIONS} clearable={false} />
          {row ? null : <FormSelect control={control} id="ddlAdorationHourEnd" name="endHour" label="End Hour" placeholder="Select end hour" options={HOUR_OPTIONS} />}
        </FormGrid>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveAdorationHour" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelAdorationHour" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
