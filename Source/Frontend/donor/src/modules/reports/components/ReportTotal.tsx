import { Row, Text } from '@app/components/layout'
import { formatMoney } from '@app/utilities/money'

interface ReportTotalProps {
  /** Id of the amount (`txtGrandTotal`). */
  id: string
  /** The label before the amount ("Grand Total", "Estimated Grand Total"). */
  label: string
  /** The sum over every row of the filter (the API's total), not only the page. */
  amount: number | undefined
}

/** The total under a report table (legacy footer), in dollars and cents. */
export function ReportTotal({ id, label, amount }: ReportTotalProps) {
  return (
    <Row justify="end" gap={2}>
      <Text weight="semibold">{`${label}:`}</Text>
      <Text id={id} weight="semibold">{formatMoney(amount ?? 0)}</Text>
    </Row>
  )
}
