import { Row } from '@app/components/layout'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'

export interface ClusterCardTitleProps {
  /** The outline icon before the title. */
  icon: AppIconComponent
  /** The title (Title Case). */
  title: string
}

/** The title of a card of the Cluster Dashboard: an outline icon and the text on one line, so every card of the page opens the same way. */
export function ClusterCardTitle({ icon, title }: ClusterCardTitleProps) {
  return (
    <Row as="span" gap={2}>
      <Icon as={icon} />
      {title}
    </Row>
  )
}
