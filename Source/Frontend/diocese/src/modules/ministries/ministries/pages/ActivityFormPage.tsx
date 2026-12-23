import { useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormMultiSelect, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { isoDatePart } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useActivity, useActivityOptions, useSaveActivity } from '../hooks/useActivities'
import type { ActivityFormValues } from '../types/Activity.types'
import { ACTIVITY_PATHS, ACTIVITY_TITLE, activityStateFromLocation, emptyActivity, toActivityFormValues, toActivityInput, toOrganizerOptions, type ActivityLocationState } from '../utils/activityUtils'
import { ACTIVITY_FIELD_LIMITS, ACTIVITY_STATUS_OPTIONS, activitySchema } from '../validators/Activity.validator'

/**
 * Add and edit one activity of a ministry body or a program (legacy `add-parish-activities`): the title, the date and start time, the status, the objective, the sponsor, the
 * participants, the expenses, the results and the people who head it. The owner (and, on an edit, the activity) come in the router state; the people are searched on the server as the
 * user types (at most 50 come back, the people already chosen stay in the list).
 */
function ActivityForm({ target }: { target: ActivityLocationState }) {
  //#region Hooks
  const { owner, ownerId, id } = target
  const navigate = useNavigate()
  const access = useFeatureAccess(owner.listPath)
  const existing = useActivity(owner, id)
  const save = useSaveActivity(owner, ownerId, id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [search, setSearch] = useState('')
  //#endregion

  //#region Form
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const people = useActivityOptions(owner, ownerId, debouncedSearch)
  const establishedOn = isoDatePart(existing.data?.ownerEstablishedOn ?? people.data?.owner?.establishedOn)
  const schema = useMemo(() => activitySchema(establishedOn), [establishedOn])
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<ActivityFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyActivity(),
    values: existing.data ? toActivityFormValues(existing.data) : undefined,
  })
  //#endregion

  //#region Functions
  const organizerOptions = toOrganizerOptions(people.data?.people ?? [], existing.data?.organizers ?? [])
  const goBack = () => { void navigate(owner.editPath, { state: { id: ownerId, tab: 'activities' } }) }
  //#endregion

  //#region Handlers
  const handleValid = async (values: ActivityFormValues) => {
    setFormError(undefined)
    try {
      notify.result(ACTIVITY_TITLE, await save.mutateAsync(toActivityInput(values)))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ActivityFormValues>) => {
    notify.error(ACTIVITY_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (id !== undefined && existing.isLoading) return <PageSpinner />
  if (id !== undefined && existing.error) return <Alert tone="danger" title={ACTIVITY_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={target.id !== undefined ? 'Edit Activity' : 'Add Activity'} />
      <Form id="formActivity" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={ACTIVITY_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionActivityInformation" title="Basic Information">
          <FormGrid cols={4}>
            <FormSpan>
              <FormTextField id="txtActivityTitle" control={control} name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={ACTIVITY_FIELD_LIMITS.title} />
            </FormSpan>
            <FormTextField id="dtpActivityDate" control={control} name="startDate" label="Date" type="date" wideYearRange required placeholder="Select date" min={establishedOn || undefined} />
            <FormTextField id="dtpActivityStartTime" control={control} name="startTime" label="Start Time" type="time" required placeholder="Select start time" />
            <FormSelect id="ddlActivityStatus" control={control} name="status" label="Status" required placeholder="Select status" options={[...ACTIVITY_STATUS_OPTIONS]} />
            <FormTextField id="txtActivitySponsoredBy" control={control} name="sponsoredBy" label="Sponsored By" placeholder="Enter sponsor" maxLength={ACTIVITY_FIELD_LIMITS.sponsoredBy} />
            <FormSpan>
              <FormMultiSelect
                id="ddlActivityOrganizers"
                control={control}
                name="organizerIds"
                label="Headed By"
                required
                placeholder="Select people"
                options={organizerOptions}
                onSearch={setSearch}
                loading={people.isFetching}
              />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionActivityParticipants" title="Participants And Expenses">
          <FormGrid cols={2}>
            <FormTextField id="txtActivityMen" control={control} name="participantsMen" label="Men" type="number" required placeholder="Enter number of men" min={0} max={ACTIVITY_FIELD_LIMITS.participantsMax} />
            <FormTextField id="txtActivityWomen" control={control} name="participantsWomen" label="Women" type="number" required placeholder="Enter number of women" min={0} max={ACTIVITY_FIELD_LIMITS.participantsMax} />
            <FormTextField id="txtActivityChildren" control={control} name="participantsChildren" label="Children" type="number" required placeholder="Enter number of children" min={0} max={ACTIVITY_FIELD_LIMITS.participantsMax} />
            <FormTextField id="txtActivityExpenses" control={control} name="expenses" label="Expenses" type="number" required placeholder="Enter expenses" min={0} max={ACTIVITY_FIELD_LIMITS.expensesMax} step="0.01" />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionActivityDetails" title="Objective And Results">
          <FormGrid cols={1}>
            <FormTextarea id="txtaActivityObjective" control={control} name="objective" label="Objective" placeholder="Enter objective" rows={3} maxLength={ACTIVITY_FIELD_LIMITS.text} />
            <FormTextarea id="txtaActivityResults" control={control} name="resultsAchieved" label="Results Achieved" placeholder="Enter results achieved" rows={3} maxLength={ACTIVITY_FIELD_LIMITS.text} />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveActivity" type="submit" variant="primary" loading={save.isPending}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelActivity" variant="outline" onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** The add and edit screen of an activity (`/add-activity` and `/edit-activity`): the owner and the id come in `location.state`; without them the screen returns to the dashboard. */
export default function ActivityFormPage() {
  const location = useLocation()
  const target = activityStateFromLocation(location.state)
  const isEdit = location.pathname === ACTIVITY_PATHS.edit
  if (!target || (isEdit && target.id === undefined)) return <Navigate to="/" replace />
  return <ActivityForm key={`${target.owner.key}-${String(target.ownerId)}-${String(target.id ?? 0)}`} target={isEdit ? target : { owner: target.owner, ownerId: target.ownerId }} />
}
