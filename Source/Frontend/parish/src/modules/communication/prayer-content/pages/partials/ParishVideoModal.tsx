import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveParishVideo } from '../../hooks/usePrayerContent'
import type { ParishVideoFormValues, ParishVideoRow } from '../../types/PrayerContent.types'
import { VIDEO_KIND_OPTIONS, emptyParishVideo, videoCategoryOptions, toParishVideoFormValues, toParishVideoInput } from '../../utils/prayerContentUtils'
import { PRAYER_CONTENT_FIELD_LIMITS, parishVideoSchema } from '../../validators/PrayerContent.validator'

interface ParishVideoModalProps {
  pageTitle: string
  /** The video to edit; none adds a new one. */
  row: ParishVideoRow | null
  onClose: () => void
}

/** The Add and Edit dialog of a video (a recorded homily or a faith formation video). A refused save stays in the dialog. */
export function ParishVideoModal({ pageTitle, row, onClose }: ParishVideoModalProps) {
  //#region Hooks
  const save = useSaveParishVideo()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<ParishVideoFormValues>({
    resolver: zodResolver(parishVideoSchema),
    defaultValues: row ? toParishVideoFormValues(row) : emptyParishVideo(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (v: ParishVideoFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toParishVideoInput(row?.id ?? 0, v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ParishVideoFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgParishVideo" open onClose={onClose} title={row ? 'Edit Video' : 'Add Video'} size="lg">
      <Form id="formParishVideo" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} submitting={isSubmitting}>
        <FormRequiredNote id="txtParishVideoRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlParishVideoKind" name="kind" label="Kind" required placeholder="Select kind" options={VIDEO_KIND_OPTIONS} searchable={false} clearable={false} />
          <FormTextField control={control} id="dtpParishVideoPublishedOn" name="publishedOn" label="Published On" type="date" required placeholder="Select published on" />
          <FormSpan span="full">
            <FormTextField control={control} id="txtParishVideoTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={PRAYER_CONTENT_FIELD_LIMITS.videoTitle} />
          </FormSpan>
          <FormTextField control={control} id="txtParishVideoSubtitle" name="subtitle" label="Subtitle" placeholder="Enter subtitle" maxLength={PRAYER_CONTENT_FIELD_LIMITS.subtitle} />
          <FormSelect control={control} id="ddlParishVideoCategory" name="category" label="Category" required placeholder="Select category" options={videoCategoryOptions(row?.category ?? '')} searchable={false} />
          <FormTextField control={control} id="txtParishVideoMinutes" name="minutes" label="Minutes" placeholder="Enter minutes" inputFormat="digits" />
          <FormTextField control={control} id="txtParishVideoSeconds" name="seconds" label="Seconds" placeholder="Enter seconds" inputFormat="digits" />
          <FormSpan span="full">
            <FormTextField control={control} id="txtParishVideoUrl" name="videoUrl" label="Video Link" placeholder="Enter video link" maxLength={PRAYER_CONTENT_FIELD_LIMITS.url} />
          </FormSpan>
          <FormTextField control={control} id="txtParishVideoSortOrder" name="sortOrder" label="Sort Order" placeholder="Enter sort order" />
        </FormGrid>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveParishVideo" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelParishVideo" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
