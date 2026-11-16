import { Text } from '@app/components/layout'
import { Avatar } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useBadgeTemplateImage } from '../../hooks/useBadges'
import type { BadgeTemplate } from '../../types/Badge.types'

export interface BadgeTemplateThumbnailProps {
  eventId: number
  template: BadgeTemplate
}

/** The background image of a template as a small round picture of a list row (its file from the API); a template with no image says so. */
export function BadgeTemplateThumbnail({ eventId, template }: BadgeTemplateThumbnailProps) {
  //#region Hooks
  const file = useBadgeTemplateImage(eventId, template.id, template.hasBackground)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  if (!template.hasBackground) return <Text id={`txtBadgeNoImage${String(template.id)}`} tone="subtle">No Image</Text>
  return <Avatar name={template.title} src={url} size="md" />
  //#endregion
}
