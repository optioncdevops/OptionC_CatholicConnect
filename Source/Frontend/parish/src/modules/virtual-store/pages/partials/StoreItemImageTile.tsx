import type { ReactNode } from 'react'
import { Avatar, ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useCatalogImage, useStoreItemImage } from '../../hooks/useVirtualStore'

export interface StoreItemImageTileProps {
  itemId: number
  /** The photo to show; null shows the placeholder without a request. */
  imageId: number | null
  name: string
  /** `catalog` reads the photo of a published item (every role with the right); `staff` reads any photo of the parish (Read/Write only). */
  scope: 'catalog' | 'staff'
  aspect?: 'photo' | 'square' | 'thumb'
  caption?: string
  /** Controls shown at the end of the caption line (Make Main, Delete). */
  actions?: ReactNode
}

/** One photo of an item, read from the API as a blob (an object URL while the page lives); the browser never receives a file path. */
export function StoreItemImageTile({ itemId, imageId, name, scope, aspect = 'photo', caption, actions }: StoreItemImageTileProps) {
  //#region Hooks
  const catalog = useCatalogImage(itemId, scope === 'catalog' ? imageId : null)
  const staff = useStoreItemImage(itemId, scope === 'staff' ? imageId : null)
  const url = useObjectUrl(scope === 'catalog' ? catalog.data : staff.data)
  //#endregion

  //#region Render
  return <ImagePreview id={`imgStoreItem${String(itemId)}Photo${String(imageId ?? 0)}`} src={url} alt={name} caption={caption} actions={actions} loading={scope === 'catalog' ? catalog.isLoading : staff.isLoading} aspect={aspect} />
  //#endregion
}

/** The photo of an item as a small round picture for a table row (the initials of the item while it has none). */
export function StoreItemThumb({ itemId, imageId, name }: { itemId: number; imageId: number | null; name: string }) {
  //#region Hooks
  const staff = useStoreItemImage(itemId, imageId)
  const url = useObjectUrl(staff.data)
  //#endregion

  //#region Render
  return <Avatar name={name} src={url ?? undefined} size="md" />
  //#endregion
}
