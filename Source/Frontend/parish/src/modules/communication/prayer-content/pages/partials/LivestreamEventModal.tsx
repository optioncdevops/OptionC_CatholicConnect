import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSpan, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveLivestreamEvent } from '../../hooks/usePrayerContent'
import type { LivestreamEventFormValues, LivestreamEventRow } from '../../types/PrayerContent.types'
import { emptyLivestreamEvent, toLivestreamEventFormValues, toLivestreamEventInput } from '../../utils/prayerContentUtils'
import { PRAYER_CONTENT_FIELD_LIMITS, livestreamEventSchema } from '../../validators/PrayerContent.validator'

interface LivestreamEventModalProps {
  pageTitle: string
  /** The broadcast to edit; none adds a new one. */
  row: LivestreamEventRow | null
  onClose: () => void
}

/** The Add and Edit dialog of a broadcast. A refused save stays in the dialog. */
export function LivestreamEventModal({ pageTitle, row, onClose }: LivestreamEventModalProps) {
  //#region Hooks
  const save = useSaveLivestreamEvent()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<LivestreamEventFormValues>({
    resolver: zodResolver(livestreamEventSchema),
    defaultValues: row ? toLivestreamEventFormValues(row) : emptyLivestreamEvent(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (v: LivestreamEventFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toLivestreamEventInput(row?.id ?? 0, v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<LivestreamEventFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgLivestreamEvent" open onClose={onClose} title={row ? 'Edit Livestream Event' : 'Add Livestream Event'} size="lg">
      <Form id="formLivestreamEvent" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} submitting={isSubmitting}>
        <FormRequiredNote id="txtLivestreamEventRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          <FormSpan span="full">
            <FormTextField control={control} id="txtLivestreamEventTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={PRAYER_CONTENT_FIELD_LIMITS.eventTitle} />
          </FormSpan>
          <FormTextField control={control} id="txtLivestreamEventPresider" name="presider" label="Presider" placeholder="Enter presider" maxLength={PRAYER_CONTENT_FIELD_LIMITS.presider} />
          <FormTextField control={control} id="txtLivestreamEventTag" name="tag" label="Tag" placeholder="Enter tag" maxLength={PRAYER_CONTENT_FIELD_LIMITS.tag} />
          <FormTextField control={control} id="dtpLivestreamEventStartsAt" name="startsAt" label="Starts At" type="datetime-local" required placeholder="Select start" />
          <FormTextField control={control} id="dtpLivestreamEventEndsAt" name="endsAt" label="Ends At" type="datetime-local" required placeholder="Select end" />
          <FormSpan span="full">
            <FormTextField control={control} id="txtLivestreamEventWhenText" name="whenText" label="Upcoming List Text" placeholder="Enter text such as Every Sunday · 10:30 AM" maxLength={PRAYER_CONTENT_FIELD_LIMITS.whenText} />
          </FormSpan>
          <FormSpan span="full">
            <FormTextField control={control} id="txtLivestreamEventStreamUrl" name="streamUrl" label="Stream Link" placeholder="Enter stream link" maxLength={PRAYER_CONTENT_FIELD_LIMITS.url} />
          </FormSpan>
          <FormSpan span="full">
            <FormTextField control={control} id="txtLivestreamEventReplayUrl" name="replayUrl" label="Replay Link" placeholder="Enter replay link" maxLength={PRAYER_CONTENT_FIELD_LIMITS.url} />
          </FormSpan>
        </FormGrid>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveLivestreamEvent" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelLivestreamEvent" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
