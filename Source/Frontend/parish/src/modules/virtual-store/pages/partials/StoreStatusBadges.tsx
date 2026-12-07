import { Badge, Icon } from '@app/components/ui'
import { STORE_AVAILABILITY_VIEW, STORE_PUBLISH_VIEW } from '../../utils/virtualStoreUtils'
import { STORE_PUBLISH_STATUS } from '../../validators/VirtualStore.validator'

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

/** The one status of an item in a grid: the publish status while the item is not published (Draft, Unpublished, Archived), the availability (In Stock, Low Stock, Out Of Stock) once it is. */
export function StoreItemStatusBadge({ publishStatus, availabilityId }: { publishStatus: number; availabilityId: number }) {
  //#region Render
  return publishStatus === STORE_PUBLISH_STATUS.published ? <StoreAvailabilityBadge availabilityId={availabilityId} /> : <StorePublishBadge publishStatus={publishStatus} />
  //#endregion
}
