import { useCallback, useState } from 'react'
import type { Option } from '@app/components/form'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'

/** The event the user chose last on a page that asks "Choose An Event". */
export interface LastEvent {
  id: number
  name: string
}

/** The key of the browser session storage that holds the last chosen event (the value never leaves the browser). */
const STORAGE_KEY = 'event.lastChosenEvent'

/** Reads the stored event; `undefined` when there is none, it is not valid or the storage is blocked (private window, cleared site data). */
const readLastEvent = (): LastEvent | undefined => {
  try {
    const text = window.sessionStorage.getItem(STORAGE_KEY)
    if (text === null) return undefined
    const value = JSON.parse(text) as Partial<LastEvent> | null
    return typeof value?.id === 'number' && value.id > 0 && typeof value.name === 'string' ? { id: value.id, name: value.name } : undefined
  } catch {
    return undefined
  }
}

/** Stores the event; a blocked storage only means the choice is not remembered. */
const writeLastEvent = (event: LastEvent): void => {
  try {
    window.sessionStorage.setItem(STORAGE_KEY, JSON.stringify(event))
  } catch {
    // The page works without the memory.
  }
}

/** What an event picker needs of the memory of the last chosen event. */
export interface LastEventPicker {
  /** The last chosen event, or `undefined`. */
  lastEvent: LastEvent | undefined
  /** The option value to show as the selection (the id as text), or `null` when no event was chosen yet. */
  selectedValue: string | null
  /** The options with the last event first when the search result does not hold it, so the select can show its name; while a search text is typed the list is exactly the search result. */
  withLastEvent: (options: Option[], search?: string) => Option[]
  /** Handles a choice of the select: remembers the event (its name is read from the options) and passes its id on. */
  chooseEvent: (value: string | null, options: readonly Option[], onPick: (eventId: number) => void) => void
  /** Remembers an event the page already knows (opened from a list or an event page). */
  rememberEvent: (id: number, name: string) => void
}

/**
 * The last chosen event of this browser session. The event pickers use it as their default selection; a page that takes `?eventId=` in the
 * address keeps priority over it.
 */
export function useLastEvent(): LastEventPicker {
  const [lastEvent, setLastEvent] = useState<LastEvent | undefined>(readLastEvent)

  const rememberEvent = useCallback((id: number, name: string) => {
    const event = { id, name }
    writeLastEvent(event)
    setLastEvent(event)
  }, [])

  const withLastEvent = useCallback((options: Option[], search = ''): Option[] => {
    if (lastEvent === undefined || search.trim() !== '') return options
    const value = idToText(lastEvent.id)
    return options.some((option) => option.value === value) ? options : [{ value, label: lastEvent.name }, ...options]
  }, [lastEvent])

  const chooseEvent = useCallback((value: string | null, options: readonly Option[], onPick: (eventId: number) => void) => {
    const id = toPositiveInt(value)
    if (id === undefined) return
    rememberEvent(id, options.find((option) => option.value === value)?.label ?? '')
    onPick(id)
  }, [rememberEvent])

  return { lastEvent, selectedValue: lastEvent ? idToText(lastEvent.id) : null, withLastEvent, chooseEvent, rememberEvent }
}
