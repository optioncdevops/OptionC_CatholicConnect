import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormMultiSelect, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { isoDatePart } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useActivity, useActivityOptions, useCreateActivity, useUpdateActivity } from '../hooks/useActivities'
import type { ActivityFormValues, ActivityRouteState } from '../types/Activity.types'
import {
  ACTIVITY_PARENTS, ACTIVITY_STATUS_OPTIONS, activityListTarget, activityStateFrom, emptyActivity, toActivityFormValues, toActivityInput, toActivityUpdateInput,
} from '../utils/activityUtils'
import { ACTIVITY_FIELD_LIMITS, activitySchema } from '../validators/Activity.validator'

const PAGE_TITLE = 'Activity Details'

/** Add (`/add-activity`) and edit (`/edit-activity`) one activity; the parent kind, the parent and the activity come in `location.state`. */
export default function ActivityFormPage() {
  const { pathname, state } = useLocation()
  const route = activityStateFrom(state)
  const isEdit = pathname === '/edit-activity'
  if (!route || (isEdit && route.id === undefined)) return <Navigate to="/activities" replace />
  return <ActivityForm key={`${pathname}-${route.kind}-${String(route.parentId ?? 0)}-${String(route.id ?? 0)}`} route={isEdit ? route : { ...route, id: undefined }} />
}

/**
 * The activity form (legacy `AddActivities`): the title, the date and start time (not before the parent's establishment date), the status, Headed By (the
 * ministries of the parish for a church or program activity, the active members for a ministry), the scope,
 * the sponsor, the participants, the expenses and the results, saved as one JSON body. Read only when the role may not write on the parent page or the parent
 * is inactive. Cancel and a saved form return to the list of the parent.
 */
function ActivityForm({ route }: { route: ActivityRouteState }) {
  //#region Hooks
  const navigate = useNavigate()
  const { kind, parentId, id } = route
  const access = useFeatureAccess(ACTIVITY_PARENTS[kind].menuPath)
  const options = useActivityOptions(kind, parentId)
  const existing = useActivity(kind, id)
  const create = useCreateActivity(kind)
  const update = useUpdateActivity(kind)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const establishedOn = isoDatePart(options.data?.parent.establishedOn)
  const schema = useMemo(() => activitySchema(establishedOn), [establishedOn])
  const values = useMemo(() => (existing.data ? toActivityFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<ActivityFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyActivity(),
    values,
  })
  const headedByOptions = useMemo(() => {
    const choices = (options.data?.headedBy ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))
    const missing = (existing.data?.organizers ?? []).filter((organizer) => !choices.some((choice) => choice.value === idToText(organizer.id)))
    return [...choices, ...missing.map((organizer) => ({ value: idToText(organizer.id), label: organizer.name }))]
  }, [options.data, existing.data])
  const canWrite = access.canWrite && options.data?.parent.isActive === true
  //#endregion

  //#region Functions
  const goToList = () => {
    const target = activityListTarget(route)
    void navigate(target.path, { state: target.state })
  }
  //#endregion

  //#region Handlers
  const handleValid = async (v: ActivityFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toActivityInput(parentId, v)) : await update.mutateAsync(toActivityUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ActivityFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form note={!options.data.parent.isActive ? <Alert tone="info" title={PAGE_TITLE}>This group is inactive, so its activities are read only.</Alert> : undefined} id="formActivity" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionActivity" title={options.data.parent.name}>
          <FormGrid cols={4} compact>
            <FormSpan span={2}>
              <FormTextField control={control} id="txtActivityTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={ACTIVITY_FIELD_LIMITS.title} />
            </FormSpan>
            <FormTextField control={control} id="dtpStartsAt" name="startsAt" label="Date And Start Time" type="datetime-local" required placeholder="Select date and start time" min={establishedOn === '' ? undefined : `${establishedOn}T00:00`} />
            <FormSelect control={control} id="ddlActivityStatus" name="status" label="Status" placeholder="Yet To Start" options={[...ACTIVITY_STATUS_OPTIONS]} />
            <FormSpan span={2}>
              <FormMultiSelect control={control} id="ddlHeadedBy" name="organizerIds" label="Headed By" required placeholder="Select headed by" options={headedByOptions} />
            </FormSpan>
            <FormTextField control={control} id="txtSponsoredBy" name="sponsoredBy" label="Sponsored By" placeholder="Enter sponsored by" maxLength={ACTIVITY_FIELD_LIMITS.sponsor} />
            <FormTextField control={control} id="txtExpenses" name="expenses" label="Expenses" inputMode="decimal" placeholder="Enter expenses" />
            <FormTextField control={control} id="txtParticipantsMen" name="participantsMen" label="Participants Men" inputMode="numeric" placeholder="Enter participants men" maxLength={ACTIVITY_FIELD_LIMITS.participantsDigits} />
            <FormTextField control={control} id="txtParticipantsWomen" name="participantsWomen" label="Participants Women" inputMode="numeric" placeholder="Enter participants women" maxLength={ACTIVITY_FIELD_LIMITS.participantsDigits} />
            <FormTextField control={control} id="txtParticipantsChildren" name="participantsChildren" label="Participants Children" inputMode="numeric" placeholder="Enter participants children" maxLength={ACTIVITY_FIELD_LIMITS.participantsDigits} />
          </FormGrid>
          <FormGrid cols={2} compact>
            <FormTextarea control={control} id="txtaScope" name="scope" label="Scope Or Objective" placeholder="Enter scope or objective" rows={4} maxLength={ACTIVITY_FIELD_LIMITS.text} />
            <FormTextarea control={control} id="txtaResults" name="results" label="Results Achieved" placeholder="Enter results achieved" rows={4} maxLength={ACTIVITY_FIELD_LIMITS.text} />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveActivity" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelActivity" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
