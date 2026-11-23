import { Row, Show, Text } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import { eventOrCategory } from '../utils/reportUtils'

interface EventOrCategoryCellProps {
  row: { isOrgDonation: boolean; eventName: string | null; categoryName: string | null }
}

/** The Event Name cell: the event, or the category with the "Organization" badge for an organisation donation (the legacy pink row). */
export function EventOrCategoryCell({ row }: EventOrCategoryCellProps) {
  return (
    <Row gap={2} wrap>
      <Text as="span">{eventOrCategory(row)}</Text>
      <Show when={row.isOrgDonation}>
        <Badge tone="warning">Organization</Badge>
      </Show>
    </Row>
  )
}
