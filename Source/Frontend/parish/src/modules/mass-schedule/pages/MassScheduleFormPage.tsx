import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckboxGroup, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateMassSchedule, useMassChurches, useMassSchedule, useMassScheduleOptions, useUpdateMassSchedule } from '../hooks/useMassSchedule'
import type { MassScheduleFormValues, MassScheduleRouteState } from '../types/MassSchedule.types'
import {
  dayOptionsFor, emptyMassSchedule, isDatedType, lookupOptions, massScheduleStateFrom, toMassScheduleFormValues, toMassScheduleInput, toMassScheduleUpdateInput,
} from '../utils/massScheduleUtils'
import { MASS_SCHEDULE_FIELD_LIMITS, massScheduleSchema } from '../validators/MassSchedule.validator'
import { MassTimesCard } from './partials/MassTimesCard'

const PAGE_TITLE = 'Mass Schedule Details'

/** Add (`/add-mass-schedule-entry`) and edit (`/edit-mass-schedule-entry`) one schedule; the church and the schedule come in `location.state`. */
export default function MassScheduleFormPage() {
  const { pathname, state } = useLocation()
  const route = massScheduleStateFrom(state)
  const isEdit = pathname === '/edit-mass-schedule-entry'
  if (!route || (isEdit && route.id === undefined)) return <Navigate to="/mass-schedule" replace />
  return <MassScheduleForm key={`${pathname}-${String(route.churchId)}-${String(route.id ?? 0)}`} route={isEdit ? route : { ...route, id: undefined }} />
}

/**
 * The schedule form (legacy `AddMassSchedule`): the type (fixed once saved), the days of a weekly or monthly schedule, the date and the description of a feast
 * celebration or a special service, and the times (each with a place of the parish and a language), saved as one JSON body. Cancel and a saved form return to
 * the schedule of the church.
 */
function MassScheduleForm({ route }: { route: MassScheduleRouteState }) {
  //#region Hooks
  const navigate = useNavigate()
  const { churchId, id } = route
  const access = useFeatureAccess('/mass-schedule')
  const churches = useMassChurches()
  const options = useMassScheduleOptions()
  const existing = useMassSchedule(id)
  const create = useCreateMassSchedule()
  const update = useUpdateMassSchedule()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const days = useMemo(() => options.data?.days ?? [], [options.data])
  const schema = useMemo(() => massScheduleSchema(days), [days])
  const values = useMemo(() => (existing.data ? toMassScheduleFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<MassScheduleFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyMassSchedule(),
    values,
  })
  const typeId = useWatch({ control, name: 'typeId' })
  const dayChoices = useMemo(() => dayOptionsFor(days, typeId), [days, typeId])
  const typeChoices = useMemo(() => lookupOptions(options.data?.types ?? []), [options.data])
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/edit-mass-schedule', { state: { churchId } }) }
  //#endregion

  //#region Handlers
  const handleValid = async (v: MassScheduleFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined
        ? await create.mutateAsync(toMassScheduleInput(churchId, days, v))
        : await update.mutateAsync(toMassScheduleUpdateInput(id, days, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MassScheduleFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (!access.canWrite) return <Navigate to="/view-mass-schedule" state={{ churchId }} replace />
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  const churchName = existing.data?.churchName ?? churches.data?.find((item) => item.id === churchId)?.name ?? 'Schedule'

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formMassSchedule" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionMassSchedule" title={churchName}>
          <FormGrid>
            <FormSelect control={control} id="ddlMassType" name="typeId" label="Type" required placeholder="Select type" options={typeChoices} disabled={id !== undefined} />
            <Show when={isDatedType(typeId)}>
              <FormTextField control={control} id="dtpScheduleDate" name="scheduleDate" label="Date" type="date" required placeholder="Select date" />
            </Show>
            <Show when={dayChoices.length > 0}>
              <FormSpan>
                <FormCheckboxGroup control={control} id="chkMassDays" name="dayIds" legend="Days" inline options={dayChoices} />
              </FormSpan>
            </Show>
            <FormSpan>
              <FormTextField control={control} id="txtDescription" name="description" label="Description" required={isDatedType(typeId)} placeholder="Enter description" maxLength={MASS_SCHEDULE_FIELD_LIMITS.text} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionMassTimes" title="Times">
          <MassTimesCard control={control} places={options.data.places} languages={options.data.languages} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        </FormSection>

        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveMassSchedule" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelMassSchedule" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}