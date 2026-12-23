import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { ArrowLeft, ArrowRight, Save, Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors, type Resolver } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, Stepper } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { JobPublishModal, type JobPublishTarget } from '../components/JobPublishModal'
import { useCreateJob, useJob, useJobApplicationForm, useJobAudience, useJobOptions, useSaveJobApplicationForm, useSaveJobAudience, useUpdateJob } from '../hooks/useJobs'
import type { JobApplicationForm, JobAudience, JobDetail, JobFormRouteState, JobFormValues, JobOptions } from '../types/Job.types'
import {
  JOB_PATHS, JOB_STEP_LABELS, JOB_STEPS, completedJobSteps, emptyJob, findHiringUnit, firstStepWithError, hiringUnitOptions, isDioceseHiring, jobActions, jobFormRouteState,
  lookupOptions, sameAudience, skillOptions, sameQuestions, toJobApplicationFormInput, toJobAudienceInput, toJobFormValues, toJobInput, toJobUpdateInput,
} from '../utils/jobUtils'
import { JOB_APPLY_METHOD, JOB_MESSAGES, JOB_STATE, invalidJobFields, jobSchema } from '../validators/Job.validator'
import { JobApplyStep } from './partials/JobApplyStep'
import { JobAudienceStep } from './partials/JobAudienceStep'
import { JobBasicsStep } from './partials/JobBasicsStep'
import { JobDatesContactStep } from './partials/JobDatesContactStep'
import { JobDescriptionStep } from './partials/JobDescriptionStep'
import { JobFilesStep } from './partials/JobFilesStep'
import { JobPlacePayStep } from './partials/JobPlacePayStep'
import { JobPreviewStep } from './partials/JobPreviewStep'
import { JobRequirementsStep } from './partials/JobRequirementsStep'

/** The index of each step of `JOB_STEPS`. */
const STEP = Object.freeze({ basics: 0, description: 1, requirements: 2, placePay: 3, datesContact: 4, apply: 5, audience: 6, files: 7, preview: 8 } as const)

/**
 * Add Job (`/add-job`) and Edit Job (`/edit-job`, the id in `location.state`): the job post in nine steps with a preview. A new job is saved as a Draft; its
 * questions, audience and files can be set once it is saved (the page then opens the saved job on the same step). A closed job cannot be changed and opens in Job Details.
 */
export default function JobFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === JOB_PATHS.edit
  const route = jobFormRouteState(isEdit ? state : null)
  if (isEdit && route.id === undefined) return <Navigate to={JOB_PATHS.list} replace />
  return <JobFormLoader key={`${pathname}-${String(route.id ?? 0)}`} route={route} />
}

/** Loads the options, the job, its application form and its audience, then shows the form with them (the form's starting values need all four). */
function JobFormLoader({ route }: { route: JobFormRouteState }) {
  //#region Hooks
  const options = useJobOptions()
  const existing = useJob(route.id)
  const applicationForm = useJobApplicationForm(route.id)
  const audience = useJobAudience(route.id)
  //#endregion

  //#region Render
  const pageTitle = route.id === undefined ? 'Add Job' : 'Edit Job'
  if (options.isLoading || (route.id !== undefined && (existing.isLoading || applicationForm.isLoading || audience.isLoading))) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
  if (route.id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  if (route.id !== undefined && (applicationForm.error || !applicationForm.data)) return <Alert tone="danger" title={pageTitle}>{errorMessage(applicationForm.error)}</Alert>
  if (route.id !== undefined && (audience.error || !audience.data)) return <Alert tone="danger" title={pageTitle}>{errorMessage(audience.error)}</Alert>
  if (existing.data?.state === JOB_STATE.closed) return <Navigate to={JOB_PATHS.details} replace state={{ id: existing.data.id }} />
  return <JobForm route={route} options={options.data} job={existing.data} form={applicationForm.data} audience={audience.data} pageTitle={pageTitle} />
}

interface JobFormProps {
  route: JobFormRouteState
  options: JobOptions | null | undefined
  /** The saved job, or `undefined` on the add page. */
  job: JobDetail | undefined
  /** The saved application form of the job, or `undefined` on the add page. */
  form: JobApplicationForm | undefined
  /** Who can see the saved job, or `undefined` on the add page. */
  audience: JobAudience | undefined
  pageTitle: string
}

/**
 * The stepped form: Back and Next move between the steps (Next checks the fields of the step), Save Draft saves at any step, Publish (on the Preview step only) saves and then asks when.
 * A save sends the audience first when it changed (with the version it was loaded with; a job changed since then is refused and the message shows in the form),
 * then the job, then the application form when its questions changed.
 */
function JobForm({ route, options, job, form, audience, pageTitle }: JobFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateJob()
  const update = useUpdateJob()
  const saveForm = useSaveJobApplicationForm()
  const saveAudience = useSaveJobAudience()
  //#endregion

  //#region States
  const [step, setStep] = useState(route.step)
  const [formError, setFormError] = useState<string>()
  // A Save Draft or Publish refused by a field rule: the step shows a note until the marked fields are fixed.
  const [saveRefused, setSaveRefused] = useState(false)
  const [toPublish, setToPublish] = useState<JobPublishTarget | null>(route.publish && job ? { id: job.id, title: job.title } : null)
  //#endregion

  //#region Form
  const units = useMemo(() => options?.hiringUnits ?? [], [options])
  // The starting values are taken once, when the page opens: a later read of the job (a refresh after Duplicate, a file upload, the window regaining focus)
  // never replaces what the poster typed. A save resets the form to what was saved.
  const [startValues] = useState(() => (job ? toJobFormValues(job, form, audience) : emptyJob(options)))
  // The questions are checked only when people apply in Job Portal (the builder is hidden otherwise); a locked form takes only optional new questions.
  const formLocked = form?.isLocked ?? false
  const resolver = useCallback<Resolver<JobFormValues>>(
    (data, context, resolverOptions) => zodResolver(jobSchema(formLocked, data.applyMethod === JOB_APPLY_METHOD.jobPortal))(data, context, resolverOptions),
    [formLocked],
  )
  const { control, handleSubmit, trigger, getValues, getFieldState, setValue, reset, formState: { isSubmitting, isDirty, errors } } = useForm<JobFormValues>({
    resolver, defaultValues: startValues,
  })
  const hiringUnit = useWatch({ control, name: 'hiringUnit' })
  const applyMethod = useWatch({ control, name: 'applyMethod' })
  const values = useWatch({ control })
  const lookups = useMemo(() => ({
    hiringUnits: hiringUnitOptions(units),
    categories: lookupOptions(options?.categories ?? []),
    employmentTypes: lookupOptions(options?.employmentTypes ?? []),
    workplaceTypes: lookupOptions(options?.workplaceTypes ?? []),
    experienceLevels: lookupOptions(options?.experienceLevels ?? []),
    educationLevels: lookupOptions(options?.educationLevels ?? []),
    skills: skillOptions(options?.skills ?? [], job?.skills),
  }), [options, units, job])
  //#endregion

  //#region Functions
  const previousUnit = useRef(hiringUnit)
  const canPublish = job === undefined || jobActions(job.state).publish || job.state === JOB_STATE.scheduled
  const saveLabel = job === undefined || job.state === JOB_STATE.draft ? 'Save Draft' : 'Save'
  const isLastStep = step === JOB_STEPS.length - 1
  const invalidFields = useMemo(() => invalidJobFields(values, formLocked, applyMethod === JOB_APPLY_METHOD.jobPortal), [values, formLocked, applyMethod])
  const completedSteps = useMemo(() => completedJobSteps(step, invalidFields), [step, invalidFields])
  const showSaveRefused = saveRefused && Object.keys(errors).length > 0
  //#endregion

  //#region Effects
  // Choosing another unit proposes its location, unless the poster typed a location of their own.
  useEffect(() => {
    if (previousUnit.current === hiringUnit) return
    const before = findHiringUnit(units, previousUnit.current)?.defaultLocation ?? ''
    previousUnit.current = hiringUnit
    const proposed = findHiringUnit(units, hiringUnit)?.defaultLocation
    const location = getValues('location')
    if (proposed && (location.trim() === '' || location === before)) setValue('location', proposed, { shouldDirty: true })
  }, [hiringUnit, units, getValues, setValue])
  //#endregion

  //#region Handlers
  const goToList = () => { void navigate(JOB_PATHS.list) }

  const goNext = async () => {
    const fields = JOB_STEPS[step]?.fields ?? []
    if (fields.length === 0 || await trigger([...fields])) {
      setStep((current) => Math.min(current + 1, JOB_STEPS.length - 1))
      return
    }
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const saveWith = (publishAfter: boolean) => async (v: JobFormValues) => {
    setFormError(undefined)
    setSaveRefused(false)
    try {
      if (job === undefined) {
        const result = await create.mutateAsync(toJobInput(v, units))
        notify.result(pageTitle, result)
        reset(v)
        if (typeof result.data === 'number') void navigate(JOB_PATHS.edit, { replace: true, state: { id: result.data, step, publish: publishAfter } })
        return
      }
      // The audience first: it sends the version it was loaded with, and the other saves change the job's version.
      if (audience && !sameAudience(v, audience)) notify.result(pageTitle, await saveAudience.mutateAsync(toJobAudienceInput(audience, v)))
      if (!publishAfter || isDirty) notify.result(pageTitle, await update.mutateAsync(toJobUpdateInput(job.id, v, units)))
      if (form && v.applyMethod === JOB_APPLY_METHOD.jobPortal && !sameQuestions(v.questions, form.questions)) {
        notify.result(pageTitle, await saveForm.mutateAsync(toJobApplicationFormInput(job.id, v.questions)))
      }
      reset(v)
      if (publishAfter) setToPublish({ id: job.id, title: v.title.trim() })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (invalid: FieldErrors<JobFormValues>) => {
    const errorStep = firstStepWithError(Object.keys(invalid))
    if (errorStep !== undefined) setStep(errorStep)
    setSaveRefused(true)
    notify.error(pageTitle, collectFieldErrorMessages(invalid))
  }
  //#endregion

  //#region Render
  const actions = (
    <FormActions variant="footer">
      <Button startIcon={<Icon as={ArrowLeft} />} id="btnJobStepBack" variant="outline" disabled={step === 0 || isSubmitting} onClick={() => { setStep((current) => Math.max(current - 1, 0)) }}>Back</Button>
      <Show when={!isLastStep}>
        <Button endIcon={<Icon as={ArrowRight} />} id="btnJobStepNext" variant="outline" disabled={isSubmitting} onClick={() => { void goNext() }}>Next</Button>
      </Show>
      <Button startIcon={<Icon as={Save} />} id="btnSaveJob" type="submit" variant="primary" loading={isSubmitting}>{saveLabel}</Button>
      <Show when={canPublish && isLastStep}>
        <Button startIcon={<Icon as={Send} />} id="btnPublishJob" variant="success" disabled={isSubmitting} onClick={() => { void handleSubmit(saveWith(true), handleInvalid)() }}>Publish</Button>
      </Show>
      <Button startIcon={<Icon as={X} />} id="btnCancelJob" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
    </FormActions>
  )

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Stepper steps={[...JOB_STEP_LABELS]} current={step} onStepClick={setStep} idPrefix="btnJobStep" completed={completedSteps} />
      <Form id="formJob" onSubmit={(e) => { void handleSubmit(saveWith(false), handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}
        note={showSaveRefused ? <Alert id="alertJobSaveRefused" tone="warning" title={pageTitle}>{JOB_MESSAGES.saveRefused}</Alert> : undefined}>
        <FormRequiredNote id="txtRequiredNote" />
        <Show when={step === STEP.basics}>
          <JobBasicsStep footer={actions} control={control} hiringUnits={lookups.hiringUnits} categories={lookups.categories} employmentTypes={lookups.employmentTypes} showCuriaOffice={isDioceseHiring(units, hiringUnit)} />
        </Show>
        <Show when={step === STEP.description}>
          <JobDescriptionStep footer={actions} control={control} />
        </Show>
        <Show when={step === STEP.requirements}>
          <JobRequirementsStep footer={actions} control={control} experienceLevels={lookups.experienceLevels} educationLevels={lookups.educationLevels} skills={lookups.skills} />
        </Show>
        <Show when={step === STEP.placePay}>
          <JobPlacePayStep footer={actions} control={control} workplaceTypes={lookups.workplaceTypes} />
        </Show>
        <Show when={step === STEP.datesContact}>
          <JobDatesContactStep footer={actions} control={control} />
        </Show>
        <Show when={step === STEP.apply}>
          <JobApplyStep footer={actions}
            control={control}
            external={applyMethod === JOB_APPLY_METHOD.externalLink}
            job={job}
            form={form}
            pageTitle={pageTitle}
            busy={isSubmitting}
            setValue={setValue}
            getValues={getValues}
            trigger={trigger}
            getFieldState={getFieldState}
          />
        </Show>
        <Show when={step === STEP.audience}>
          <JobAudienceStep footer={actions} control={control} setValue={setValue} job={job} audience={audience} pageTitle={pageTitle} busy={isSubmitting} />
        </Show>
        <Show when={step === STEP.files}>
          <JobFilesStep footer={actions} job={job} pageTitle={pageTitle} busy={isSubmitting} />
        </Show>
        <Show when={step === STEP.preview}>
          <JobPreviewStep footer={actions} control={control} options={options} job={job} />
        </Show>
      </Form>
      <JobPublishModal
        job={toPublish}
        pageTitle={pageTitle}
        onClose={() => { setToPublish(null) }}
        onPublished={(id) => { void navigate(JOB_PATHS.details, { state: { id } }) }}
        onAudience={() => { setToPublish(null); setStep(STEP.audience) }}
      />
    </Stack>
  )
  //#endregion
}
