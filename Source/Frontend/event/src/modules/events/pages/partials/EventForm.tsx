import { useEffect, useMemo, useState, type ReactNode } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { FilterAction, FilterBar, Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toCurrencyOptions, useUnsavedChangesGuard } from '@modules/event-context'
import { useContactPicks, useCoordinators, useCreateEvent, useEventContacts, useSaveEventContacts, useUpdateEvent, useUpdateGreetings } from '../../hooks/useEvents'
import type { ContactPick, EventDetail, EventFormValues, EventOptions } from '../../types/Event.types'
import { EVENT_MODES, defaultTimeZone, emptyEvent, plannedStatusId, toContactIds, toContactPickOptions, toContactPickQuery, toCoordinatorOptions, toCoordinatorQuery, toEventContactsInput, toFormValues, toGreetingsInput, toInput, toLookupOptions, toTimeZoneOptions } from '../../utils/eventUtils'
import { EVENT_FIELD_LIMITS, eventSchema } from '../../validators/Event.validator'

export interface EventFormProps {
  /** The event to edit; undefined for an add. */
  event?: EventDetail
  /** The status of the event right now (it changes through the Status card while this form stays open); sent with an update. */
  currentStatusId?: number
  options: EventOptions
  /** True for a Completed event: every field is read only and there is no Save. */
  locked: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  /** Sections that act by their own endpoint (status, images, logo), shown above Save so that nothing sits below it. */
  children?: ReactNode
}

const MODE_OPTIONS_BASE = [
  { value: EVENT_MODES.offline, label: 'Offline' },
  { value: EVENT_MODES.online, label: 'Online' },
]

/**
 * The event form, one for an add and an edit: Basic, Schedule, Where And Who, Who To Contact (people of the Contact Directory the participants see on the public page), Money and Greetings. The status is chosen on an add
 * only; an edit changes it through the Status card. The coordinator is searched on the server (debounced). A saved add opens the edit page, so
 * images can be added; a saved edit returns to the list. The API checks every rule again, and answers each refusal with its own message.
 */
export function EventForm({ event, currentStatusId, options, locked, pageTitle, children }: EventFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateEvent()
  const update = useUpdateEvent()
  const updateGreetings = useUpdateGreetings()
  const saveContacts = useSaveEventContacts()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [coordinatorText, setCoordinatorText] = useState('')
  const [contactText, setContactText] = useState('')
  // Every contact the picker has shown or the event already has, so a chosen contact keeps its label when the search changes.
  const [knownContacts, setKnownContacts] = useState<ReadonlyMap<number, ContactPick>>(new Map())
  //#endregion

  //#region Form
  const { control, handleSubmit, trigger, setValue, resetField, formState: { isSubmitting, isDirty, dirtyFields } } = useForm<EventFormValues>({
    resolver: zodResolver(eventSchema),
    defaultValues: event ? toFormValues(event) : emptyEvent(defaultTimeZone(options.timeZones), options.defaultCurrencyCode, plannedStatusId(options.statuses)),
  })
  const [isFundRaising, startDate, startTime, endDate, endTime, currencyCode] = useWatch({ control, name: ['isFundRaising', 'startDate', 'startTime', 'endDate', 'endTime', 'currencyCode'] })
  //#endregion

  //#region Functions
  const coordinatorSearch = useDebounce(coordinatorText, appConfig.searchDebounceMs)
  const coordinators = useCoordinators(toCoordinatorQuery(coordinatorSearch))
  const coordinatorOptions = useMemo(
    () => toCoordinatorOptions(coordinators.data, event ? { id: event.coordinatorUserId, name: event.coordinatorName } : undefined),
    [coordinators.data, event],
  )
  const contactSearch = useDebounce(contactText, appConfig.searchDebounceMs)
  const contactPicks = useContactPicks(toContactPickQuery(contactSearch))
  const savedContacts = useEventContacts(event?.id)
  const contactOptions = useMemo(() => toContactPickOptions(knownContacts), [knownContacts])
  const modeOptions = useMemo(() => MODE_OPTIONS_BASE.map((option) => ({ ...option, disabled: locked })), [locked])
  const goToList = () => { void navigate('/events') }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Effects
  // The contacts already chosen for the event fill the picker once they load; they become its saved value, so choosing them again is not a change.
  useEffect(() => {
    if (!savedContacts.data) return
    const saved = savedContacts.data
    setKnownContacts((current) => new Map([...current, ...saved.map((contact): [number, ContactPick] => [contact.id, contact])]))
    resetField('contactIds', { defaultValue: toContactIds(saved) })
  }, [savedContacts.data, resetField])

  useEffect(() => {
    const found = contactPicks.data
    if (!found) return
    setKnownContacts((current) => new Map([...current, ...found.map((contact): [number, ContactPick] => [contact.id, contact])]))
  }, [contactPicks.data])

  // As in the legacy, the end date follows the start date while the end is empty or before the start (a one-day event needs no second pick).
  useEffect(() => {
    if (startDate !== '' && (endDate === '' || endDate < startDate)) setValue('endDate', startDate, { shouldDirty: true })
  }, [startDate, endDate, setValue])

  // The end is checked against the start as soon as either changes, so an end time before the start time on the same day shows its error at once.
  useEffect(() => {
    if (isDirty && startDate !== '' && startTime !== '' && endDate !== '' && endTime !== '') void trigger(['endDate', 'endTime'])
  }, [isDirty, startDate, startTime, endDate, endTime, trigger])
  //#endregion

  //#region Handlers
  const onValid = async (values: EventFormValues) => {
    setFormError(undefined)
    try {
      if (event) {
        const result = await update.mutateAsync({ id: event.id, input: toInput(values, currentStatusId ?? event.statusId) })
        await updateGreetings.mutateAsync({ id: event.id, input: toGreetingsInput(values) })
        if (dirtyFields.contactIds) await saveContacts.mutateAsync(toEventContactsInput(event.id, values))
        notify.result(pageTitle, result)
        goToList()
      } else {
        const result = await create.mutateAsync(toInput(values))
        await updateGreetings.mutateAsync({ id: result.data, input: toGreetingsInput(values) })
        if (values.contactIds.length > 0) await saveContacts.mutateAsync(toEventContactsInput(result.data, values))
        notify.result(pageTitle, result)
        // A new event opens its Event Basic Info (the edit page), where the cover images and the organizer logo are added.
        void navigate(`/events/${String(result.data)}/edit`, { replace: true })
      }
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<EventFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formEvent" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtEventRequiredNote" />
      <FormSection id="sectionEventBasic" title="Basic">
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtEventName" name="name" label="Event Name" required autoFocus placeholder="Enter event name" maxLength={EVENT_FIELD_LIMITS.name} disabled={locked} autoComplete="off" />
          <FormRadioGroup control={control} id="rdoModeOfEvent" name="modeOfEvent" legend="Mode Of Event" inline options={modeOptions} />
          <FormSpan>
            <FormTextarea control={control} id="txtaEventDescription" name="description" label="Description" required placeholder="Enter description" rows={4} maxLength={EVENT_FIELD_LIMITS.description} showCount disabled={locked} />
          </FormSpan>
        </FormGrid>
      </FormSection>

      <FormSection id="sectionEventSchedule" title="Schedule">
        <FormGrid cols={3}>
          <FormTextField control={control} id="dtpEventStartDate" name="startDate" label="Start Date" type="date" required placeholder="Select start date" min={event ? undefined : todayIsoDate()} disabled={locked} />
          <FormTextField control={control} id="dtpEventStartTime" name="startTime" label="Start Time" type="time" required placeholder="Select start time" disabled={locked} />
          <FormSelect control={control} id="ddlEventTimeZone" name="timeZoneId" label="Time Zone" required clearable={false} placeholder="Select time zone" options={toTimeZoneOptions(options.timeZones)} disabled={locked} hint="The start and the end are in the time zone of the event." />
          <FormTextField control={control} id="dtpEventEndDate" name="endDate" label="End Date" type="date" required placeholder="Select end date" min={startDate || undefined} disabled={locked} />
          <FormTextField control={control} id="dtpEventEndTime" name="endTime" label="End Time" type="time" required placeholder="Select end time" disabled={locked} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionEventWhereAndWho" title="Where And Who">
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlEventLocation" name="locationId" label="Location" required clearable={false} placeholder="Select location" options={toLookupOptions(options.locations)} disabled={locked} hint="Required for every event, also an online one." />
          <FormSelect control={control} id="ddlEventCategory" name="categoryId" label="Category" required clearable={false} placeholder="Select category" options={toLookupOptions(options.categories)} disabled={locked} />
          <FormSelect control={control} id="ddlEventType" name="eventTypeId" label="Event Type" placeholder="Select type" options={toLookupOptions(options.eventTypes)} disabled={locked} />
          <FormSelect
            control={control}
            id="ddlEventCoordinator"
            name="coordinatorUserId"
            label="Coordinator"
            required
            clearable={false}
            placeholder="Select coordinator"
            options={coordinatorOptions}
            onSearch={setCoordinatorText}
            loading={coordinators.isFetching}
            disabled={locked}
          />
          <FormTextField control={control} id="txtNumberOfParticipants" name="numberOfParticipants" label="Capacity" type="number" required placeholder="Enter capacity" min={EVENT_FIELD_LIMITS.participantsMin} max={EVENT_FIELD_LIMITS.participantsMax} disabled={locked} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionEventContacts" title="Who To Contact">
        <FormGrid cols={1}>
          <FormMultiSelect
            control={control}
            id="ddlEventContacts"
            name="contactIds"
            label="Contacts"
            placeholder="Select contacts"
            options={contactOptions}
            onSearch={setContactText}
            loading={contactPicks.isFetching || savedContacts.isFetching}
            disabled={locked}
            hint="People from the Contact Directory that participants can call or write to about this event. They show on the public event page."
          />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionEventFundRaising" title="Money">
        <FilterBar>
          <FormSelect control={control} id="ddlEventCurrency" name="currencyCode" label="Currency" required clearable={false} placeholder="Select currency" options={toCurrencyOptions(options.currencies)} disabled={locked} hint="Locked once bookings, pledges or donations exist." />
          <FilterAction>
            <FormCheckbox control={control} id="chkIsFundRaising" name="isFundRaising" label="Is A Fund Raising Event?" disabled={locked} />
          </FilterAction>
          <FilterAction>
            <FormCheckbox control={control} id="chkIsGlobalShare" name="isGlobalShare" label="Share Globally" disabled={locked} />
          </FilterAction>
        </FilterBar>
        <Show when={isFundRaising}>
          <FormGrid>
            <FormTextField control={control} id="txtTargetAmount" name="targetAmount" label="Target Amount" type="number" required placeholder="Enter target amount" min={0} step="0.01" endSymbol={currencyCode} disabled={locked} />
          </FormGrid>
        </Show>
      </FormSection>

      <FormSection id="sectionEventGreetings" title="Greetings">
        <FormGrid cols={1}>
          <FormTextField control={control} id="txtGreeting1" name="greeting1" label="Welcome Headline" placeholder="Enter welcome headline" maxLength={EVENT_FIELD_LIMITS.greeting} disabled={locked} autoComplete="off" />
          <FormTextarea control={control} id="txtaGreeting2" name="greeting2" label="Welcome Message" placeholder="Enter welcome message" rows={2} maxLength={EVENT_FIELD_LIMITS.greeting} showCount disabled={locked} />
        </FormGrid>
      </FormSection>

      {children}

      <FormActions variant={event ? 'inline' : 'bar'}>
        <Show when={!locked}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveEvent" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelEvent" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardEvent" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
