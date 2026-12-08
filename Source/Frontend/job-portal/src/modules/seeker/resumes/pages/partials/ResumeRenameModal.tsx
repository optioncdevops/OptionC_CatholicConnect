import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRenameResume } from '../../hooks/useResumes'
import type { ResumeRenameFormValues, ResumeRow } from '../../types/Resume.types'
import { toResumeRenameFormValues, toResumeRenameInput } from '../../utils/resumeUtils'
import { RESUME_FIELD_LIMITS, resumeRenameSchema } from '../../validators/Resume.validator'

export interface ResumeRenameModalProps {
  /** The résumé to rename; null keeps the dialog closed. */
  resume: ResumeRow | null
  pageTitle: string
  onClose: () => void
}

/** The new name of a résumé (the name a download uses). A refused name stays in the dialog with the API's message. */
function ResumeRenameForm({ resume, pageTitle, onClose }: Omit<ResumeRenameModalProps, 'resume'> & { resume: ResumeRow }) {
  //#region Hooks
  const rename = useRenameResume()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<ResumeRenameFormValues>({ resolver: zodResolver(resumeRenameSchema), defaultValues: toResumeRenameFormValues(resume) })
  //#endregion

  //#region Handlers
  const onValid = async (v: ResumeRenameFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await rename.mutateAsync(toResumeRenameInput(resume, v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<ResumeRenameFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formRenameResume" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <FormTextField control={control} id="txtResumeNewName" name="name" label="Name" required autoFocus placeholder="Enter name" maxLength={RESUME_FIELD_LIMITS.name} />
      <FormRequiredNote id="txtRenameResumeRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnConfirmRenameResume" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelRenameResume" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Rename Résumé". */
export function ResumeRenameModal({ resume, pageTitle, onClose }: ResumeRenameModalProps) {
  //#region Render
  return (
    <Modal id="dlgRenameResume" open={resume !== null} onClose={onClose} title="Rename Résumé">
      {resume ? <ResumeRenameForm resume={resume} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
