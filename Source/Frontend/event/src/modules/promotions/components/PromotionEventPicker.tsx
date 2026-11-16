import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Select } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Alert, PrimaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { usePromotionEventPicks } from '../hooks/usePromotions'
import { toPromotionEventOptions, toPromotionEventPickQuery } from '../utils/promotionUtils'

export interface PromotionEventPickerProps {
  /** Id of the select (`ddlMarketingEvent`). */
  id: string
  /** The title of the page: the title of the error alert (rule F-11). */
  pageTitle: string
  /** The sentence under the card title. */
  description: string
  /** Called with the id of the chosen event. */
  onPick: (eventId: number) => void
}

/** The Choose An Event card of the Marketing and Send Invitations pages: a select searched on the server (the start of the event name, debounced). */
export function PromotionEventPicker({ id, pageTitle, description, onPick }: PromotionEventPickerProps) {
  //#region States
  const [text, setText] = useState('')
  //#endregion

  //#region Functions
  const search = useDebounce(text, appConfig.searchDebounceMs)
  const picks = usePromotionEventPicks(toPromotionEventPickQuery(search))
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Choose An Event" description={description}>
      <Show when={picks.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(picks.error)}</Alert>
      </Show>
      <Select
        id={id}
        label="Event"
        placeholder="Select event"
        value={null}
        clearable={false}
        options={toPromotionEventOptions(picks.data)}
        loading={picks.isFetching}
        onSearch={setText}
        onChange={(value) => { const eventId = toPositiveInt(value); if (eventId !== undefined) onPick(eventId) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
