import { useState } from 'react'
import { idToText } from '@app/utilities/valueConvert'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Select } from '@app/components/form'
import { FilterBar, Show, Text } from '@app/components/layout'
import { Alert, Button, PrimaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useBadgeEventPicks } from '../../hooks/useBadges'
import { toBadgeEventOptions, toBadgeEventPickQuery } from '../../utils/badgeUtils'
import { useLastEvent } from '@modules/event-context'

export interface BadgeEventPickerProps {
  /** The title of the page: the title of the error alert (rule F-11). */
  pageTitle: string
  /** Called with the id of the chosen event. */
  onPick: (eventId: number) => void
}

/** The Choose An Event card: a select searched on the server (the start of the event name, debounced), shown when the address names no event. */
export function BadgeEventPicker({ pageTitle, onPick }: BadgeEventPickerProps) {
  //#region States
  const [text, setText] = useState('')
  //#endregion

  //#region Functions
  const search = useDebounce(text, appConfig.searchDebounceMs)
  const picks = useBadgeEventPicks(toBadgeEventPickQuery(search))
  const happeningNow = useBadgeEventPicks(toBadgeEventPickQuery('', 1))
  const ongoing = happeningNow.data?.[0]
  const { lastEvent, selectedValue, withLastEvent, chooseEvent } = useLastEvent()
  const found = withLastEvent(toBadgeEventOptions(picks.data), search)
  const options = ongoing && !found.some((option) => option.value === idToText(ongoing.id)) ? [...toBadgeEventOptions([ongoing]), ...found] : found
  const targetId = ongoing?.id ?? lastEvent?.id
  const reason = ongoing ? 'Selected because this event is happening now.' : lastEvent ? 'Selected because it is the event you used last.' : undefined
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Choose An Event">
      <Show when={picks.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(picks.error)}</Alert>
      </Show>
      <FilterBar>
        <Select
          id="ddlBadgeEvent"
          label="Event"
          placeholder="Select event"
          value={ongoing ? idToText(ongoing.id) : selectedValue}
          clearable={false}
          options={options}
          loading={picks.isFetching}
          onSearch={setText}
          onChange={(value) => { chooseEvent(value, options, onPick) }}
        />
      </FilterBar>
      <Show when={reason}>
        <Text id="txtPickerEventReason" size="xs" tone="muted">{reason}</Text>
      </Show>
      <Show when={targetId}>
        <Button id="btnOpenLastEvent" variant="primary" onClick={() => { if (targetId) onPick(targetId) }}>Continue</Button>
      </Show>
    </PrimaryCard>
  )
  //#endregion
}
