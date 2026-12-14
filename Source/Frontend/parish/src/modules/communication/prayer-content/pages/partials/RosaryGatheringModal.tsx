import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSpan, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveRosaryGathering } from '../../hooks/usePrayerContent'
import type { RosaryGatheringFormValues, RosaryGatheringRow } from '../../types/PrayerContent.types'
import { emptyRosaryGathering, toRosaryGatheringFormValues, toRosaryGatheringInput } from '../../utils/prayerContentUtils'
import { PRAYER_CONTENT_FIELD_LIMITS, rosaryGatheringSchema } from '../../validators/PrayerContent.validator'

interface RosaryGatheringModalProps {
  pageTitle: string
  /** The gathering to edit; none adds a new one. */
  row: RosaryGatheringRow | null
  onClose: () => void
}

/** The Add and Edit dialog of a rosary gathering. A refused save stays in the dialog. */
export function RosaryGatheringModal({ pageTitle, row, onClose }: RosaryGatheringModalProps) {
  //#region Hooks
  const save = useSaveRosaryGathering()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<RosaryGatheringFormValues>({
    resolver: zodResolver(rosaryGatheringSchema),
    defaultValues: row ? toRosaryGatheringFormValues(row) : emptyRosaryGathering(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (v: RosaryGatheringFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toRosaryGatheringInput(row?.id ?? 0, v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<RosaryGatheringFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgRosaryGathering" open onClose={onClose} title={row ? 'Edit Rosary Gathering' : 'Add Rosary Gathering'} size="lg">
      <Form id="formRosaryGathering" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} submitting={isSubmitting}>
        <FormRequiredNote id="txtRosaryGatheringRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          <FormSpan span="full">
            <FormTextField control={control} id="txtRosaryGatheringTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={PRAYER_CONTENT_FIELD_LIMITS.gatheringTitle} />
          </FormSpan>
          <FormSpan span="full">
            <FormTextField control={control} id="txtRosaryGatheringWhen" name="whenText" label="Schedule" placeholder="Enter schedule" maxLength={PRAYER_CONTENT_FIELD_LIMITS.gatheringWhen} />
          </FormSpan>
          <FormTextField control={control} id="txtRosaryGatheringTag" name="tag" label="Tag" placeholder="Enter tag" maxLength={PRAYER_CONTENT_FIELD_LIMITS.gatheringTag} />
          <FormTextField control={control} id="txtRosaryGatheringSortOrder" name="sortOrder" label="Sort Order" placeholder="Enter sort order" />
        </FormGrid>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveRosaryGathering" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelRosaryGathering" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
