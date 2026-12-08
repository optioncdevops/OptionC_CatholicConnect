import { Eye, Plus, Sparkles } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { StoreCatalogItem } from '../../types/VirtualStore.types'
import { priceText, quantityText } from '../../utils/virtualStoreUtils'
import { STORE_AVAILABILITY } from '../../validators/VirtualStore.validator'
import { StoreItemImageTile } from './StoreItemImageTile'
import { StoreAvailabilityBadge } from './StoreStatusBadges'

export interface StoreItemCardProps {
  item: StoreCatalogItem
  /** The currency of the store when it shows prices. */
  currency: string | null
  /** `grid` stacks the photo above the text (a card of the grid); `list` puts a small photo beside the text (a row of the list view). */
  layout?: 'grid' | 'list'
  onOpen: (item: StoreCatalogItem) => void
  /** When ordering is on for the signed-in member: adds one unit of the item to the cart. Without it, or when the item is out of stock, the card has no Add To Cart button (the member list hides the price when the store does not show prices, so the price cannot decide). */
  onAddToCart?: (item: StoreCatalogItem) => void
  /** True while a cart change is being saved. */
  addingToCart?: boolean
}

/** One card of the catalogue: the photo, the status and the tags, the name and the item code, the short description, the quantity with its unit and the price when the store shows them. */
export function StoreItemCard({ item, currency, layout = 'grid', onOpen, onAddToCart, addingToCart = false }: StoreItemCardProps) {
  //#region Render
  const quantity = quantityText(item.quantity, item.unitName)
  const price = priceText(item.price, currency, item.priceNote)
  const details = (
    <Stack gap={2}>
      <Row gap={2} wrap>
        <StoreAvailabilityBadge availabilityId={item.availabilityId} />
        <Show when={item.isFeatured}>
          <Badge tone="gold"><Icon as={Sparkles} size="xs" />Featured</Badge>
        </Show>
        <Show when={item.isNew}>
          <Badge tone="primary">New</Badge>
        </Show>
      </Row>
      <Text id={`txtStoreItemName${String(item.id)}`} size="md" weight="semibold">{item.name}</Text>
      <Show when={item.code}>
        <Text id={`txtStoreItemCode${String(item.id)}`} size="xs" tone="subtle">{item.code}</Text>
      </Show>
      <Show when={item.shortDescription}>
        <Text tone="muted">{item.shortDescription}</Text>
      </Show>
      <Text size="xs" tone="subtle">{item.categoryName}</Text>
      <Show when={quantity}>
        <Text id={`txtStoreItemQuantity${String(item.id)}`}>{`Quantity Available: ${quantity}`}</Text>
      </Show>
      <Show when={price}>
        <Text id={`txtStoreItemPrice${String(item.id)}`} weight="semibold">{price}</Text>
      </Show>
      <Show when={item.isStale}>
        <Text size="xs" tone="muted">Please Confirm Availability With The Office.</Text>
      </Show>
      <Text size="xs" tone="subtle">{`Last Updated ${formatDate(item.lastUpdated)}`}</Text>
      <Row gap={2} wrap>
        <Button id={`btnViewStoreItem${String(item.id)}`} variant="outline" size="sm" startIcon={<Icon as={Eye} />} onClick={() => { onOpen(item) }}>View Details</Button>
        <Show when={onAddToCart && item.availabilityId !== STORE_AVAILABILITY.outOfStock}>
          <Button id={`btnAddStoreItemToCart${String(item.id)}`} variant="primary" size="sm" startIcon={<Icon as={Plus} />} loading={addingToCart} onClick={() => { onAddToCart?.(item) }}>Add To Cart</Button>
        </Show>
      </Row>
    </Stack>
  )
  return (
    <SecondaryCard id={`cardStoreItem${String(item.id)}`}>
      {layout === 'list'
        ? (
            <Row gap={4} align="start" wrap>
              <StoreItemImageTile itemId={item.id} imageId={item.mainImageId} name={item.name} scope="catalog" aspect="thumb" />
              {details}
            </Row>
          )
        : (
            <Stack gap={3}>
              <StoreItemImageTile itemId={item.id} imageId={item.mainImageId} name={item.name} scope="catalog" />
              {details}
            </Stack>
          )}
    </SecondaryCard>
  )
  //#endregion
}
