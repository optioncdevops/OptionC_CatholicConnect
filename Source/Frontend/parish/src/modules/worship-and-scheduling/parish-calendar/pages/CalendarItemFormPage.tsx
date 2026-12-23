import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCalendarCategories, useCalendarItem, useCreateCalendarItem, useUpdateCalendarItem } from '../hooks/useParishCalendar'
import type { CalendarItemFormValues } from '../types/ParishCalendar.types'
import {
  CALENDAR_RECURRENCE_OPTIONS, CALENDAR_REMINDER_OPTIONS, CALENDAR_STATUS_OPTIONS, calendarItemDateFromState, calendarItemIdFromState, emptyCalendarItem,
  itemCategoryOptions, toCalendarItemFormValues, toCalendarItemInput, toCalendarItemUpdateInput,
} from '../utils/parishCalendarUtils'
import { CALENDAR_ITEM_LIMITS, calendarItemSchema } from '../validators/ParishCalendar.validator'

const PAGE_TITLE = 'Calendar Item Details'

/** Add (`/add-calendar-item`, an optional `{ date }`) and edit (`/edit-calendar-item`, `{ id }`) one item of the Parish Calendar. */
export default function CalendarItemFormPage() {
  const { pathname, state } = useLocation()
  const id = calendarItemIdFromState(state)
  const isEdit = pathname === '/edit-calendar-item'
  if (isEdit && id === undefined) return <Navigate to="/parish-calendar" replace />
  const day = calendarItemDateFromState(state)
  return <CalendarItemForm key={`${pathname}-${String(id ?? 0)}-${day}`} id={isEdit ? id : undefined} day={day} />
}

/**
 * The calendar item form: the title, the category (its colour on the calendar; the activity categories are filled from the Activities page, so they are not
 * offered), the place, the celebrant or coordinator, the audience, the status and the
 * description; then the days and times (an all-day item has no times), how it repeats and until when, and the reminder. A recurring item starts and ends on
 * one day. Read only without the right to write. Cancel and a saved form return to the calendar.
 */
function CalendarItemForm({ id, day }: { id: number | undefined; day: string }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/parish-calendar')
  const categories = useCalendarCategories()
  const existing = useCalendarItem(id)
  const create = useCreateCalendarItem()
  const update = useUpdateCalendarItem()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toCalendarItemFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<CalendarItemFormValues>({
    resolver: zodResolver(calendarItemSchema),
    defaultValues: emptyCalendarItem(day),
    values,
  })
  const isAllDay = useWatch({ control, name: 'isAllDay' })
  const recurrence = useWatch({ control, name: 'recurrence' })
  const categoryOptions = useMemo(() => itemCategoryOptions(categories.data ?? [], existing.data), [categories.data, existing.data])
  //#endregion

  //#region Functions
  const goToCalendar = () => { void navigate('/parish-calendar') }
  //#endregion

  //#region Handlers
  const handleValid = async (v: CalendarItemFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toCalendarItemInput(v)) : await update.mutateAsync(toCalendarItemUpdateInput(id, v)))
      goToCalendar()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CalendarItemFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (categories.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (categories.error || !categories.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(categories.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formCalendarItem" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionCalendarItem" title="Item Details">
          <FormGrid>
            <FormTextField control={control} id="txtCalendarItemTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={CALENDAR_ITEM_LIMITS.title} />
            <FormSelect control={control} id="ddlCalendarCategory" name="categoryId" label="Category" required placeholder="Select category" options={categoryOptions} hint="Activities are added on the Activities page." />
            <FormSelect control={control} id="ddlCalendarStatus" name="status" label="Status" required placeholder="Select status" options={[...CALENDAR_STATUS_OPTIONS]} clearable={false} />
            <FormSpan>
              <FormTextarea control={control} id="txtaCalendarDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={CALENDAR_ITEM_LIMITS.description} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionCalendarSchedule" title="Schedule">
          <FormSwitch control={control} id="chkCalendarAllDay" name="isAllDay" label="All Day" description="An all-day item has no start or end time." />
          <FormGrid cols={4}>
            <FormTextField control={control} id="dtpCalendarStartDate" name="startDate" label="Start Date" type="date" required placeholder="Select start date" />
            <Show when={!isAllDay}>
              <FormTextField control={control} id="dtpCalendarStartTime" name="startTime" label="Start Time" type="time" required placeholder="Select start time" />
            </Show>
            <FormTextField control={control} id="dtpCalendarEndDate" name="endDate" label="End Date" type="date" required placeholder="Select end date" />
            <Show when={!isAllDay}>
              <FormTextField control={control} id="dtpCalendarEndTime" name="endTime" label="End Time" type="time" required placeholder="Select end time" />
            </Show>
          </FormGrid>
          <FormGrid>
            <FormSelect control={control} id="ddlCalendarRecurrence" name="recurrence" label="Recurrence" placeholder="Select recurrence" options={[...CALENDAR_RECURRENCE_OPTIONS]} clearable={false} />
            <Show when={recurrence !== '0'}>
              <FormTextField control={control} id="dtpCalendarRecursUntil" name="recursUntil" label="Repeat Until" type="date" placeholder="Select last day" hint="Leave empty to repeat without end." />
            </Show>
            <FormSelect control={control} id="ddlCalendarReminder" name="reminderMinutes" label="Reminder" placeholder="Select reminder" options={[...CALENDAR_REMINDER_OPTIONS]} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionCalendarPeople" title="Location And People">
          <FormGrid>
            <FormTextField control={control} id="txtCalendarLocation" name="location" label="Location / Venue" placeholder="Enter location or venue" maxLength={CALENDAR_ITEM_LIMITS.location} />
            <FormTextField control={control} id="txtCalendarCoordinator" name="coordinator" label="Celebrant / Coordinator" placeholder="Enter celebrant or coordinator" maxLength={CALENDAR_ITEM_LIMITS.coordinator} />
            <FormTextField control={control} id="txtCalendarAudience" name="targetAudience" label="Target Audience" placeholder="Enter target audience" maxLength={CALENDAR_ITEM_LIMITS.audience} />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveCalendarItem" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelCalendarItem" variant="outline" onClick={goToCalendar} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
