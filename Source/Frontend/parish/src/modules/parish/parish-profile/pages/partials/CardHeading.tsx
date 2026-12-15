import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { Row } from '@app/components/layout'
import { Icon } from '@app/components/ui'

/** The title of a card of the Parish page: its icon before the words (the parish-profile design, 2026-12-10). */
export function CardHeading({ icon, children }: { icon: AppIconComponent; children: string }) {
  return (
    <Row as="span" gap={2}>
      <Icon as={icon} />
      {children}
    </Row>
  )
}
