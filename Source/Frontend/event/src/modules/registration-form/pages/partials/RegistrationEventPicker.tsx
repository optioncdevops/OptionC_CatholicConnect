import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Select } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Alert, Button, PrimaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useRegistrationEventPicks } from '../../hooks/useRegistration'
import { toRegistrationEventOptions, toRegistrationEventPickQuery } from '../../utils/registrationUtils'
import { LastEventNote, useLastEvent } from '@modules/event-context'

export interface RegistrationEventPickerProps {
  /** The title of the page: the title of the error alert (rule F-11). */
  pageTitle: string
  /** Called with the id of the chosen event. */
  onPick: (eventId: number) => void
}

/** The Choose An Event card: a select searched on the server (the start of the event name, debounced), shown when the address names no event. */
export function RegistrationEventPicker({ pageTitle, onPick }: RegistrationEventPickerProps) {
  //#region States
  const [text, setText] = useState('')
  //#endregion

  //#region Functions
  const search = useDebounce(text, appConfig.searchDebounceMs)
  const picks = useRegistrationEventPicks(toRegistrationEventPickQuery(search))
  const { lastEvent, selectedValue, withLastEvent, chooseEvent } = useLastEvent()
  const options = withLastEvent(toRegistrationEventOptions(picks.data))
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Choose An Event" description="Choose the event whose registration form and settings you want to see.">
      <Show when={picks.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(picks.error)}</Alert>
      </Show>
      <Select
        id="ddlRegistrationEvent"
        label="Event"
        placeholder="Select event"
        value={selectedValue}
        clearable={false}
        options={options}
        loading={picks.isFetching}
        onSearch={setText}
        onChange={(value) => { chooseEvent(value, options, onPick) }}
      />
      <Show when={lastEvent}>
        <LastEventNote />
        <Button id="btnOpenLastEvent" variant="primary" onClick={() => { if (lastEvent) onPick(lastEvent.id) }}>Open Last Used Event</Button>
      </Show>
    </PrimaryCard>
  )
  //#endregion
}
