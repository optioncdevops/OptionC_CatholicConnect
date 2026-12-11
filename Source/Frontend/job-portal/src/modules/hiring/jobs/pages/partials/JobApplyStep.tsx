import { useState, type ReactNode } from 'react'
import { Download, Save } from '@app/components/icons/fontAwesome'
import { useWatch, type Control, type UseFormGetFieldState, type UseFormGetValues, type UseFormSetValue, type UseFormTrigger } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { FormGrid, FormRadioGroup, FormSection, FormSpan, FormTextField } from '@app/components/formControls'
import { Row, Show } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { FormTemplateDetail, JobApplicationForm, JobDetail, JobFormValues } from '../../types/Job.types'
import { fromFormTemplate } from '../../utils/jobUtils'
import { JOB_APPLY_METHOD_OPTIONS, JOB_FIELD_LIMITS, JOB_FIELD_MODE_OPTIONS } from '../../validators/Job.validator'
import { JobLoadTemplateModal } from './JobLoadTemplateModal'
import { JobSaveTemplateModal, type TemplateSource } from './JobSaveTemplateModal'
import { QuestionBuilder } from './QuestionBuilder'

export interface JobApplyStepProps {
  /** The step bar (Back, Next, Save, Publish, Cancel), drawn as the footer of this step's panel. */
  footer?: ReactNode
  control: Control<JobFormValues>
  /** People apply on the employer's website: the link is asked for (and no form is built). */
  external: boolean
  /** The saved job; `undefined` on the add page before the first save (the form needs the job id). */
  job: JobDetail | undefined
  /** The saved application form (`GetJobForm`); `undefined` before the first save. */
  form: JobApplicationForm | undefined
  pageTitle: string
  /** The form is being saved: the builder waits. */
  busy: boolean
  setValue: UseFormSetValue<JobFormValues>
  getValues: UseFormGetValues<JobFormValues>
  trigger: UseFormTrigger<JobFormValues>
  getFieldState: UseFormGetFieldState<JobFormValues>
}

/**
 * Step 6, How To Apply: in Job Portal or on the employer's website (an https link), whether the résumé and the cover letter are required, optional or hidden,
 * and, in Job Portal, the questions of the application form (saved after the job). Load Template fills the builder from a template of the poster's unit; Save As
 * Template keeps the builder as a new template. Before the first save the builder only says so.
 */
export function JobApplyStep({ footer, control, external, job, form, pageTitle, busy, setValue, getValues, trigger, getFieldState }: JobApplyStepProps) {
  //#region Hooks
  const questions = useWatch({ control, name: 'questions' })
  //#endregion

  //#region States
  const [loading, setLoading] = useState(false)
  const [toSave, setToSave] = useState<TemplateSource | null>(null)
  //#endregion

  //#region Functions
  const locked = form?.isLocked ?? false
  //#endregion

  //#region Handlers
  const applyTemplate = (template: FormTemplateDetail) => {
    const values = fromFormTemplate(template)
    setValue('resumeMode', values.resumeMode, { shouldDirty: true })
    setValue('coverLetterMode', values.coverLetterMode, { shouldDirty: true })
    setValue('questions', values.questions, { shouldDirty: true })
  }

  const askTemplateName = async () => {
    if (await trigger('questions')) {
      const { resumeMode, coverLetterMode, questions: current } = getValues()
      setToSave({ resumeMode, coverLetterMode, questions: current })
      return
    }
    notify.error(pageTitle, collectFieldErrorMessages<JobFormValues>({ questions: getFieldState('questions').error }))
  }
  //#endregion

  //#region Render
  return (
    <FormSection footer={footer} id="sectionJobApply" title="How To Apply">
      <FormGrid cols={2}>
        <FormSpan>
          <FormRadioGroup control={control} id="rdoJobApplyMethod" name="applyMethod" legend="Apply" required inline options={JOB_APPLY_METHOD_OPTIONS} />
        </FormSpan>
        <Show when={external}>
          <FormSpan>
            <FormTextField control={control} id="txtJobApplyUrl" name="applyUrl" label="Application Link" type="url" required autoFocus placeholder="Enter application link (https://...)" maxLength={JOB_FIELD_LIMITS.applyUrl} />
          </FormSpan>
        </Show>
        <FormRadioGroup control={control} id="rdoJobResumeMode" name="resumeMode" legend="Résumé" required inline options={JOB_FIELD_MODE_OPTIONS} />
        <FormRadioGroup control={control} id="rdoJobCoverLetterMode" name="coverLetterMode" legend="Cover Letter" required inline options={JOB_FIELD_MODE_OPTIONS} />
      </FormGrid>
      <Show when={!external}>
        <Show when={job} fallback={
          <FormSection id="sectionApplicationQuestions" title="Application Questions" level="secondary">
            <Alert tone="info" title="Application Questions">Save the draft first: the questions of the application form can be added once the job is saved.</Alert>
          </FormSection>
        }>
          <QuestionBuilder
            control={control}
            locked={locked}
            disabled={busy}
            actions={
              <Row gap={2}>
                <Button id="btnLoadFormTemplate" variant="outline" size="sm" startIcon={<Icon as={Download} />} disabled={busy || locked} onClick={() => { setLoading(true) }}>Load Template</Button>
                <Button id="btnSaveAsFormTemplate" variant="outline" size="sm" startIcon={<Icon as={Save} />} disabled={busy} onClick={() => { void askTemplateName() }}>Save As Template</Button>
              </Row>
            }
          />
        </Show>
      </Show>
      <JobLoadTemplateModal open={loading} pageTitle={pageTitle} replaces={questions.length > 0} onClose={() => { setLoading(false) }} onLoad={applyTemplate} />
      <JobSaveTemplateModal source={toSave} pageTitle={pageTitle} onClose={() => { setToSave(null) }} />
    </FormSection>
  )
  //#endregion
}
