import { Row, Text } from '@app/components/layout'
import { formatMoney } from '@app/utilities/money'

interface DonationTotalProps {
  /** Id of the amount (`txtTotalOnline`). */
  id: string
  /** The label before the amount ("Total", "Grand Total"). */
  label: string
  /** The sum over every row of the filter (the API's `totalAmount`), not only the page. */
  amount: number | undefined
}

/** The total under a donation table (legacy "Total:" footer), in dollars and cents. */
export function DonationTotal({ id, label, amount }: DonationTotalProps) {
  return (
    <Row justify="end" gap={2}>
      <Text weight="semibold">{`${label}:`}</Text>
      <Text id={id} weight="semibold">{formatMoney(amount ?? 0)}</Text>
    </Row>
  )
}
