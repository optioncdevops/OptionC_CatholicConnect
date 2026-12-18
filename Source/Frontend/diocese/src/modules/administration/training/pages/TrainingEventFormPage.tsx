import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { ClipboardCheck, Save, Users, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormRichTextEditor, FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, MenuDropdown, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatAmount } from '@app/utilities/format'
import { formatDateTime, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useSaveTrainingEvent, useTrainingEventDetails, useTrainingSubCategories } from '../hooks/useTraining'
import type { TrainingEventFormValues } from '../types/Training.types'
import { TRAINING_ADD_TITLE, TRAINING_EDIT_TITLE, TRAINING_PATHS, emptyTrainingEvent, eventIdFromState, toTrainingEventInput } from '../utils/trainingUtils'
import { TRAINING_FIELD_LIMITS, TRAINING_STATES, trainingEventSchema } from '../validators/Training.validator'
import { TrainingSessionsCard } from './partials/TrainingSessionsCard'

/** The State options (code and name). */
const STATE_OPTIONS = TRAINING_STATES.map((state) => ({ value: state.value, label: `${state.label} (${state.value})` }))

/**
 * Add (`/add-training-event`) and edit (`/edit-training-event`, the id in `location.state`) a training event of the legacy school system
 * (legacy "Add Event" / "Edit Event"): its name, registration dates, content, category, sub category, time type, capacity, location and
 * sessions. The sub categories reload when the category changes. An edit also opens the event's registrations and the attendance of a
 * saved session; without Read/Write the page, the registrations and the attendance open in view mode. (The legacy "Print Sign In Sheet" opened an external legacy report and is not carried over.)
 */
export default function TrainingEventFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === TRAINING_PATHS.edit
  const id = isEdit ? eventIdFromState(location.state) : undefined
  const pageTitle = isEdit ? TRAINING_EDIT_TITLE : TRAINING_ADD_TITLE
  const access = useFeatureAccess(TRAINING_PATHS.list)
  const details = useTrainingEventDetails(id)
  const save = useSaveTrainingEvent()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  /** Whether the chosen category has sub categories (then one is required); read by the resolver at submit time. */
  const hasSubCategories = useRef(false)
  /** The event's current registrations (the capacity cannot go below them); read by the resolver at submit time. */
  const registrationCount = useRef(0)
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting, errors, isDirty } } = useForm<TrainingEventFormValues>({
    resolver: async (values, context, options) => zodResolver(trainingEventSchema(!isEdit, todayIsoDate(), hasSubCategories.current, registrationCount.current))(values, context, options),
    defaultValues: emptyTrainingEvent(),
    values: details.data ? details.data.values : undefined,
  })
  const [categoryId, subCategoryId, registrationStart, registrationEnd] = useWatch({ control, name: ['categoryId', 'subCategoryId', 'registrationStartDate', 'registrationEndDate'] })
  const subCategories = useTrainingSubCategories(toPositiveInt(categoryId))
  const subCategoryOptions = useMemo(() => subCategories.data ?? [], [subCategories.data])
  const clearSubCategory = useCallback(() => { setValue('subCategoryId', '') }, [setValue])
  //#endregion

  //#region Effects
  useEffect(() => { hasSubCategories.current = subCategoryOptions.length > 0 }, [subCategoryOptions])
  useEffect(() => { registrationCount.current = details.data?.registrationCount ?? 0 }, [details.data])
  // A sub category that is not one of the chosen category (or a category without sub categories) is cleared once the list has loaded.
  useClearStaleValue(!subCategories.isFetching && !subCategoryOptions.some((option) => option.value === subCategoryId), subCategoryId !== '', clearSubCategory)
  //#endregion

  //#region Handlers
  const handleValid = async (values: TrainingEventFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toTrainingEventInput(values, id)))
      void navigate(TRAINING_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (fieldErrors: FieldErrors<TrainingEventFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(fieldErrors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={TRAINING_PATHS.list} replace />
  if (details.isLoading) return <PageSpinner />
  if (details.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(details.error)}</Alert>
  if (isEdit && details.data && !details.data.found) return <Navigate to={TRAINING_PATHS.list} replace />

  const savedSessions = details.data?.savedSessions ?? []
  const toolbar = isEdit && id !== undefined ? (
    <Row gap={2} wrap>
      <Button id="btnViewRegistrations" variant="outline" startIcon={<Icon as={Users} />} onClick={() => { void navigate(TRAINING_PATHS.registrations, { state: { id } }) }}>
        {`Registrations (${formatAmount(details.data?.registrationCount ?? 0)})`}
      </Button>
      <MenuDropdown
        id="menuRecordAttendance"
        items={savedSessions.map((session) => ({
          key: String(session.id),
          id: `menuItemAttendance${String(session.id)}`,
          label: `Attendance For ${formatDateTime(session.startDateTime)}`,
          onSelect: () => { void navigate(TRAINING_PATHS.attendance, { state: { sessionId: session.id, eventId: id } }) },
        }))}
        render={(props) => <Button id="btnRecordAttendance" variant="outline" startIcon={<Icon as={ClipboardCheck} />} disabled={savedSessions.length === 0} {...props}>Record Attendance</Button>}
      />
    </Row>
  ) : undefined

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} actions={toolbar} />
      <Form id="formTrainingEvent" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionGeneralInformation" title="General Information">
          <FormGrid cols={3}>
            <FormTextField id="txtEventName" control={control} name="title" label="Event Name" required autoFocus placeholder="Enter event name" maxLength={TRAINING_FIELD_LIMITS.title} />
            <FormTextField id="dtpRegistrationStarts" control={control} name="registrationStartDate" label="Registration Starts" type="date" required placeholder="Select registration starts" min={isEdit ? undefined : todayIsoDate()} max={registrationEnd || undefined} />
            <FormTextField id="dtpRegistrationEnds" control={control} name="registrationEndDate" label="Registration Ends" type="date" required placeholder="Select registration ends" min={registrationStart || undefined} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContent" title="Content">
          <FormRichTextEditor id="txtaEventContent" control={control} name="description" label="Content" required placeholder="Enter content" />
        </FormSection>

        <FormSection id="sectionEventType" title="Event Type">
          <FormGrid cols={4}>
            <FormSelect id="ddlCategory" control={control} name="categoryId" label="Category" required clearable={false} placeholder="Select category" options={details.data?.categoryOptions ?? []} />
            <FormSelect id="ddlSubCategory" control={control} name="subCategoryId" label="Sub Category" required={subCategoryOptions.length > 0} disabled={categoryId === '' || subCategoryOptions.length === 0} loading={subCategories.isFetching} placeholder="Select sub category" options={subCategoryOptions} />
            <FormSelect id="ddlTimeType" control={control} name="timeOfDayId" label="Time Type" required clearable={false} searchable={false} placeholder="Select time type" options={details.data?.timeOfDayOptions ?? []} />
            <FormTextField id="txtCapacity" control={control} name="capacity" label="Capacity" required inputFormat="digits" inputMode="numeric" placeholder="Enter capacity" maxLength={TRAINING_FIELD_LIMITS.capacity} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionEventLocation" title="Event Location">
          <FormGrid cols={2}>
            <FormTextField id="txtEventCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={TRAINING_FIELD_LIMITS.city} />
            <FormSelect id="ddlEventState" control={control} name="state" label="State" required clearable={false} placeholder="Select state" options={STATE_OPTIONS} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionEventSessions" title="Event Sessions">
          <TrainingSessionsCard control={control} registrationStart={registrationStart} hasAttendance={(details.data?.attendanceCount ?? 0) > 0} error={errors.sessions?.message ?? errors.sessions?.root?.message} canWrite={access.canWrite} pageTitle={pageTitle} />
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveTrainingEvent" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelTrainingEvent" variant="outline" onClick={() => { void navigate(TRAINING_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
