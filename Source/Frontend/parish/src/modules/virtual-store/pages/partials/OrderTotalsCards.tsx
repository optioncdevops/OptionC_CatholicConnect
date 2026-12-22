import { FigureBand } from '@app/components/portal'
import { Layers, MapPin, Tag } from '@app/components/icons/fontAwesome'

import { Icon } from '@app/components/ui'
import { moneyText } from '../../utils/storeSalesUtils'

export interface OrderTotalsCardsProps {
  subtotal: number
  /** The delivery fee of a delivery order; leave it out for a pickup. */
  deliveryFee?: number
  total: number
  currency: string | null
}

/** The money of an order as a row of cards: the subtotal, the delivery fee of a delivery order and the total, which has the strongest colour. */
export function OrderTotalsCards({ subtotal, deliveryFee, total, currency }: OrderTotalsCardsProps) {
  //#region Render
  return (
    <FigureBand
      id="secOrderTotalsCardsFigures"
      items={[
        { id: 'crdOrderTotalsSubtotal', label: 'Subtotal', value: moneyText(subtotal, currency), icon: <Icon as={Layers} />, tone: 'info' as const },
        ...(deliveryFee === undefined ? [] : [{ id: 'crdOrderTotalsDeliveryFee', label: 'Delivery Fee', value: moneyText(deliveryFee, currency), icon: <Icon as={MapPin} />, tone: 'info' as const, zero: deliveryFee === 0 }]),
        { id: 'crdOrderTotalsTotal', label: 'Total', value: moneyText(total, currency), icon: <Icon as={Tag} />, tone: 'primary' as const },
      ]}
    />
  )
  //#endregion
}
