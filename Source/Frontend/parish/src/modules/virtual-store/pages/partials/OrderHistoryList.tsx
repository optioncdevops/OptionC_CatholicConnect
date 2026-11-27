import { Stack, Text } from '@app/components/layout'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { StoreOfficeOrderHistory, StoreOrderHistory } from '../../types/StoreOrders.types'

export interface OrderHistoryListProps {
  history: (StoreOrderHistory | StoreOfficeOrderHistory)[]
}

/** The steps of an order, oldest first: the status it moved to, when, who made the change (office only) and the note. */
export function OrderHistoryList({ history }: OrderHistoryListProps) {
  //#region Render
  return (
    <Stack gap={1}>
      <Text id="txtOrderHistoryTitle" weight="semibold">History</Text>
      {history.map((step) => (
        <Text key={step.historyId} id={`txtOrderHistory${String(step.historyId)}`} tone="muted">
          {`${step.toStatusName} On ${formatUtcDateTime(step.changedAt)}${'changedByName' in step && step.changedByName ? ` By ${step.changedByName}` : ''}${step.note ? ` - ${step.note}` : ''}`}
        </Text>
      ))}
    </Stack>
  )
  //#endregion
}
