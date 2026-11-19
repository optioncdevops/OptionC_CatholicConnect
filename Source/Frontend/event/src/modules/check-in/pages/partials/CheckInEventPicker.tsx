import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Select } from '@app/components/form'
import { Show, Text } from '@app/components/layout'
import { Alert, Button, PrimaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { idToText } from '@app/utilities/valueConvert'
import { useCheckInEventPicks } from '../../hooks/useCheckIn'
import { toCheckInEventOptions, toCheckInEventPickQuery } from '../../utils/checkInUtils'
import { useLastEvent } from '@modules/event-context'

export interface CheckInEventPickerProps {
  /** The title of the page: the title of the error alert (rule F-11). */
  pageTitle: string
  /** Called with the id of the chosen event. */
  onPick: (eventId: number) => void
}

/**
 * The Choose An Event card: a select searched on the server (the start of the event name, debounced), shown when the address names no event.
 * Check-in is done while an event is happening, so the event that is happening now is the default selection: it is asked of the API on its own (the Ongoing
 * tab, the first by name), never found in the page of the typed search; without one, the last chosen event is. A line under the select says why it is selected.
 */
export function CheckInEventPicker({ pageTitle, onPick }: CheckInEventPickerProps) {
  //#region States
  const [text, setText] = useState('')
  //#endregion

  //#region Functions
  const search = useDebounce(text, appConfig.searchDebounceMs)
  const picks = useCheckInEventPicks(toCheckInEventPickQuery(search))
  const happeningNow = useCheckInEventPicks(toCheckInEventPickQuery('', 1))
  const ongoing = happeningNow.data?.[0]
  const { lastEvent, selectedValue, withLastEvent, chooseEvent } = useLastEvent()
  const found = withLastEvent(toCheckInEventOptions(picks.data))
  const options = ongoing && !found.some((option) => option.value === idToText(ongoing.id)) ? [...toCheckInEventOptions([ongoing]), ...found] : found
  const targetId = ongoing?.id ?? lastEvent?.id
  const reason = ongoing ? 'Selected because this event is happening now.' : lastEvent ? 'Selected because it is the event you used last.' : undefined
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Choose An Event" description="Choose the event whose attendees you want to check in. An event that is happening now is selected for you.">
      <Show when={picks.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(picks.error)}</Alert>
      </Show>
      <Select
        id="ddlCheckInEvent"
        label="Event"
        placeholder="Select event"
        value={ongoing ? idToText(ongoing.id) : selectedValue}
        clearable={false}
        options={options}
        loading={picks.isFetching}
        onSearch={setText}
        onChange={(value) => { chooseEvent(value, options, onPick) }}
      />
      <Show when={reason}>
        <Text id="txtCheckInEventReason" size="xs" tone="muted">{reason}</Text>
      </Show>
      <Show when={targetId}>
        <Button id="btnOpenLastEvent" variant="primary" onClick={() => { if (targetId) onPick(targetId) }}>{ongoing ? 'Open Event In Progress' : 'Open Last Used Event'}</Button>
      </Show>
    </PrimaryCard>
  )
  //#endregion
}
