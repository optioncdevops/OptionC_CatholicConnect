import { useMemo, useState } from 'react'
import { Save, X, CalendarDays, HandCoins, ListChecks } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormNativeSelect, FormRequiredNote, FormSection, FormSwitch, FormTextField, FormTextarea } from '@app/components/form'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateEvent, useEvent, useUpdateEvent } from '../hooks/useEvents'
import type { EventFormValues } from '../types/Event.types'
import { EVENT_PATHS, EVENT_STATUS_OPTIONS, emptyEvent, eventIdFromState, toCreateInput, toFormValues, toUpdateInput } from '../utils/eventUtils'
import { EVENT_FIELD_LIMITS, eventSchema } from '../validators/Event.validator'
import { EventImagesSection } from './partials/EventImagesSection'
import { EventItemsTable } from './partials/EventItemsTable'

/**
 * Add (`/events/add`) and edit (`/events/edit`, the id in `location.state`) an event (legacy EMS event editor): the details, the status, the
 * fund-raising switch with its target amount, the global-share switch and the items, saved together (the item list is sent whole). The start
 * date cannot be before today on an add only. An add opens the edit page of the new event, where the images are uploaded and deleted.
 */
export default function EventFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname, state: routeState } = useLocation()
  const isEdit = pathname === EVENT_PATHS.edit
  const id = isEdit ? eventIdFromState(routeState) : undefined
  const access = useFeatureAccess(EVENT_PATHS.list)
  const existing = useEvent(id)
  const create = useCreateEvent()
  const update = useUpdateEvent()
  //#endregion

  //#region States
  const pageTitle = isEdit ? 'Edit Event' : 'Add Event'
  const [formError, setFormError] = useState<string>()
  const today = todayIsoDate()
  const event = existing.data
  //#endregion

  //#region Form
  const schema = useMemo(() => eventSchema(!isEdit, today), [isEdit, today])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<EventFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyEvent(today),
    values: event ? toFormValues(event) : undefined,
  })
  const isFundRaising = useWatch({ control, name: 'isFundRaising' })
  //#endregion

  //#region Handlers
  const handleValid = async (values: EventFormValues) => {
    setFormError(undefined)
    try {
      if (isEdit) {
        notify.result(pageTitle, await update.mutateAsync(toUpdateInput(id ?? 0, values)))
        void navigate(EVENT_PATHS.list)
      } else {
        const created = await create.mutateAsync(toCreateInput(values))
        notify.result(pageTitle, created)
        void navigate(EVENT_PATHS.edit, { state: { id: created.data.eventId }, replace: true })
      }
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<EventFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(EVENT_PATHS.list) }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={EVENT_PATHS.list} replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formEvent" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionEventDetails" icon={<Icon as={CalendarDays} />} title="Event Details">
          <FormGrid cols={4}>
            <FormTextField id="txtEventName" control={control} name="eventName" label="Event Name" required autoFocus placeholder="Enter event name" maxLength={EVENT_FIELD_LIMITS.eventName} />
            <FormTextField id="txtLocation" control={control} name="location" label="Location" required placeholder="Enter location" maxLength={EVENT_FIELD_LIMITS.location} />
            <FormTextField id="dtpStartDate" control={control} name="startDate" label="Start Date" type="date" required placeholder="Select start date" min={isEdit ? undefined : today} />
            <FormTextField id="txtStartTime" control={control} name="startTime" label="Start Time" type="time" required placeholder="Select start time" />
            <FormTextField id="dtpEndDate" control={control} name="endDate" label="End Date" type="date" required placeholder="Select end date" />
            <FormTextField id="txtEndTime" control={control} name="endTime" label="End Time" type="time" required placeholder="Select end time" />
            <FormNativeSelect id="ddlStatus" control={control} name="statusId" label="Status" required placeholder="Select status" options={[...EVENT_STATUS_OPTIONS]} />
          </FormGrid>
          <FormGrid cols={1}>
            <FormTextarea id="txtaDescription" control={control} name="description" label="Description" required placeholder="Enter description" maxLength={EVENT_FIELD_LIMITS.description} showCount />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionEventOptions" icon={<Icon as={HandCoins} />} title="Fund Raising And Sharing">
          <FormGrid cols={2}>
            <FormSwitch id="chkFundRaising" control={control} name="isFundRaising" label="Is A Fund Raising Event?" />
            <FormSwitch id="chkGlobalShare" control={control} name="isGlobalShare" label="Is A Global Share Event?" />
          </FormGrid>
          <Show when={isFundRaising}>
            <FormGrid>
              <FormTextField
                id="txtTargetAmount"
                control={control}
                name="targetAmount"
                label="Target Amount"
                type="number"
                required
                min={EVENT_FIELD_LIMITS.targetAmountMin}
                max={EVENT_FIELD_LIMITS.targetAmountMax}
                step={0.01}
                placeholder="Enter target amount"
              />
            </FormGrid>
          </Show>
        </FormSection>

        <FormSection id="sectionEventItems" icon={<Icon as={ListChecks} />} title="Event Items">
          <EventItemsTable control={control} canWrite={access.canWrite} />
        </FormSection>

        <FormActions variant={isEdit ? 'inline' : 'bar'}>
          <Show when={access.canWrite}>
            <Button id="btnSaveEvent" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id="btnCancelEvent" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>

      <Show when={isEdit && event}>
        <PrimaryCard title="Event Images">
          {event && <EventImagesSection eventId={event.eventId} images={event.images} canWrite={access.canWrite} pageTitle={pageTitle} />}
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}
