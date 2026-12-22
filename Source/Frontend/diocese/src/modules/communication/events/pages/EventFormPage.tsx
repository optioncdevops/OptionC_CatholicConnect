import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormGrid, FormMultiSelect, FormRequiredNote, FormRichTextEditor, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea, QuickAddButton, QuickAddModal,
} from '@app/components/formControls'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { EventFlyerCard } from '../components/EventFlyerCard'
import { EventGalleryCard } from '../components/EventGalleryCard'
import { useCreateEvent, useCreateEventCategory, useEventItem, useEventOptions, useUpdateEvent, useUploadEventBanner, useUploadEventFile } from '../hooks/useEvents'
import type { EventFormValues } from '../types/Event.types'
import { DATA_ACQUISITION_PATH, EVENTS_PATH, emptyEvent, eventIdFromState, filesOfKind, lookupOptions, toEventFormValues, toEventInput, toEventUpdateInput } from '../utils/eventUtils'
import {
  EVENT_CATEGORY_FIELD_LIMITS, EVENT_FIELD_LIMITS, EVENT_FILE_KIND, EVENT_RECURRENCE, EVENT_STATUS, EVENT_STATUS_OPTIONS, EVENT_SUPPORT_LIST, eventCategorySchema, eventDateBounds, eventRecurrenceOptions, eventSchema,
} from '../validators/Event.validator'
import { EventBannerCard } from './partials/EventBannerCard'

const PAGE_TITLE = 'Events'

/**
 * Add (`/add-event`) and edit (`/edit-event`, the id in `location.state`) an event of the diocese. The banner, the gallery images and the flyer are chosen in the
 * Files section on both pages and sent by Save after the event itself is saved. Only an event the API marks `isEditable` can be changed.
 */
export default function EventFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === '/edit-event'
  const id = isEdit ? eventIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to={EVENTS_PATH} replace />
  return <EventForm key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/**
 * The form of one event, four short fields to a row: Details (Category, Title, Short Description, Description), Schedule (Start Date, End Date, Time From and Time
 * To unless All Day, All Day, Recurrence, Repeat Until, Schedule Note), Venue (Venue Name, Map URL, Online Meeting URL, Address), Registration And Contact,
 * Publishing (Status, Publish At, Expires At, Featured), Audience (All Parishes or the chosen Parishes, and the Roles; none means every user) and Files (Banner,
 * Gallery Images, Flyer). Keyed by the event, so another starts fresh.
 */
function EventForm({ id }: { id: number | undefined }) {
  //#region Hooks
  const isEdit = id !== undefined
  const navigate = useNavigate()
  const access = useFeatureAccess(EVENTS_PATH)
  const supportAccess = useFeatureAccess(DATA_ACQUISITION_PATH)
  const options = useEventOptions()
  const existing = useEventItem(id)
  const create = useCreateEvent()
  const update = useUpdateEvent()
  const uploadBanner = useUploadEventBanner()
  const uploadFile = useUploadEventFile()
  const createCategory = useCreateEventCategory()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [bannerQueue, setBannerQueue] = useState<File[]>([])
  const [imageQueue, setImageQueue] = useState<File[]>([])
  const [flyerQueue, setFlyerQueue] = useState<File[]>([])
  const [categoryAddOpen, setCategoryAddOpen] = useState(false)
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toEventFormValues(existing.data) : undefined), [existing.data])
  // A removed banner, image or flyer refetches the event; `keepDirtyValues` keeps what was typed and not saved yet, so only the untouched fields take the fresh values.
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<EventFormValues>({ resolver: zodResolver(eventSchema(!isEdit)), defaultValues: emptyEvent(), values, resetOptions: { keepDirtyValues: true } })
  const allParishes = useWatch({ control, name: 'allParishes' })
  const status = useWatch({ control, name: 'status' })
  const isAllDay = useWatch({ control, name: 'isAllDay' })
  const recurrence = useWatch({ control, name: 'recurrence' })
  const startDate = useWatch({ control, name: 'startDate' })
  const endDate = useWatch({ control, name: 'endDate' })
  const recurrenceOptions = useMemo(() => eventRecurrenceOptions(startDate), [startDate])
  const dateBounds = eventDateBounds(startDate, endDate, recurrence)
  const isRegistrationRequired = useWatch({ control, name: 'isRegistrationRequired' })
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const parishes = useMemo(() => lookupOptions(options.data?.parishes ?? []), [options.data])
  const roles = useMemo(() => lookupOptions(options.data?.roles ?? []), [options.data])
  const canWrite = access.canWrite && (id === undefined || existing.data?.item.isEditable === true)
  const hasQueuedFiles = bannerQueue.length + imageQueue.length + flyerQueue.length > 0
  // The + of Category: a person who may write this event and the Data Acquisition lists.
  const canAddCategory = canWrite && supportAccess.canWrite
  //#endregion

  //#region Functions
  const goToList = () => { void navigate(EVENTS_PATH) }

  /**
   * Sends the queued banner, gallery images and flyer of the saved event one by one. A failed file shows the API's message and the rest are still sent; the files
   * that failed stay queued. Answers true when every file was sent.
   */
  const sendQueuedFiles = async (eventId: number): Promise<boolean> => {
    const send = async (file: File, call: () => Promise<unknown>): Promise<File[]> => {
      try {
        await call()
        return []
      } catch (e) {
        notify.failure(PAGE_TITLE, e)
        return [file]
      }
    }
    const failedBanner: File[] = []
    for (const file of bannerQueue) failedBanner.push(...await send(file, () => uploadBanner.mutateAsync({ eventId, file })))
    const failedImages: File[] = []
    for (const file of imageQueue) failedImages.push(...await send(file, () => uploadFile.mutateAsync({ eventId, kind: EVENT_FILE_KIND.image, file })))
    const failedFlyer: File[] = []
    for (const file of flyerQueue) failedFlyer.push(...await send(file, () => uploadFile.mutateAsync({ eventId, kind: EVENT_FILE_KIND.flyer, file })))
    setBannerQueue(failedBanner)
    setImageQueue(failedImages)
    setFlyerQueue(failedFlyer)
    return failedBanner.length + failedImages.length + failedFlyer.length === 0
  }
  //#endregion

  //#region Handlers
  // Save covers the event and its files: the event is created or updated (one toast with the API's message), then the queued files are sent. On add a failed
  // file opens the new event in edit mode so it can be sent again; on edit the failed files stay queued on the page.
  const handleValid = async (v: EventFormValues) => {
    setFormError(undefined)
    try {
      if (id === undefined) {
        const result = await create.mutateAsync(toEventInput(v))
        notify.result(PAGE_TITLE, result)
        if (typeof result.data !== 'number') { goToList(); return }
        const newId = result.data
        if (await sendQueuedFiles(newId)) goToList()
        else void navigate('/edit-event', { state: { id: newId }, replace: true })
        return
      }
      notify.result(PAGE_TITLE, await update.mutateAsync(toEventUpdateInput(id, v)))
      if (await sendQueuedFiles(id)) goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<EventFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  // The quick-added category is in the refreshed options already: select it and close the dialog.
  const categoryAdded = (categoryId: number) => {
    setValue('categoryId', idToText(categoryId), { shouldValidate: true, shouldDirty: true })
    setCategoryAddOpen(false)
  }
  //#endregion

  //#region Render
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  const detail = existing.data
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={isEdit ? 'Edit Event' : 'Add Event'} />
      <Form note={id !== undefined && !canWrite ? <Alert tone="info" title={PAGE_TITLE}>This event is read only for you.</Alert> : undefined} id="formEvent" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty || hasQueuedFiles} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionEvent" title="Details">
          <FormGrid cols={4}>
            <Show when={id !== undefined}>
              <FormTextField control={control} id="txtEventId" name="eventId" label="Event Id" disabled />
            </Show>
            <FormSelect control={control} id="ddlEventCategory" name="categoryId" label="Category" required placeholder="Select category" options={categories} disabled={!canWrite}
              actionButton={canAddCategory ? <QuickAddButton id="ibtnAddEventCategory" label="Add Event Category" onClick={() => { setCategoryAddOpen(true) }} disabled={isSubmitting} /> : undefined} />
            <FormTextField control={control} id="txtEventTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={EVENT_FIELD_LIMITS.title} disabled={!canWrite} />
            <FormSpan>
              <FormTextarea control={control} id="txtaEventShortDescription" name="shortDescription" label="Short Description" required placeholder="Enter short description" rows={3} maxLength={EVENT_FIELD_LIMITS.shortDescription} showCount disabled={!canWrite} />
            </FormSpan>
            <FormSpan>
              <FormRichTextEditor control={control} id="txtaEventDescription" name="description" label="Description" placeholder="Enter description" minHeight={300} maxLength={EVENT_FIELD_LIMITS.descriptionText} disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEventSchedule" title="Schedule">
          <FormGrid cols={4}>
            <FormTextField control={control} id="dtpEventStartDate" name="startDate" label="Start Date" type="date" clearable={false} required placeholder="Select start date" min={id === undefined ? dateBounds.startMin : undefined} max={dateBounds.startMax || undefined} disabled={!canWrite} />
            <FormTextField control={control} id="dtpEventEndDate" name="endDate" label="End Date" type="date" clearable={false} required placeholder="Select end date" min={dateBounds.endMin || undefined} max={dateBounds.endMax || undefined} disabled={!canWrite} />
            <Show when={!isAllDay}>
              <FormTextField control={control} id="dtpEventTimeFrom" name="timeFrom" label="Time From" type="time" placeholder="Select time from" disabled={!canWrite} />
              <FormTextField control={control} id="dtpEventTimeTo" name="timeTo" label="Time To" type="time" placeholder="Select time to" disabled={!canWrite} />
            </Show>
            <FormSwitch control={control} id="chkEventAllDay" fieldAligned name="isAllDay" label="All Day" description="The event has no start and end time." disabled={!canWrite} />
            <FormSelect control={control} id="ddlEventRecurrence" name="recurrence" label="Recurrence" required placeholder="Select recurrence" options={recurrenceOptions} clearable={false} disabled={!canWrite} />
            <Show when={recurrence !== EVENT_RECURRENCE.none}>
              <FormTextField control={control} id="dtpEventRecurrenceUntil" name="recurrenceUntil" label="Repeat Until" type="date" clearable={false} required placeholder="Select repeat until" min={dateBounds.untilMin} max={dateBounds.untilMax || undefined} disabled={!canWrite} />
            </Show>
            <FormTextField control={control} id="txtEventScheduleNote" name="scheduleNote" label="Schedule Note" placeholder="Enter schedule note" hint="For example: Doors 5:45 / Dinner 6:45." maxLength={EVENT_FIELD_LIMITS.scheduleNote} disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEventLocation" title="Venue">
          <FormGrid cols={4}>
            <FormTextField control={control} id="txtEventVenueName" name="venueName" label="Venue Name" placeholder="Enter venue name" maxLength={EVENT_FIELD_LIMITS.venueName} disabled={!canWrite} />
            <FormTextField control={control} id="txtEventMapUrl" name="mapUrl" label="Map URL" type="url" placeholder="Enter map URL" maxLength={EVENT_FIELD_LIMITS.url} disabled={!canWrite} />
            <FormTextField control={control} id="txtEventOnlineMeetingUrl" name="onlineMeetingUrl" label="Online Meeting URL" type="url" placeholder="Enter online meeting URL" maxLength={EVENT_FIELD_LIMITS.url} disabled={!canWrite} />
            <FormSpan>
              <FormTextarea control={control} id="txtaEventAddress" name="address" label="Address" placeholder="Enter address" rows={3} maxLength={EVENT_FIELD_LIMITS.address} showCount disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEventRegistration" title="Registration And Contact">
          <FormGrid cols={4}>
            <FormSwitch control={control} id="chkEventRegistrationRequired" fieldAligned name="isRegistrationRequired" label="Registration Required" description="People must register for this event." disabled={!canWrite} />
            <Show when={isRegistrationRequired}>
              <FormTextField control={control} id="txtEventRegistrationUrl" name="registrationUrl" label="Registration URL" type="url" placeholder="Enter registration URL" maxLength={EVENT_FIELD_LIMITS.url} disabled={!canWrite} />
              <FormTextField control={control} id="dtpEventRegistrationDeadline" name="registrationDeadline" label="Registration Deadline" type="date" clearable={false} placeholder="Select registration deadline" disabled={!canWrite} />
              <FormTextField control={control} id="txtEventCostInfo" name="costInfo" label="Cost" placeholder="Enter cost" maxLength={EVENT_FIELD_LIMITS.costInfo} disabled={!canWrite} />
            </Show>
            <FormTextField control={control} id="txtEventContactName" name="contactName" label="Contact Name" placeholder="Enter contact name" maxLength={EVENT_FIELD_LIMITS.contactName} disabled={!canWrite} />
            <FormTextField control={control} id="txtEventContactEmail" name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={EVENT_FIELD_LIMITS.contactEmail} disabled={!canWrite} />
            <FormTextField control={control} id="txtEventContactPhone" name="contactPhone" label="Contact Phone" type="tel" placeholder="Enter contact phone" inputFormat="phone" disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEventPublishing" title="Publishing">
          <FormGrid cols={4}>
            <FormSelect control={control} id="ddlEventStatus" name="status" label="Status" required placeholder="Select status" options={EVENT_STATUS_OPTIONS} clearable={false} disabled={!canWrite} />
            <FormTextField control={control} id="dtpEventPublishAt" name="publishAt" label="Publish Date" type="datetime-local" clearable={false} required={status !== EVENT_STATUS.draft} placeholder="Select publish date" disabled={!canWrite} />
            <FormTextField control={control} id="dtpEventExpiresAt" name="expiresAt" label="Expires At" type="datetime-local" clearable={false} placeholder="Select expires at" disabled={!canWrite} />
            <FormSwitch control={control} id="chkEventFeatured" fieldAligned name="isFeatured" label="Featured" description="Mark this event as featured." disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEventAudience" title="Audience">
          <Grid cols={3}>
            <FormSwitch control={control} id="chkEventAllParishes" fieldAligned name="allParishes" label="All Parishes" description="Show the event in every parish of the diocese." disabled={!canWrite} />
            <Show when={!allParishes}>
              <FormMultiSelect control={control} id="ddlEventParishes" name="parishIds" label="Parishes" required placeholder="Select parishes" options={parishes} disabled={!canWrite} />
            </Show>
            <FormMultiSelect control={control} id="ddlEventRoles" name="roleIds" label="Roles" hint="Leave empty to show the event to every user of the chosen parishes." placeholder="Select roles" options={roles} disabled={!canWrite} />
          </Grid>
        </FormSection>
        <FormSection id="sectionEventFiles" title="Files">
          <Grid cols={3}>
          <EventBannerCard eventId={id} hasBanner={detail?.item.hasBanner ?? false} bannerName={detail?.item.bannerOriginalName ?? null} canWrite={canWrite} pageTitle={PAGE_TITLE} queued={bannerQueue} onQueue={setBannerQueue} disabled={isSubmitting} />
          <EventGalleryCard eventId={id} images={filesOfKind(detail?.files ?? [], EVENT_FILE_KIND.image)} canWrite={canWrite} pageTitle={PAGE_TITLE} queued={imageQueue} onQueue={setImageQueue} disabled={isSubmitting} level="secondary" />
          <EventFlyerCard eventId={id} flyer={filesOfKind(detail?.files ?? [], EVENT_FILE_KIND.flyer)[0]} canWrite={canWrite} pageTitle={PAGE_TITLE} queued={flyerQueue} onQueue={setFlyerQueue} disabled={isSubmitting} level="secondary" />
          </Grid>
        </FormSection>
        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveEvent" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelEvent" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={categoryAddOpen}>
        <QuickAddModal open={categoryAddOpen} id="dlgAddEventCategory" title="Add Event Category" pageTitle={PAGE_TITLE} label="Event Category" placeholder="Enter event category"
          maxLength={EVENT_CATEGORY_FIELD_LIMITS.eventCategoryName} resolver={zodResolver(eventCategorySchema)} onSave={(name) => createCategory.mutateAsync({ supportDataId: EVENT_SUPPORT_LIST.eventCategory, name })}
          onSaved={categoryAdded} onClose={() => { setCategoryAddOpen(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
