import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveAsFormTemplate } from '../../hooks/useJobs'
import type { JobFormValues, SaveAsTemplateFormValues } from '../../types/Job.types'
import { INITIAL_SAVE_AS_TEMPLATE, toFormTemplateInput } from '../../utils/jobUtils'
import { QUESTION_HINTS, QUESTION_LIMITS, saveAsTemplateSchema } from '../../validators/Job.validator'

/** What the template is made of: the two modes and the questions of the job form. */
export type TemplateSource = Pick<JobFormValues, 'resumeMode' | 'coverLetterMode' | 'questions'>

export interface JobSaveTemplateModalProps {
  /** The builder's content to save; null keeps the dialog closed. */
  source: TemplateSource | null
  pageTitle: string
  onClose: () => void
}

/** The name of the new template. A refused save (a name already used) stays in the dialog with the API's message. */
function JobSaveTemplateForm({ source, pageTitle, onClose }: Omit<JobSaveTemplateModalProps, 'source'> & { source: TemplateSource }) {
  //#region Hooks
  const save = useSaveAsFormTemplate()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<SaveAsTemplateFormValues>({ resolver: zodResolver(saveAsTemplateSchema), defaultValues: INITIAL_SAVE_AS_TEMPLATE })
  //#endregion

  //#region Handlers
  const onValid = async (values: SaveAsTemplateFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toFormTemplateInput(values, source)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<SaveAsTemplateFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  // The dialog sits in a portal inside the job form: its submit must not reach the job form's own submit (React events bubble through portals).
  return (
    <Form id="formSaveAsTemplate" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <FormTextField control={control} id="txtTemplateName" name="name" label="Template Name" hint={QUESTION_HINTS.templateName} required autoFocus placeholder="Enter template name" maxLength={QUESTION_LIMITS.templateName} />
      <FormRequiredNote id="txtSaveAsTemplateRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnConfirmSaveAsTemplate" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelSaveAsTemplate" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Save As Template": keeps the builder's questions and the two modes as a new template of the poster's unit (the job form itself is not saved). */
export function JobSaveTemplateModal({ source, pageTitle, onClose }: JobSaveTemplateModalProps) {
  //#region Render
  return (
    <Modal id="dlgSaveAsTemplate" open={source !== null} onClose={onClose} title="Save As Template">
      {source ? <JobSaveTemplateForm source={source} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
