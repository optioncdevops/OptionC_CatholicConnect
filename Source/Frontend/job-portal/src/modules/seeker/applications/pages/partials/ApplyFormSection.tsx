import { useMemo, useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormFileDropzone, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormTextarea,
} from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useApply } from '../../hooks/useApplications'
import type { ApplyForm, ApplyFormValues } from '../../types/Application.types'
import { APPLICATION_PATHS, emptyApplyForm, jobPagePath, resumeOptions, resumeSourceOptions, toApplyInput } from '../../utils/applicationUtils'
import { APPLY_FILE_LIMITS, APPLY_HINTS, APPLY_LIMITS, FIELD_MODE, RESUME_SOURCE, applySchema } from '../../validators/Application.validator'
import { ApplyQuestionField } from './ApplyQuestionField'

export interface ApplyFormSectionProps {
  form: ApplyForm
  /** The page title: the title of the toasts and of a refused apply. */
  pageTitle: string
}

/**
 * The form of one job: the résumé (from the library or uploaded) unless hidden, the cover letter by its mode, and the job's questions drawn by kind. The
 * schema is built from the questions as a preview; the server checks everything again and its 4xx text is shown unchanged above the form.
 */
export function ApplyFormSection({ form, pageTitle }: ApplyFormSectionProps) {
  //#region Hooks
  const navigate = useNavigate()
  const apply = useApply()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const resolver = useMemo(() => zodResolver(applySchema(form)), [form])
  const defaultValues = useMemo(() => emptyApplyForm(form), [form])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<ApplyFormValues>({ resolver, defaultValues })
  const resumeSource = useWatch({ control, name: 'resumeSource' })
  //#endregion

  //#region Functions
  const sourceOptions = useMemo(() => resumeSourceOptions(form), [form])
  const libraryOptions = useMemo(() => resumeOptions(form.resumes), [form.resumes])
  const showResume = form.resumeMode !== FIELD_MODE.hidden
  const showCoverLetter = form.coverLetterMode !== FIELD_MODE.hidden
  //#endregion

  //#region Handlers
  const handleValid = async (v: ApplyFormValues) => {
    setFormError(undefined)
    try {
      const result = await apply.mutateAsync(toApplyInput(form, v))
      notify.result(pageTitle, result)
      if (result.data) void navigate(APPLICATION_PATHS.details, { state: { id: result.data.id }, replace: true })
      else void navigate(APPLICATION_PATHS.list, { replace: true })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ApplyFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formApply" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <FormRequiredNote id="txtApplyRequiredNote" />
      <Show when={showResume}>
        <FormSection id="sectionApplyResume" title="Résumé">
          <Stack gap={3}>
            <FormRadioGroup control={control} id="rdoResumeSource" name="resumeSource" legend="Résumé" options={sourceOptions} inline required={form.resumeMode === FIELD_MODE.required} />
            <Show when={resumeSource === RESUME_SOURCE.library}>
              <FormSelect control={control} id="ddlApplyResume" name="resumeId" label="Résumé From My Résumés" placeholder="Select résumé" options={libraryOptions} required searchable={false} clearable={false} />
            </Show>
            <Show when={resumeSource === RESUME_SOURCE.upload}>
              <Stack gap={1}>
                <FormFileDropzone control={control} id="fileApplyResume" name="resumeFiles" label="Résumé File" hint={APPLY_HINTS.file} required extensions={APPLY_FILE_LIMITS.extensions} maxSizeMb={APPLY_FILE_LIMITS.maxSizeMb} />
                <Alert id="txtApplyUploadHint" tone="info">{APPLY_HINTS.upload}</Alert>
              </Stack>
            </Show>
          </Stack>
        </FormSection>
      </Show>
      <Show when={showCoverLetter}>
        <FormSection id="sectionApplyCoverLetter" title="Cover Letter">
          <FormTextarea control={control} id="txtaCoverLetter" name="coverLetter" label="Cover Letter" placeholder="Enter cover letter" rows={8} maxLength={APPLY_LIMITS.coverLetter} required={form.coverLetterMode === FIELD_MODE.required} showCount />
        </FormSection>
      </Show>
      <Show when={form.questions.length > 0}>
        <FormSection id="sectionApplyQuestions" title="Questions From The Employer">
          <Stack gap={4}>
            {form.questions.map((question, index) => (
              <ApplyQuestionField key={question.id} control={control} question={question} number={index + 1} autoFocus={index === 0 && !showResume && !showCoverLetter} />
            ))}
          </Stack>
        </FormSection>
      </Show>
      <FormActions>
        <Button startIcon={<Icon as={Send} />} id="btnSendApplication" type="submit" variant="primary" loading={isSubmitting}>Apply</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelApply" variant="outline" onClick={() => { void navigate(jobPagePath(form.jobId)) }} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

