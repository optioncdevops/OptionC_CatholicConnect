import { Layers, MapPin, Percent, Tag } from '@app/components/icons/fontAwesome'
import { Grid, StatCard } from '@app/components/layout'
import { Icon } from '@app/components/ui'
import { moneyText } from '../../utils/storeSalesUtils'

export interface OrderTotalsCardsProps {
  subtotal: number
  /** The tax rate in percent, as the label shows it. */
  taxRate: number
  taxAmount: number
  /** The delivery fee of a delivery order; leave it out for a pickup. */
  deliveryFee?: number
  total: number
  currency: string | null
}

/** The money of an order as a row of cards: the subtotal, the tax, the delivery fee of a delivery order and the total, which has the strongest colour. */
export function OrderTotalsCards({ subtotal, taxRate, taxAmount, deliveryFee, total, currency }: OrderTotalsCardsProps) {
  //#region Render
  return (
    <Grid cols={deliveryFee === undefined ? 3 : 4} gap={4}>
      <StatCard label="Subtotal" value={moneyText(subtotal, currency)} icon={<Icon as={Layers} />} tone="info" />
      <StatCard label={`Tax (${String(taxRate)} Percent)`} value={moneyText(taxAmount, currency)} icon={<Icon as={Percent} />} tone="warning" muted={taxAmount === 0} />
      {deliveryFee === undefined ? null : <StatCard label="Delivery Fee" value={moneyText(deliveryFee, currency)} icon={<Icon as={MapPin} />} tone="info" muted={deliveryFee === 0} />}
      <StatCard label="Total" value={moneyText(total, currency)} icon={<Icon as={Tag} />} tone="primary" />
    </Grid>
  )
  //#endregion
}
