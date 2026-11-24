import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Select } from '@app/components/form'
import { FilterBar, Show, Text } from '@app/components/layout'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useContactEventPicks } from '../../hooks/useContacts'
import { toContactEventOptions, toContactEventPickQuery } from '../../utils/contactUtils'

export interface ContactEventSelectProps {
  /** The id of the chosen event as text, or blank for all events. */
  value: string
  /** Called with the id of the chosen event as text, or blank when the choice is cleared. */
  onChange: (value: string) => void
}

/** The event filter of the contact list: a select of the events of the parish, searched on the server (the start of the event name, debounced), cleared to show every event. */
export function ContactEventSelect({ value, onChange }: ContactEventSelectProps) {
  //#region States
  const [text, setText] = useState('')
  //#endregion

  //#region Functions
  const search = useDebounce(text, appConfig.searchDebounceMs)
  const picks = useContactEventPicks(toContactEventPickQuery(search))
  const options = toContactEventOptions(picks.data)
  //#endregion

  //#region Render
  return (
    <>
      <FilterBar>
        <Select id="filterContactEvent" label="Filter By Event" placeholder="All events" value={value} options={options} loading={picks.isFetching} onSearch={setText} onChange={(next) => { onChange(next ?? '') }} />
      </FilterBar>
      <Show when={picks.error}>
        <Text id="txtContactEventError" size="xs" tone="danger">{errorMessage(picks.error)}</Text>
      </Show>
    </>
  )
  //#endregion
}
