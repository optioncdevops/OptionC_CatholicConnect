import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSwitch, FormTextField, FormTextarea, FormSpan } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveNovena } from '../../hooks/usePrayerContent'
import type { NovenaFormValues, NovenaRow } from '../../types/PrayerContent.types'
import { emptyNovena, toNovenaFormValues, toNovenaInput } from '../../utils/prayerContentUtils'
import { PRAYER_CONTENT_FIELD_LIMITS, novenaSchema } from '../../validators/PrayerContent.validator'

interface NovenaModalProps {
  pageTitle: string
  /** The novena to edit; none adds a new one. */
  row: NovenaRow | null
  onClose: () => void
}

/** The Add and Edit dialog of a novena. A refused save stays in the dialog. */
export function NovenaModal({ pageTitle, row, onClose }: NovenaModalProps) {
  //#region Hooks
  const save = useSaveNovena()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<NovenaFormValues>({
    resolver: zodResolver(novenaSchema),
    defaultValues: row ? toNovenaFormValues(row) : emptyNovena(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (v: NovenaFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toNovenaInput(row?.id ?? 0, v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<NovenaFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgNovena" open onClose={onClose} title={row ? 'Edit Novena' : 'Add Novena'} size="lg">
      <Form id="formNovena" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} submitting={isSubmitting}>
        <FormRequiredNote id="txtNovenaRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          <FormSpan span="full">
            <FormTextField control={control} id="txtNovenaTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={PRAYER_CONTENT_FIELD_LIMITS.novenaTitle} />
          </FormSpan>
          <FormTextField control={control} id="dtpNovenaStartDate" name="startDate" label="Start Date" type="date" required placeholder="Select start date" />
          <FormTextField control={control} id="dtpNovenaEndDate" name="endDate" label="End Date" type="date" required placeholder="Select end date" />
          <FormSpan span="full">
            <FormTextarea control={control} id="txtaNovenaPrayer" name="prayer" label="Prayer" required placeholder="Enter prayer" rows={6} maxLength={PRAYER_CONTENT_FIELD_LIMITS.novenaPrayer} showCount />
          </FormSpan>
          <FormSpan span="full">
            <FormTextField control={control} id="txtNovenaNote" name="note" label="Note" placeholder="Enter note" maxLength={PRAYER_CONTENT_FIELD_LIMITS.novenaNote} />
          </FormSpan>
          <FormSpan span="full">
            <FormTextField control={control} id="txtNovenaFeastNote" name="feastNote" label="Feast Note" placeholder="Enter feast note" maxLength={PRAYER_CONTENT_FIELD_LIMITS.novenaFeastNote} />
          </FormSpan>
          <FormSpan span="full">
            <FormSwitch control={control} id="chkNovenaActive" name="isActive" label="Active" />
          </FormSpan>
        </FormGrid>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveNovena" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelNovena" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
