import { Save } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextarea } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, PrimaryCard, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUpdateGreetings } from '../../hooks/useEvents'
import type { EventDetail, EventGreetingsFormValues } from '../../types/Event.types'
import { toGreetingsInput, toGreetingsValues } from '../../utils/eventUtils'
import { EVENT_FIELD_LIMITS, eventGreetingsSchema } from '../../validators/Event.validator'

export interface EventGreetingsCardProps {
  event: EventDetail
  /** True for a Completed event: the greetings are shown but cannot be changed. */
  locked: boolean
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/** The Greetings card of the event form: the two greeting texts, saved by their own endpoint (`Event/UpdateGreetings`), apart from the event form. */
export function EventGreetingsCard({ event, locked, pageTitle }: EventGreetingsCardProps) {
  //#region Hooks
  const update = useUpdateGreetings()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<EventGreetingsFormValues>({
    resolver: zodResolver(eventGreetingsSchema),
    defaultValues: toGreetingsValues(event),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: EventGreetingsFormValues) => {
    try {
      notify.result(pageTitle, await update.mutateAsync({ id: event.id, input: toGreetingsInput(values) }))
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  const onInvalid = (errors: FieldErrors<EventGreetingsFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Greetings" description="Two short messages shown to the people who register for the event.">
      <Form id="formEventGreetings" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextarea control={control} id="txtaGreeting1" name="greeting1" label="Greeting 1" placeholder="Enter greeting 1" rows={2} maxLength={EVENT_FIELD_LIMITS.greeting} showCount disabled={locked} />
        <FormTextarea control={control} id="txtaGreeting2" name="greeting2" label="Greeting 2" placeholder="Enter greeting 2" rows={2} maxLength={EVENT_FIELD_LIMITS.greeting} showCount disabled={locked} />
        <Show when={!locked}>
          <FormActions variant="inline">
            <Button startIcon={<Icon as={Save} />} id="btnSaveEventGreetings" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </FormActions>
        </Show>
      </Form>
    </PrimaryCard>
  )
  //#endregion
}
