import { useMemo, useState } from 'react'
import { Save, X, CalendarDays, HandCoins, Images, ListChecks } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection } from '@app/components/form'
import { FormSelect, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useEvent, useUpdateEvent } from '../hooks/useEvents'
import type { EventFormValues } from '../types/Event.types'
import { EVENT_PATHS, EVENT_STATUS_OPTIONS, emptyEvent, eventIdFromState, toFormValues, toUpdateInput } from '../utils/eventUtils'
import { EVENT_FIELD_LIMITS, eventSchema } from '../validators/Event.validator'
import { EventImagesSection } from './partials/EventImagesSection'
import { EventItemsTable } from './partials/EventItemsTable'

/**
 * Edit an event (`/events/edit`, the id in `location.state`; legacy EMS event editor): the details, the status, the fund-raising switch with its
 * target amount, the global-share switch and the items, saved together (the item list is sent whole), and the images. Events are added in the
 * Event app, so this app has no add page (review 2026-12-01). The images are the last section of the same panel, above the Save bar (owner request
 * 2026-12-04), but they are not part of the save: each image is uploaded or deleted at once through its own request.
 */
export default function EventFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const id = eventIdFromState(routeState)
  const access = useFeatureAccess(EVENT_PATHS.list)
  const existing = useEvent(id)
  const update = useUpdateEvent()
  //#endregion

  //#region States
  const pageTitle = 'Edit Event'
  const [formError, setFormError] = useState<string>()
  const today = todayIsoDate()
  const event = existing.data
  //#endregion

  //#region Form
  const schema = useMemo(() => eventSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<EventFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyEvent(today),
    values: event ? toFormValues(event) : undefined,
  })
  const isFundRaising = useWatch({ control, name: 'isFundRaising' })
  const startDate = useWatch({ control, name: 'startDate' })
  //#endregion

  //#region Handlers
  const handleValid = async (values: EventFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toUpdateInput(id ?? 0, values)))
      void navigate(EVENT_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<EventFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(EVENT_PATHS.list) }
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={EVENT_PATHS.list} replace />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formEvent" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionEventDetails" icon={<Icon as={CalendarDays} />} title="Event Details">
          <FormGrid cols={4}>
            <FormTextField id="txtEventName" control={control} name="eventName" label="Event Name" required autoFocus placeholder="Enter event name" maxLength={EVENT_FIELD_LIMITS.eventName} />
            <FormTextField id="txtLocation" control={control} name="location" label="Location" required placeholder="Enter location" maxLength={EVENT_FIELD_LIMITS.location} />
            <FormTextField id="dtpStartDate" control={control} name="startDate" label="Start Date" type="date" required placeholder="Select start date" />
            <FormTextField id="txtStartTime" control={control} name="startTime" label="Start Time" type="time" required placeholder="Select start time" />
            <FormTextField id="dtpEndDate" control={control} name="endDate" label="End Date" type="date" required placeholder="Select end date" min={startDate || undefined} />
            <FormTextField id="txtEndTime" control={control} name="endTime" label="End Time" type="time" required placeholder="Select end time" />
            <FormSelect id="ddlStatus" control={control} name="statusId" label="Status" required placeholder="Select status" options={EVENT_STATUS_OPTIONS} searchable={false} clearable={false} />
          </FormGrid>
          <FormGrid cols={1}>
            <FormTextarea id="txtaDescription" control={control} name="description" label="Description" required placeholder="Enter description" maxLength={EVENT_FIELD_LIMITS.description} showCount />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionEventOptions" icon={<Icon as={HandCoins} />} title="Fund Raising And Sharing">
          <FormGrid>
            <FormSwitch id="chkFundRaising" fieldAligned control={control} name="isFundRaising" label="Is A Fund Raising Event?" />
            <FormSwitch id="chkGlobalShare" fieldAligned control={control} name="isGlobalShare" label="Is A Global Share Event?" />
            <Show when={isFundRaising}>
              <FormTextField
                id="txtTargetAmount"
                control={control}
                name="targetAmount"
                label="Target Amount"
                inputFormat="money"
                startSymbol="$"
                required
                placeholder="Enter target amount"
              />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionEventItems" icon={<Icon as={ListChecks} />} title="Event Items">
          <EventItemsTable control={control} canWrite={access.canWrite} />
        </FormSection>

        <FormSection id="sectionEventImages" icon={<Icon as={Images} />} title="Event Images">
          {event && <EventImagesSection eventId={event.eventId} images={event.images} canWrite={access.canWrite} pageTitle={pageTitle} />}
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button id="btnSaveEvent" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id="btnCancelEvent" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
