import type { ReactNode } from 'react'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { Row, Text } from '@app/components/layout'
import { Icon, PrimaryCard } from '@app/components/ui'

export interface OrderSectionCardProps {
  /** Id of the card (`cardOrderItems`). */
  id: string
  /** The icon in front of the title. */
  icon: AppIconComponent
  title: string
  /** The right side of the title row: buttons or a badge. */
  actions?: ReactNode
  children?: ReactNode
}

/** One section of a detail dialog (Order Items, History, Payment): a card whose title row carries an icon, so every dialog of the store reads the same way. */
export function OrderSectionCard({ id, icon, title, actions, children }: OrderSectionCardProps) {
  //#region Render
  return (
    <PrimaryCard id={id} title={<Row gap={2}><Icon as={icon} /><Text weight="semibold">{title}</Text></Row>} actions={actions}>
      {children}
    </PrimaryCard>
  )
  //#endregion
}
