import { useEffect, useState } from 'react'
import { Row, Show } from '@app/components/layout'
import { HeroNote, HeroStat } from '@app/components/ui'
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
        <HeroNote id="txtEventEnded">This event has ended.</HeroNote>
      </Show>
      <Show when={running && started}>
        <HeroNote id="txtEventStarted">This event has started.</HeroNote>
      </Show>
      <Show when={running && !started}>
        <Row gap={3} wrap>
          {tiles.map((tile) => (
            <HeroStat key={tile.label} id={`txtCountdown${tile.label}`} value={tile.value} label={tile.label} />
          ))}
        </Row>
      </Show>
    </>
  )
  //#endregion
}
