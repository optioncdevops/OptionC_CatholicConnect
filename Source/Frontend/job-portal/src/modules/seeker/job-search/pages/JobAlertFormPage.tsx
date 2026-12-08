import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { PageHeader, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddJobAlert, useJobAlert, useJobAlerts, useUpdateJobAlert } from '../hooks/useJobAlerts'
import { useJobFilters } from '../hooks/useJobSearch'
import type { JobAlertFormValues, JobAlertSummary } from '../types/JobAlert.types'
import type { JobFilterOptions } from '../types/JobSearch.types'
import { JOB_ALERT_PATHS, jobAlertFormFromState, jobAlertIdFromState, toJobAlertFormValues, toJobAlertInput, withStoredOption } from '../utils/jobAlertUtils'
import { lookupOptions } from '../utils/jobSearchUtils'
import { JOB_ALERT_FREQUENCY_OPTIONS, JOB_ALERT_HINTS, JOB_ALERT_LIMITS, jobAlertSchema } from '../validators/JobAlert.validator'
import { HIRING_KIND_OPTIONS } from '../validators/JobSearch.validator'

/**
 * Add Job Alert (`/add-job-alert`, the starting search and filters of Save As Alert in `location.state`) and Edit Job Alert (`/edit-job-alert`, the alert id in
 * `location.state`), Job Seekers only (PHASE.md JP6 A1, D6-2): Alert Name, Frequency (Daily, Weekly), Keywords and the Find Jobs filters (Category, Employment
 * Type, Workplace Type, Hiring For, Diocese) with the option lists of `GetJobFilters`. Save returns to Job Alerts; a refused save (the name taken, the limit of
 * 10, a filter no longer valid) stays on the page with the API's message.
 */
export default function JobAlertFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === JOB_ALERT_PATHS.edit
  const id = isEdit ? jobAlertIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to={JOB_ALERT_PATHS.list} replace />
  return <JobAlertLoader key={`${pathname}-${String(id ?? 0)}`} id={id} startState={state} />
}

/** Loads the filter lists and (edit) the alert and its row of the list, then shows the form with them. */
function JobAlertLoader({ id, startState }: { id: number | undefined; startState: unknown }) {
  //#region Hooks
  const filterOptions = useJobFilters()
  const existing = useJobAlert(id)
  const alerts = useJobAlerts()
  //#endregion

  //#region States
  /** The starting values of a new alert, read once from `location.state`. */
  const [initial] = useState(() => jobAlertFormFromState(startState))
  //#endregion

  //#region Functions
  const pageTitle = id === undefined ? 'Add Job Alert' : 'Edit Job Alert'
  const defaults = useMemo(() => (existing.data ? toJobAlertFormValues(existing.data) : initial), [existing.data, initial])
  /** The alert's own row of the list: the names of a stored category or diocese that is not in the filter lists any more. */
  const summary = useMemo(() => alerts.data?.find((row) => row.id === id)?.summary, [alerts.data, id])
  //#endregion

  //#region Render
  if (filterOptions.isLoading || (id !== undefined && (existing.isLoading || alerts.isLoading))) return <PageSpinner />
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  return <JobAlertForm id={id} defaults={defaults} options={filterOptions.data} optionsError={filterOptions.error} summary={summary} pageTitle={pageTitle} />
  //#endregion
}

interface JobAlertFormProps {
  /** The alert's id on the edit page, `undefined` on the add page. */
  id: number | undefined
  defaults: JobAlertFormValues
  options: JobFilterOptions | null | undefined
  /** A failed load of the filter lists (shown above the form; the form still works). */
  optionsError: Error | null
  summary: JobAlertSummary | undefined
  pageTitle: string
}

/** The alert form: the alert and its filters in one card; Save, then back to Job Alerts. */
function JobAlertForm({ id, defaults, options, optionsError, summary, pageTitle }: JobAlertFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const add = useAddJobAlert()
  const update = useUpdateJobAlert()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<JobAlertFormValues>({ resolver: zodResolver(jobAlertSchema), defaultValues: defaults })
  //#endregion

  //#region Functions
  const categories = useMemo(() => withStoredOption(lookupOptions(options?.categories), defaults.categoryId, summary?.categoryName), [options, defaults.categoryId, summary])
  const employmentTypes = useMemo(() => lookupOptions(options?.employmentTypes), [options])
  const workplaceTypes = useMemo(() => lookupOptions(options?.workplaceTypes), [options])
  const dioceses = useMemo(() => withStoredOption(lookupOptions(options?.dioceses), defaults.dioceseId, summary?.dioceseName), [options, defaults.dioceseId, summary])
  //#endregion

  //#region Handlers
  const goToList = () => { void navigate(JOB_ALERT_PATHS.list) }

  const handleValid = async (values: JobAlertFormValues) => {
    setFormError(undefined)
    try {
      const input = toJobAlertInput(values)
      notify.result(pageTitle, id === undefined ? await add.mutateAsync(input) : await update.mutateAsync({ ...input, id }))
      reset(values)
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<JobAlertFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      {optionsError ? <Alert tone="danger" title={pageTitle}>{errorMessage(optionsError)}</Alert> : null}
      <Form id="formJobAlert" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionJobAlertDetails" title="Alert Details">
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtJobAlertName" name="name" label="Alert Name" required autoFocus placeholder="Enter alert name" maxLength={JOB_ALERT_LIMITS.name} />
            <FormRadioGroup control={control} id="rdoJobAlertFrequency" name="frequency" legend="Frequency" options={JOB_ALERT_FREQUENCY_OPTIONS} inline required />
            <FormSpan>
              <FormTextField control={control} id="txtJobAlertKeywords" name="search" label="Keywords" placeholder="Enter keywords" maxLength={JOB_ALERT_LIMITS.search} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionJobAlertFilters" title="Filters">
          <Text id="txtJobAlertFormHint" tone="muted">{JOB_ALERT_HINTS.form}</Text>
          <FormGrid cols={2}>
            <FormSelect control={control} id="ddlJobAlertCategory" name="categoryId" label="Category" placeholder="Select category" options={categories} />
            <FormSelect control={control} id="ddlJobAlertHiringKind" name="hiringKind" label="Hiring For" placeholder="Select hiring for" options={HIRING_KIND_OPTIONS} searchable={false} />
            <FormMultiSelect control={control} id="ddlJobAlertEmploymentTypes" name="employmentTypeIds" label="Employment Type" placeholder="Select employment type" options={employmentTypes} />
            <FormMultiSelect control={control} id="ddlJobAlertWorkplaceTypes" name="workplaceTypeIds" label="Workplace Type" placeholder="Select workplace type" options={workplaceTypes} />
            <FormSelect control={control} id="ddlJobAlertDiocese" name="dioceseId" label="Diocese" placeholder="Select diocese" options={dioceses} />
          </FormGrid>
        </FormSection>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveJobAlert" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelJobAlert" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
