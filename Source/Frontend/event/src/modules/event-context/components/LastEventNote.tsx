import { Text } from '@app/components/layout'

/** The line under an event picker that says why an event is already selected: it is the event the user used last. */
export function LastEventNote() {
  return <Text id="txtLastEventNote" size="xs" tone="muted">Selected because it is the event you used last.</Text>
}
