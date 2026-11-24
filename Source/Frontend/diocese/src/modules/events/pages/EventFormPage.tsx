import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormGrid, FormMultiSelect, FormRequiredNote, FormRichTextEditor, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea,
} from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { EventFlyerCard } from '../components/EventFlyerCard'
import { EventGalleryCard } from '../components/EventGalleryCard'
import { useCreateEvent, useEventItem, useEventOptions, useUpdateEvent } from '../hooks/useEvents'
import type { EventFormValues } from '../types/Event.types'
import { EVENTS_PATH, emptyEvent, eventIdFromState, filesOfKind, lookupOptions, toEventFormValues, toEventInput, toEventUpdateInput } from '../utils/eventUtils'
import { EVENT_FIELD_LIMITS, EVENT_FILE_KIND, EVENT_RECURRENCE, EVENT_RECURRENCE_OPTIONS, EVENT_STATUS_OPTIONS, eventSchema } from '../validators/Event.validator'
import { EventBannerCard } from './partials/EventBannerCard'

const PAGE_TITLE = 'Events'

/**
 * Add (`/add-event`) and edit (`/edit-event`, the id in `location.state`) an event of the diocese. The first save switches the page to edit mode with the new id, where
 * the banner, the gallery images and the flyer are sent. Only an event the API marks `isEditable` can be changed.
 */
export default function EventFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === '/edit-event'
  const id = isEdit ? eventIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to={EVENTS_PATH} replace />
  return <EventForm key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/**
 * The form of one event: Category, Title, Start Date, End Date, All Day (else Time From and Time To), Schedule Note, the location (Venue Name, Address, Map URL, Online
 * Meeting URL), Recurrence (with Repeat Until), Short Description, Description (rich text), Registration Required (with Registration URL, Registration Deadline and Cost
 * Info), the contact, Status, Publish At, Expires At, Featured and the audience (All Parishes or the chosen Parishes, and the Roles; none means every user). Keyed by the
 * event, so another starts fresh.
 */
function EventForm({ id }: { id: number | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(EVENTS_PATH)
  const options = useEventOptions()
  const existing = useEventItem(id)
  const create = useCreateEvent()
  const update = useUpdateEvent()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toEventFormValues(existing.data) : undefined), [existing.data])
  // An upload of the banner, an image or the flyer refetches the event; `keepDirtyValues` keeps what was typed and not saved yet, so only the untouched fields take the fresh values.
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<EventFormValues>({ resolver: zodResolver(eventSchema), defaultValues: emptyEvent(), values, resetOptions: { keepDirtyValues: true } })
  const allParishes = useWatch({ control, name: 'allParishes' })
  const isAllDay = useWatch({ control, name: 'isAllDay' })
  const recurrence = useWatch({ control, name: 'recurrence' })
  const isRegistrationRequired = useWatch({ control, name: 'isRegistrationRequired' })
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const parishes = useMemo(() => lookupOptions(options.data?.parishes ?? []), [options.data])
  const roles = useMemo(() => lookupOptions(options.data?.roles ?? []), [options.data])
  const canWrite = access.canWrite && (id === undefined || existing.data?.item.isEditable === true)
  //#endregion

  //#region Functions
  const goToList = () => { void navigate(EVENTS_PATH) }
  //#endregion

  //#region Handlers
  const handleValid = async (v: EventFormValues) => {
    setFormError(undefined)
    try {
      if (id === undefined) {
        const result = await create.mutateAsync(toEventInput(v))
        notify.result(PAGE_TITLE, result)
        if (typeof result.data === 'number') void navigate('/edit-event', { state: { id: result.data }, replace: true })
        else goToList()
        return
      }
      notify.result(PAGE_TITLE, await update.mutateAsync(toEventUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<EventFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  const detail = existing.data
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={id !== undefined && !canWrite}>
        <Alert tone="info" title={PAGE_TITLE}>This event is read only for you.</Alert>
      </Show>
      <Form id="formEvent" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionEvent" title="Event">
          <FormGrid cols={2}>
            <FormSelect control={control} id="ddlEventCategory" name="categoryId" label="Category" required placeholder="Select category" options={categories} disabled={!canWrite} />
            <FormTextField control={control} id="txtEventTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={EVENT_FIELD_LIMITS.title} disabled={!canWrite} />
            <FormSpan>
              <FormTextarea control={control} id="txtaEventShortDescription" name="shortDescription" label="Short Description" required placeholder="Enter short description" rows={3} maxLength={EVENT_FIELD_LIMITS.shortDescription} showCount disabled={!canWrite} />
            </FormSpan>
            <FormSpan>
              <FormRichTextEditor control={control} id="txtaEventDescription" name="description" label="Description" placeholder="Enter description" minHeight={300} disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEventSchedule" title="Date And Time">
          <FormGrid cols={2}>
            <FormTextField control={control} id="dtpEventStartDate" name="startDate" label="Start Date" type="date" required placeholder="Select start date" disabled={!canWrite} />
            <FormTextField control={control} id="dtpEventEndDate" name="endDate" label="End Date" type="date" required placeholder="Select end date" disabled={!canWrite} />
            <FormSpan>
              <FormSwitch control={control} id="chkEventAllDay" name="isAllDay" label="All Day" description="The event has no start and end time." disabled={!canWrite} />
            </FormSpan>
            <Show when={!isAllDay}>
              <FormTextField control={control} id="dtpEventTimeFrom" name="timeFrom" label="Time From" type="time" placeholder="Select time from" disabled={!canWrite} />
              <FormTextField control={control} id="dtpEventTimeTo" name="timeTo" label="Time To" type="time" placeholder="Select time to" disabled={!canWrite} />
            </Show>
            <FormSpan>
              <FormTextField control={control} id="txtEventScheduleNote" name="scheduleNote" label="Schedule Note" placeholder="Enter schedule note" hint="For example: Doors 5:45 / Dinner 6:45." maxLength={EVENT_FIELD_LIMITS.scheduleNote} disabled={!canWrite} />
            </FormSpan>
            <FormSelect control={control} id="ddlEventRecurrence" name="recurrence" label="Recurrence" required placeholder="Select recurrence" options={EVENT_RECURRENCE_OPTIONS} searchable={false} clearable={false} disabled={!canWrite} />
            <Show when={recurrence !== EVENT_RECURRENCE.none}>
              <FormTextField control={control} id="dtpEventRecurrenceUntil" name="recurrenceUntil" label="Repeat Until" type="date" required placeholder="Select repeat until" disabled={!canWrite} />
            </Show>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEventLocation" title="Location">
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtEventVenueName" name="venueName" label="Venue Name" placeholder="Enter venue name" maxLength={EVENT_FIELD_LIMITS.venueName} disabled={!canWrite} />
            <FormTextField control={control} id="txtEventAddress" name="address" label="Address" placeholder="Enter address" maxLength={EVENT_FIELD_LIMITS.address} disabled={!canWrite} />
            <FormTextField control={control} id="txtEventMapUrl" name="mapUrl" label="Map URL" type="url" placeholder="Enter map URL" maxLength={EVENT_FIELD_LIMITS.url} disabled={!canWrite} />
            <FormTextField control={control} id="txtEventOnlineMeetingUrl" name="onlineMeetingUrl" label="Online Meeting URL" type="url" placeholder="Enter online meeting URL" maxLength={EVENT_FIELD_LIMITS.url} disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEventRegistration" title="Registration And Contact">
          <FormGrid cols={2}>
            <FormSpan>
              <FormSwitch control={control} id="chkEventRegistrationRequired" name="isRegistrationRequired" label="Registration Required" description="People must register for this event." disabled={!canWrite} />
            </FormSpan>
            <Show when={isRegistrationRequired}>
              <FormTextField control={control} id="txtEventRegistrationUrl" name="registrationUrl" label="Registration URL" type="url" placeholder="Enter registration URL" maxLength={EVENT_FIELD_LIMITS.url} disabled={!canWrite} />
              <FormTextField control={control} id="dtpEventRegistrationDeadline" name="registrationDeadline" label="Registration Deadline" type="date" placeholder="Select registration deadline" disabled={!canWrite} />
              <FormSpan>
                <FormTextField control={control} id="txtEventCostInfo" name="costInfo" label="Cost" placeholder="Enter cost" maxLength={EVENT_FIELD_LIMITS.costInfo} disabled={!canWrite} />
              </FormSpan>
            </Show>
            <FormTextField control={control} id="txtEventContactName" name="contactName" label="Contact Name" placeholder="Enter contact name" maxLength={EVENT_FIELD_LIMITS.contactName} disabled={!canWrite} />
            <FormTextField control={control} id="txtEventContactEmail" name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={EVENT_FIELD_LIMITS.contactEmail} disabled={!canWrite} />
            <FormTextField control={control} id="txtEventContactPhone" name="contactPhone" label="Contact Phone" type="tel" placeholder="Enter contact phone" maxLength={EVENT_FIELD_LIMITS.contactPhone} disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEventPublishing" title="Publishing">
          <FormGrid cols={2}>
            <FormSelect control={control} id="ddlEventStatus" name="status" label="Status" required placeholder="Select status" options={EVENT_STATUS_OPTIONS} searchable={false} clearable={false} disabled={!canWrite} />
            <FormSwitch control={control} id="chkEventFeatured" name="isFeatured" label="Featured" description="Mark this event as featured." disabled={!canWrite} />
            <FormTextField control={control} id="dtpEventPublishAt" name="publishAt" label="Publish At" type="datetime-local" required placeholder="Select publish at" disabled={!canWrite} />
            <FormTextField control={control} id="dtpEventExpiresAt" name="expiresAt" label="Expires At" type="datetime-local" placeholder="Select expires at" disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEventAudience" title="Audience">
          <FormGrid cols={2}>
            <FormSpan>
              <FormSwitch control={control} id="chkEventAllParishes" name="allParishes" label="All Parishes" description="Show the event in every parish of the diocese." disabled={!canWrite} />
            </FormSpan>
            <Show when={!allParishes}>
              <FormSpan>
                <FormMultiSelect control={control} id="ddlEventParishes" name="parishIds" label="Parishes" required placeholder="Select parishes" options={parishes} disabled={!canWrite} />
              </FormSpan>
            </Show>
            <FormSpan>
              <FormMultiSelect control={control} id="ddlEventRoles" name="roleIds" label="Roles" hint="Leave empty to show the event to every user of the chosen parishes." placeholder="Select roles" options={roles} disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormActions variant={id === undefined ? 'bar' : 'inline'}>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveEvent" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelEvent" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={id === undefined && access.canWrite}>
        <Alert tone="info" title={PAGE_TITLE}>Save the event first to add the banner, the gallery images and the flyer.</Alert>
      </Show>
      {id !== undefined && detail
        ? (
            <>
              <EventBannerCard eventId={id} hasBanner={detail.item.hasBanner} bannerName={detail.item.bannerOriginalName} canWrite={canWrite} pageTitle={PAGE_TITLE} />
              <EventGalleryCard eventId={id} images={filesOfKind(detail.files, EVENT_FILE_KIND.image)} canWrite={canWrite} pageTitle={PAGE_TITLE} />
              <EventFlyerCard eventId={id} flyer={filesOfKind(detail.files, EVENT_FILE_KIND.flyer)[0]} canWrite={canWrite} pageTitle={PAGE_TITLE} />
            </>
          )
        : null}
    </Stack>
  )
  //#endregion
}
