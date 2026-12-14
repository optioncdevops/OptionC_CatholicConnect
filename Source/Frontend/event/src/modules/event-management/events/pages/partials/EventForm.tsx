import { useEffect, useMemo, useState, type ReactNode } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/form'
import { FilterAction, FilterBar, Grid, Show } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { formatDate, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toCurrencyOptions, useUnsavedChangesGuard } from '@modules/event-context'
import { useContactPicks, useCoordinators, useCreateEvent, useEventContacts, useEventModules, useSaveEventContacts, useSaveEventModules, useUpdateEvent, useUpdateGreetings } from '../../hooks/useEvents'
import type { ContactPick, EventDetail, EventFormValues, EventOptions } from '../../types/Event.types'
import { EVENT_MODES, EVENT_MODULE_SWITCHES, EVENT_MODULE_SWITCH_GROUPS, defaultTimeZone, emptyEvent, plannedStatusId, toContactIds, toContactPickOptions, toContactPickQuery, toCoordinatorOptions, describeEventDuration, toCoordinatorQuery, toEventContactsInput, toFormValues, toGreetingsInput, toInput, toLookupOptions, toModuleFlags } from '../../utils/eventUtils'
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
  /** The body of the Cover Images section (the edit page only: it acts by its own endpoint and needs a saved event). */
  coverImages?: ReactNode
  /** The body of the Event Logo section (the edit page only, like the cover images). */
  eventLogo?: ReactNode
  /** The event summary note (name, dates, location, status), drawn inside the first section of the edit page. */
  summary?: ReactNode
}

const MODE_OPTIONS_BASE = [
  { value: EVENT_MODES.offline, label: 'Offline' },
  { value: EVENT_MODES.online, label: 'Online' },
]

/**
 * The event form, one for an add and an edit: Basic (with the where-and-who fields and the contacts: people of the Contact Directory the participants see on the public page), Schedule, Money, Greetings and Event Settings. The status is chosen on an add
 * only; an edit changes it through the Status card. The coordinator is searched on the server (debounced). A saved add or edit opens the read-only view page
 * of the event (`/events/:id`). The API checks every rule again, and answers each refusal with its own message.
 */
export function EventForm({ event, currentStatusId, options, locked, pageTitle, coverImages, eventLogo, summary }: EventFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateEvent()
  const update = useUpdateEvent()
  const updateGreetings = useUpdateGreetings()
  const saveContacts = useSaveEventContacts()
  const saveModules = useSaveEventModules()
  const savedModules = useEventModules(event?.id)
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
  const [isFundRaising, startDate, startTime, endDate, endTime, modeOfEvent] = useWatch({ control, name: ['isFundRaising', 'startDate', 'startTime', 'endDate', 'endTime', 'modeOfEvent'] })
  const duration = describeEventDuration({ startDate, startTime, endDate, endTime })
  const currencyCode = useWatch({ control, name: 'currencyCode' })
  // An edit that moves the event to another currency does not convert its tickets, donations, pledges or budgets: say so before the save.
  const currencyChanged = event?.currencyCode != null && event.currencyCode !== '' && currencyCode !== '' && currencyCode !== event.currencyCode
  const [budgetEnabled, donationEnabled, inKindGiftsEnabled] = useWatch({ control, name: ['budgetEnabled', 'donationEnabled', 'inKindGiftsEnabled'] })
  const moneyEnabled = budgetEnabled || donationEnabled || inKindGiftsEnabled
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

  // The switches already stored for the event fill the section once they load; they become its saved value, so they are not a change. A fund raising event shows Donation on.
  useEffect(() => {
    const saved = savedModules.data
    if (!saved) return
    for (const item of EVENT_MODULE_SWITCHES) resetField(item.name, { defaultValue: saved[item.name] || (item.name === 'donationEnabled' && event?.isFundRaising === true) })
  }, [savedModules.data, event?.isFundRaising, resetField])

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
  const modulesChanged = EVENT_MODULE_SWITCHES.some((item) => dirtyFields[item.name] === true)

  const onValid = async (values: EventFormValues) => {
    setFormError(undefined)
    try {
      if (event) {
        const result = await update.mutateAsync({ id: event.id, input: toInput(values, currentStatusId ?? event.statusId) })
        await updateGreetings.mutateAsync({ id: event.id, input: toGreetingsInput(values) })
        if (dirtyFields.contactIds) await saveContacts.mutateAsync(toEventContactsInput(event.id, values))
        if (modulesChanged) await saveModules.mutateAsync({ eventId: event.id, input: toModuleFlags(values) })
        notify.result(pageTitle, result)
        // A saved edit returns to the events grid.
        void navigate('/events', { replace: true })
      } else {
        const result = await create.mutateAsync(toInput({ ...values, statusId: values.statusId || plannedStatusId(options.statuses) }))
        await updateGreetings.mutateAsync({ id: result.data, input: toGreetingsInput(values) })
        if (values.contactIds.length > 0) await saveContacts.mutateAsync(toEventContactsInput(result.data, values))
        // A new event starts with every module on; the switches are sent only when one was changed.
        if (modulesChanged) await saveModules.mutateAsync({ eventId: result.data, input: toModuleFlags(values) })
        notify.result(pageTitle, result)
        // A saved new event returns to the events grid.
        void navigate('/events', { replace: true })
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
    <Form id="formEvent" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} note={summary || locked ? <>{summary}{locked && <Alert tone="info" title={pageTitle}>This event is completed, so its details can no longer be changed. To change it, reopen it from the event view page.</Alert>}</> : undefined}>
      <FormRequiredNote id="txtEventRequiredNote" />
      {/* One panel: the sections follow each other in the form, so the form gathers them (Basic, the cover images and the event logo of the edit page, Schedule, Money, Greetings, Event Settings). */}
      <FormSection id="sectionEventBasic" title="Basic">
        <FormGrid cols={4}>
          <FormSpan>
            <FormGrid cols={2}>
              <FormTextField control={control} id="txtEventName" name="name" label="Event Name" required autoFocus placeholder="Enter event name" maxLength={EVENT_FIELD_LIMITS.name} disabled={locked} autoComplete="off" />
              <FormGrid cols={2}>
                <Show when={modeOfEvent === EVENT_MODES.online} fallback={<FormSelect control={control} id="ddlEventLocation" name="locationId" label="Location" required clearable={false} placeholder="Select location" options={toLookupOptions(options.locations)} disabled={locked} />}>
                  <FormTextField control={control} id="txtEventMeetingLink" name="meetingLink" label="Meeting Link" required type="url" placeholder="Enter meeting link" hint="The web address participants use to join, starting with HTTP or HTTPS." maxLength={EVENT_FIELD_LIMITS.meetingLink} disabled={locked} autoComplete="off" />
                </Show>
                <FormRadioGroup control={control} id="rdoModeOfEvent" name="modeOfEvent" legend="Mode Of Event" inline options={modeOptions} />
              </FormGrid>
            </FormGrid>
          </FormSpan>
          <FormSelect control={control} id="ddlEventCategory" name="categoryId" label="Event Category" info="The broad group used for reports and budgets, e.g. Fundraiser." required clearable={false} placeholder="Select category" options={toLookupOptions(options.categories)} disabled={locked} />
          <FormSelect control={control} id="ddlEventType" name="eventTypeId" label="Event Type" info="The format of the gathering, e.g. Retreat or Conference." placeholder="Select type" options={toLookupOptions(options.eventTypes)} disabled={locked} />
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
          <FormSpan>
            <FormGrid cols={2}>
              <FormMultiSelect
                control={control}
                id="ddlEventContacts"
                name="contactIds"
                label="Event Members"
                placeholder="Select event members"
                options={contactOptions}
                onSearch={setContactText}
                loading={contactPicks.isFetching || savedContacts.isFetching}
                disabled={locked}
              />
              <FormTextarea control={control} id="txtaEventDescription" name="description" label="Description" required placeholder="Enter description" rows={1} maxLength={EVENT_FIELD_LIMITS.description} showCount disabled={locked} />
            </FormGrid>
          </FormSpan>
        </FormGrid>
      </FormSection>
      <Show when={coverImages ?? eventLogo}>
        <FormSection id="sectionEventImages" title="Cover Images and Event Logo">
          <FormGrid cols={2}>
            {coverImages}
            {eventLogo}
          </FormGrid>
        </FormSection>
      </Show>

      {/* The time zone field is hidden for now: the form keeps the zone of the event (a new event starts with the zone of the browser). */}
      <FormSection id="sectionEventSchedule" title="Schedule">
        <FormGrid cols={4}>
          <FormTextField control={control} id="dtpEventStartDate" name="startDate" label="Start Date" type="date" required placeholder="Select start date" hint={startDate ? formatDate(startDate) : undefined} min={event ? undefined : todayIsoDate()} disabled={locked} />
          <FormTextField control={control} id="dtpEventStartTime" name="startTime" label="Start Time" type="time" required placeholder="Select start time" disabled={locked} />
          <FormTextField control={control} id="dtpEventEndDate" name="endDate" label="End Date" type="date" required placeholder="Select end date" hint={[endDate ? formatDate(endDate) : '', duration ? `Duration: ${duration.text}` : ''].filter(Boolean).join(' - ') || undefined} min={startDate || undefined} disabled={locked} />
          <FormTextField control={control} id="dtpEventEndTime" name="endTime" label="End Time" type="time" required placeholder="Select end time" disabled={locked} />
        </FormGrid>
        <Show when={duration?.isLong === true}>
          <Alert tone="warning" title={pageTitle}>{`This event runs for ${duration?.text ?? ''}. Check the start and end dates.`}</Alert>
        </Show>
      </FormSection>

      <FormSection id="sectionEventGreetings" title="Greetings">
        <FormGrid cols={2}>
          <FormTextarea control={control} id="txtaGreeting1" name="greeting1" label="Welcome Headline" placeholder="Enter welcome headline" rows={2} maxLength={EVENT_FIELD_LIMITS.greeting} showCount disabled={locked} />
          <FormTextarea control={control} id="txtaGreeting2" name="greeting2" label="Welcome Message" placeholder="Enter welcome message" rows={2} maxLength={EVENT_FIELD_LIMITS.greeting} showCount disabled={locked} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionEventSettings" title="Event Settings">
        <Grid cols={3} gap={3}>
          {EVENT_MODULE_SWITCH_GROUPS.flatMap((group) => EVENT_MODULE_SWITCHES.filter((item) => group.names.includes(item.name))).map((item) => (
            <SecondaryCard key={item.name} id={`card${item.id.slice(3)}Setting`}><FormSwitch control={control} id={item.id} name={item.name} label={item.label} disabled={locked || (item.name === 'donationEnabled' && isFundRaising)} /></SecondaryCard>
          ))}
        </Grid>
      </FormSection>

      {/* Money comes last and is hidden only when the three Money switches above (Budget, Donation, In-Kind Gifts) are all off. */}
      <Show when={moneyEnabled}>
        <FormSection id="sectionEventFundRaising" title="Money">
          <FilterBar cols={4}>
            <FormSelect control={control} id="ddlEventCurrency" name="currencyCode" label="Currency" required clearable={false} placeholder="Select currency" options={toCurrencyOptions(options.currencies)} disabled={locked} />
            <FilterAction>
              <FormCheckbox control={control} id="chkIsFundRaising" name="isFundRaising" label="Is a fundraising event?" disabled={locked} />
            </FilterAction>
            <Show when={isFundRaising}>
              <FormTextField control={control} id="txtTargetAmount" name="targetAmount" label="Target Amount" type="number" required placeholder="Enter target amount" min={0} step="0.01" disabled={locked} />
            </Show>
            <FilterAction>
              <FormCheckbox control={control} id="chkIsGlobalShare" name="isGlobalShare" label="Share Globally" description="When on, this event is shared outside your own parish. Leave off to keep it within your parish." disabled={locked} />
            </FilterAction>
          </FilterBar>
          <Show when={currencyChanged}>
            <Alert tone="warning" title={pageTitle}>{`The currency changes from ${event?.currencyCode ?? ''} to ${currencyCode}. Existing amounts (tickets, donations, pledges, budgets) are not converted; they keep their numbers and show in ${currencyCode}.`}</Alert>
          </Show>
        </FormSection>
      </Show>

      <FormActions>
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
