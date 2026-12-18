import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useShopOptions } from '../hooks/useStoreOrders'
import { useCatalogBanner, useCatalogItem } from '../hooks/useVirtualStore'
import { STORE_PATHS, priceText, quantityText, storeIdFromState, storeShopStateFrom } from '../utils/virtualStoreUtils'
import { StoreBanner } from './partials/StoreBanner'
import { StoreItemImageTile } from './partials/StoreItemImageTile'
import { StoreAvailabilityBadge } from './partials/StoreStatusBadges'

const PAGE_TITLE = 'Item Details'

/**
 * The details of one item for a member (`/store-item`, the id in `location.state`): every photo, the full description, the availability, the quantity and the price
 * when the store shows them, when it was last updated, and the store hours and contact beneath. Only a published item of an enabled store is found (the API answers
 * 404 otherwise).
 */
export default function StoreItemDetailsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = storeIdFromState(state)
  const item = useCatalogItem(id)
  const banner = useCatalogBanner()
  const shopOptions = useShopOptions()
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={STORE_PATHS.list} replace />
  if (item.isLoading || banner.isLoading) return <PageSpinner />

  const back = <Button id="btnBackToStore" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(STORE_PATHS.list, { state: { shop: storeShopStateFrom(state) } }) }}>Back To Store</Button>
  if (item.error || !item.data)
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(item.error)}</Alert>
      </Stack>
    )

  const detail = item.data
  const currency = banner.data?.showPrices === true ? banner.data.currency : null
  const quantity = quantityText(detail.quantity, detail.unitName)
  const price = priceText(detail.price, currency, detail.priceNote)
  const images = [...detail.images.filter((image) => image.isMain), ...detail.images.filter((image) => !image.isMain)]
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
      <PrimaryCard id="cardStoreItemDetails" title={detail.name} description={detail.categoryName}>
        <Grid cols="1-2" gap={6}>
          <Stack gap={4}>
            <Show when={images.length > 0}>
              <Grid cols={images.length > 1 ? 2 : 1}>
                {images.map((image) => (
                  <StoreItemImageTile key={image.id} itemId={detail.id} imageId={image.id} name={detail.name} scope="catalog" />
                ))}
              </Grid>
            </Show>
            <Show when={images.length === 0}>
              <StoreItemImageTile itemId={detail.id} imageId={null} name={detail.name} scope="catalog" />
            </Show>
          </Stack>
          <Stack gap={4}>
            <Row gap={2} wrap>
              <StoreAvailabilityBadge availabilityId={detail.availabilityId} />
              <Show when={detail.isFeatured}>
                <Badge tone="gold">Featured</Badge>
              </Show>
              <Show when={detail.isNew}>
                <Badge tone="primary">New</Badge>
              </Show>
            </Row>
            <Show when={detail.code}>
              <Text id="txtStoreItemCode" size="xs" tone="subtle">{detail.code}</Text>
            </Show>
            <Show when={detail.shortDescription}>
              <Text id="txtStoreItemShortDescription" weight="medium">{detail.shortDescription}</Text>
            </Show>
            <Show when={detail.fullDescription}>
              <Text id="txtStoreItemFullDescription">{detail.fullDescription}</Text>
            </Show>
            <Show when={quantity}>
              <Text id="txtStoreItemQuantity">{`Quantity Available: ${quantity}`}</Text>
            </Show>
            <Show when={price}>
              <Text id="txtStoreItemPrice" weight="semibold">{price}</Text>
            </Show>
            <Show when={detail.isStale}>
              <Alert tone="warning" title="Please Confirm Availability">Please confirm availability with the parish office before you visit.</Alert>
            </Show>
            <Text size="xs" tone="subtle">{`Last Updated ${formatDate(detail.lastUpdated)}`}</Text>
          </Stack>
        </Grid>
      </PrimaryCard>
      <Show when={banner.data}>
        {banner.data ? <StoreBanner banner={banner.data} orderingEnabled={shopOptions.data?.orderingEnabled === true} deliveryEnabled={shopOptions.data?.deliveryEnabled === true} onlinePaymentEnabled={shopOptions.data?.onlinePaymentAvailable === true} /> : null}
      </Show>
    </Stack>
  )
  //#endregion
}
