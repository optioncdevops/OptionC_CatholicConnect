import { useEffect, useMemo, useState, type ReactNode } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toCurrencyOptions, useUnsavedChangesGuard } from '@modules/event-context'
import { useCoordinators, useCreateEvent, useUpdateEvent, useUpdateGreetings } from '../../hooks/useEvents'
import type { EventDetail, EventFormValues, EventOptions } from '../../types/Event.types'
import { EVENT_MODES, defaultTimeZone, emptyEvent, toCoordinatorOptions, toCoordinatorQuery, toFormValues, toGreetingsInput, toInput, toLookupOptions, toTimeZoneOptions } from '../../utils/eventUtils'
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
 * The event form, one for an add and an edit: Basic, Schedule, Where And Who, Options (fund raising and sharing) and Greetings. The status is chosen on an add
 * only; an edit changes it through the Status card. The coordinator is searched on the server (debounced). A saved add opens the edit page, so
 * images can be added; a saved edit returns to the list. The API checks every rule again, and answers each refusal with its own message.
 */
export function EventForm({ event, currentStatusId, options, locked, pageTitle, children }: EventFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateEvent()
  const update = useUpdateEvent()
  const updateGreetings = useUpdateGreetings()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [coordinatorText, setCoordinatorText] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, trigger, setValue, formState: { isSubmitting, isDirty } } = useForm<EventFormValues>({
    resolver: zodResolver(eventSchema),
    defaultValues: event ? toFormValues(event) : emptyEvent(defaultTimeZone(options.timeZones), options.defaultCurrencyCode),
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
  const modeOptions = useMemo(() => MODE_OPTIONS_BASE.map((option) => ({ ...option, disabled: locked })), [locked])
  const goToList = () => { void navigate('/events') }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Effects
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
        notify.result(pageTitle, result)
        goToList()
      } else {
        const result = await create.mutateAsync(toInput(values))
        notify.result(pageTitle, result)
        // As in the legacy, a new event goes on to its Event Settings (the modules it uses); the images are added on its edit page.
        void navigate(`/event-settings?eventId=${String(result.data)}`, { replace: true })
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
      <FormSection id="sectionEventBasic" title="Basic" description="The name, mode, description and tags that describe the event.">
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtEventName" name="name" label="Event Name" required autoFocus placeholder="Enter event name" maxLength={EVENT_FIELD_LIMITS.name} disabled={locked} autoComplete="off" />
          <FormRadioGroup control={control} id="rdoModeOfEvent" name="modeOfEvent" legend="Mode Of Event" inline options={modeOptions} />
          <FormSpan>
            <FormTextarea control={control} id="txtaEventDescription" name="description" label="Description" required placeholder="Enter description" rows={4} maxLength={EVENT_FIELD_LIMITS.description} showCount disabled={locked} />
          </FormSpan>
          <FormSpan>
            <FormTextField control={control} id="txtEventTags" name="tags" label="Tags" placeholder="Enter tags" hint="Separate the tags with commas." maxLength={EVENT_FIELD_LIMITS.tags} disabled={locked} />
          </FormSpan>
        </FormGrid>
      </FormSection>

      <FormSection id="sectionEventSchedule" title="Schedule" description="When the event starts and ends, in the time zone of the event.">
        <FormGrid cols={3}>
          <FormTextField control={control} id="dtpEventStartDate" name="startDate" label="Start Date" type="date" required placeholder="Select start date" min={event ? undefined : todayIsoDate()} disabled={locked} />
          <FormTextField control={control} id="dtpEventStartTime" name="startTime" label="Start Time" type="time" required placeholder="Select start time" disabled={locked} />
          <FormSelect control={control} id="ddlEventTimeZone" name="timeZoneId" label="Time Zone" required clearable={false} placeholder="Select time zone" options={toTimeZoneOptions(options.timeZones)} disabled={locked} hint="The start and the end are in the time zone of the event." />
          <FormTextField control={control} id="dtpEventEndDate" name="endDate" label="End Date" type="date" required placeholder="Select end date" min={startDate || undefined} disabled={locked} />
          <FormTextField control={control} id="dtpEventEndTime" name="endTime" label="End Time" type="time" required placeholder="Select end time" disabled={locked} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionEventWhereAndWho" title="Where And Who" description="Where the event is held, its category, who coordinates it and how many people it can hold.">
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
          <FormTextField control={control} id="txtNumberOfParticipants" name="numberOfParticipants" label="Number Of Participants" type="number" required placeholder="Enter number" min={EVENT_FIELD_LIMITS.participantsMin} max={EVENT_FIELD_LIMITS.participantsMax} disabled={locked} />
          <Show when={!event}>
            <FormSelect control={control} id="ddlEventStatus" name="statusId" label="Status" required clearable={false} placeholder="Select status" options={toLookupOptions(options.statuses)} />
          </Show>
        </FormGrid>
      </FormSection>

      <FormSection id="sectionEventFundRaising" title="Money" description="The currency of every amount of the event (tickets, sponsors, budgets, donations). Tick Fund Raising when the event raises money; the target amount is then required.">
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlEventCurrency" name="currencyCode" label="Currency" required clearable={false} placeholder="Select currency" options={toCurrencyOptions(options.currencies)} disabled={locked} hint="It cannot change once the event has donations, pledges or bookings." />
          <FormCheckbox control={control} id="chkIsFundRaising" name="isFundRaising" label="Is A Fund Raising Event?" disabled={locked} />
        </FormGrid>
        <Show when={isFundRaising}>
          <FormGrid>
            <FormTextField control={control} id="txtTargetAmount" name="targetAmount" label="Target Amount" type="number" required placeholder="Enter target amount" min={0} step="0.01" endSymbol={currencyCode} disabled={locked} />
          </FormGrid>
        </Show>
      </FormSection>

      <Show when={event}>
        <FormSection id="sectionEventGreetings" title="Greetings" description="Shown on the public event page: the headline in large text, the message below it.">
          <FormGrid cols={1}>
            <FormTextField control={control} id="txtGreeting1" name="greeting1" label="Welcome Headline" placeholder="Enter welcome headline" maxLength={EVENT_FIELD_LIMITS.greeting} disabled={locked} autoComplete="off" />
            <FormTextarea control={control} id="txtaGreeting2" name="greeting2" label="Welcome Message" placeholder="Enter welcome message" rows={2} maxLength={EVENT_FIELD_LIMITS.greeting} showCount disabled={locked} />
          </FormGrid>
        </FormSection>
      </Show>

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
