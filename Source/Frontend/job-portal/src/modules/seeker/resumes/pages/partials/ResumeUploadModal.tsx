import { useState } from 'react'
import { Upload, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileDropzone, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUploadResume } from '../../hooks/useResumes'
import type { ResumeUploadFormValues } from '../../types/Resume.types'
import { emptyResumeUpload, toResumeUploadInput } from '../../utils/resumeUtils'
import { RESUME_FIELD_LIMITS, RESUME_FILE_LIMITS, RESUME_HINTS, resumeUploadSchema } from '../../validators/Resume.validator'

export interface ResumeUploadModalProps {
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** The file and the name of a new résumé; the file type and size are checked here as a preview (the API checks the bytes). A refused upload stays in the dialog with the API's message. */
function ResumeUploadForm({ pageTitle, onClose }: Omit<ResumeUploadModalProps, 'open'>) {
  //#region Hooks
  const upload = useUploadResume()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<ResumeUploadFormValues>({ resolver: zodResolver(resumeUploadSchema), defaultValues: emptyResumeUpload() })
  //#endregion

  //#region Handlers
  const onValid = async (v: ResumeUploadFormValues) => {
    const [file] = v.files
    if (!file) return
    setFormError(undefined)
    try {
      notify.result(pageTitle, await upload.mutateAsync(toResumeUploadInput(v, file)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<ResumeUploadFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formUploadResume" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <FormFileDropzone control={control} id="fileResume" name="files" label="Résumé File" hint={RESUME_HINTS.file} required extensions={RESUME_FILE_LIMITS.extensions} maxSizeMb={RESUME_FILE_LIMITS.maxSizeMb} />
      <FormTextField control={control} id="txtResumeName" name="name" label="Name" hint={RESUME_HINTS.name} autoFocus placeholder="Enter name" maxLength={RESUME_FIELD_LIMITS.name} />
      <FormRequiredNote id="txtUploadResumeRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Upload} />} id="btnConfirmUploadResume" type="submit" variant="primary" loading={isSubmitting}>Upload</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelUploadResume" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Upload Résumé": a new file for the library (the first one becomes the default). */
export function ResumeUploadModal({ open, pageTitle, onClose }: ResumeUploadModalProps) {
  //#region Render
  return (
    <Modal id="dlgUploadResume" open={open} onClose={onClose} title="Upload Résumé">
      {open ? <ResumeUploadForm pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
