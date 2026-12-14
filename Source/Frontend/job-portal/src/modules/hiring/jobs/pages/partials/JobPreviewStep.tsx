import { useMemo, type ReactNode } from 'react'
import { useWatch, type Control } from 'react-hook-form'
import { FormSection } from '@app/components/formControls'
import { Stack } from '@app/components/layout'
import { ApplicationFormView } from '../../components/ApplicationFormView'
import { JobAudienceView } from '../../components/JobAudienceView'
import { JobPicture } from '../../components/JobPicture'
import { JobReadView } from '../../components/JobReadView'
import type { JobDetail, JobFormValues, JobOptions } from '../../types/Job.types'
import { toAudienceView, toFormQuestions, toJobViewFromForm } from '../../utils/jobUtils'
import { JOB_APPLY_METHOD } from '../../validators/Job.validator'

export interface JobPreviewStepProps {
  /** The step bar (Back, Next, Save, Publish, Cancel), drawn as the footer of this step's panel. */
  footer?: ReactNode
  control: Control<JobFormValues>
  options: JobOptions | null | undefined
  /** The saved job (its cover photo or the employer logo); `undefined` before the first save. */
  job: JobDetail | undefined
}

/**
 * Step 9, Preview: the job as a seeker will read it, built from what is typed now (saved or not), with the stored cover photo or the employer logo, the
 * application form (answers that screen out marked for the poster) and who can see it.
 */
export function JobPreviewStep({ footer, control, options, job }: JobPreviewStepProps) {
  //#region Hooks
  const values = useWatch({ control }) as JobFormValues
  //#endregion

  //#region Functions
  const view = useMemo(() => toJobViewFromForm(values, options, job?.skills), [values, options, job])
  const questions = useMemo(() => toFormQuestions(values.questions, false), [values.questions])
  const audience = useMemo(() => toAudienceView(values), [values])
  //#endregion

  //#region Render
  return (
    <FormSection footer={footer} id="sectionJobPreview" title="Preview" description="This is how seekers will see the job. Nothing here is saved until you save the draft or publish.">
      <Stack gap={6}>
        {job ? <JobPicture jobId={job.id} title={job.title} hasCover={job.hasCover} hasEmployerLogo={job.hasEmployerLogo} /> : null}
        <JobReadView idPrefix="jobPreview" view={view} level="secondary" />
        {job && values.applyMethod === JOB_APPLY_METHOD.jobPortal ? <ApplicationFormView idPrefix="jobPreview" questions={questions} level="secondary" /> : null}
        {job ? <JobAudienceView idPrefix="jobPreview" view={audience} level="secondary" /> : null}
      </Stack>
    </FormSection>
  )
  //#endregion
}
