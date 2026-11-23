import { useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormSwitch, Switch } from '@app/components/form'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { EventBand } from '@modules/event-context'
import { useUpdateEventSetting } from '../../hooks/useEventSettings'
import type { EventSettingDetail, EventSettingFormValues } from '../../types/EventSetting.types'
import { EVENT_SETTING_SWITCHES, toFormValues, toInput } from '../../utils/eventSettingUtils'
import { eventSettingSchema } from '../../validators/EventSetting.validator'

export interface EventSettingFormProps {
  eventId: number
  detail: EventSettingDetail
  /** False for a Read Only role: every switch is read only and there is no Save. */
  canWrite: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/** The switches of one event. Event Basic Info is shown on and cannot be switched off; every switch and Save are locked for a Completed event (the API refuses a change too). */
export function EventSettingForm({ eventId, detail, canWrite, pageTitle }: EventSettingFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const update = useUpdateEventSetting()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<EventSettingFormValues>({
    resolver: zodResolver(eventSettingSchema),
    defaultValues: toFormValues(detail),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: EventSettingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync({ eventId, input: toInput(values) }))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<EventSettingFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formEventSetting" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <EventBand id="txtSettingEventName" eventId={eventId} name={detail.eventName} />
      <Show when={detail.isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its settings can be viewed but not changed.</Alert>
      </Show>
      <PrimaryCard title="Event Modules" description="Switch on the modules this event uses.">
        <Stack gap={4}>
          <Switch id="chkEventBasicInfo" label="Event Basic Info" description="Always on." checked disabled onChange={() => undefined} />
          {EVENT_SETTING_SWITCHES.map((item) => (
            <FormSwitch
              key={item.name}
              control={control}
              id={item.id}
              name={item.name}
              label={item.label}
              disabled={!canWrite || detail.isCompleted}
            />
          ))}
        </Stack>
      </PrimaryCard>
      <FormActions variant="inline">
        <Show when={canWrite && !detail.isCompleted}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveEventSetting" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelEventSetting" variant="outline" onClick={() => { void navigate('/events') }} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
