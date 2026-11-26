import { Badge, Icon } from '@app/components/ui'
import { STORE_AVAILABILITY_VIEW, STORE_PUBLISH_VIEW } from '../../utils/virtualStoreUtils'

/** The availability of an item as text and an icon (never colour alone); an unknown id shows nothing. */
export function StoreAvailabilityBadge({ availabilityId }: { availabilityId: number }) {
  //#region Render
  const view = STORE_AVAILABILITY_VIEW[availabilityId]
  if (!view) return null
  return <Badge tone={view.tone}><Icon as={view.icon} size="xs" />{view.label}</Badge>
  //#endregion
}

/** The publish status of an item (Draft, Published, Unpublished, Archived). */
export function StorePublishBadge({ publishStatus }: { publishStatus: number }) {
  //#region Render
  const view = STORE_PUBLISH_VIEW[publishStatus]
  if (!view) return null
  return <Badge tone={view.tone}>{view.label}</Badge>
  //#endregion
}
