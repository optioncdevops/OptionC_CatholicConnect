import { useEffect, useState } from 'react'
import { Grid, Show, Text } from '@app/components/layout'
import { SecondaryCard } from '@app/components/ui'
import { timeUntil } from '@app/utilities/dateFormat'
import { COUNTDOWN_TICK_MS, countdownTiles } from '../../utils/publicEventUtils'
import type { PublicEventDetail } from '../../types/PublicEvent.types'

export interface EventCountdownProps {
  event: PublicEventDetail
}

/**
 * The countdown of the legacy preview page: Day, Hour, Minutes and Seconds to the start of the event, ticking every second. Once the event has started it says so, and a completed
 * event says it has ended. The time left is counted on the clock of the visitor's device from the event's own start date and time.
 */
export function EventCountdown({ event }: EventCountdownProps) {
  //#region States
  const [left, setLeft] = useState(() => timeUntil(event.startDate, event.startTime))
  const running = !event.isCompleted
  //#endregion

  //#region Effects
  useEffect(() => {
    if (!running) return
    const timer = window.setInterval(() => { setLeft(timeUntil(event.startDate, event.startTime)) }, COUNTDOWN_TICK_MS)
    return () => { window.clearInterval(timer) }
  }, [running, event.startDate, event.startTime])
  //#endregion

  //#region Render
  const tiles = countdownTiles(left)
  const started = tiles.every((tile) => tile.value === '00')
  return (
    <>
      <Show when={event.isCompleted}>
        <Text id="txtEventEnded" size="lg" weight="semibold">This Event Has Ended.</Text>
      </Show>
      <Show when={running && started}>
        <Text id="txtEventStarted" size="lg" weight="semibold">This Event Has Started.</Text>
      </Show>
      <Show when={running && !started}>
        <Grid cols={4}>
          {tiles.map((tile) => (
            <SecondaryCard key={tile.label}>
              <Text id={`txtCountdown${tile.label}`} size="lg" weight="bold">{tile.value}</Text>
              <Text size="xs" tone="muted">{tile.label}</Text>
            </SecondaryCard>
          ))}
        </Grid>
      </Show>
    </>
  )
  //#endregion
}
