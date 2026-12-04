import { ArrowLeft, Pencil } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUsDateTime, formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCatalogBanner, useStoreItem } from '../hooks/useVirtualStore'
import { STORE_PATHS, priceText, quantityText, storeIdFromState } from '../utils/virtualStoreUtils'
import { STORE_PUBLISH_STATUS } from '../validators/VirtualStore.validator'
import { StoreItemHistoryCard } from './partials/StoreItemHistoryCard'
import { StoreItemImageTile } from './partials/StoreItemImageTile'
import { StoreAvailabilityBadge, StorePublishBadge } from './partials/StoreStatusBadges'

const PAGE_TITLE = 'Item Details'

/**
 * The Item Details page of the staff (`/store-item-details`, the id in `location.state`): every photo, the category, code, description, quantity, price, availability and
 * status of one item of any status (the member page `/store-item` shows only a published item), with its History beneath and an Edit Item button for a Read/Write role.
 */
export default function StoreItemStaffDetailsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = storeIdFromState(state)
  const access = useFeatureAccess(STORE_PATHS.list)
  const item = useStoreItem(id)
  const banner = useCatalogBanner()
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={STORE_PATHS.list} replace />
  if (item.isLoading) return <PageSpinner />

  const back = <Button id="btnBackToStoreItems" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(STORE_PATHS.list, { state: { tab: 'items' } }) }}>Back</Button>
  if (item.error || !item.data)
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(item.error)}</Alert>
      </Stack>
    )

  const detail = item.data
  const currency = banner.data?.currency ?? null
  const archived = detail.publishStatus === STORE_PUBLISH_STATUS.archived
  const images = [...detail.images.filter((image) => image.isMain), ...detail.images.filter((image) => !image.isMain)]
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={(
          <Row gap={2}>
            {back}
            <Show when={access.canWrite && !archived}>
              <Button id="btnEditStoreItem" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate('/edit-store-item', { state: { id: detail.id } }) }}>Edit Item</Button>
            </Show>
          </Row>
        )}
      />
      <PrimaryCard id="cardStoreItemStaffDetails" title={detail.name} description={detail.categoryName}>
        <Grid cols={2} gap={6}>
          <Stack gap={4}>
            <Show when={images.length > 0}>
              <Grid cols={images.length > 1 ? 2 : 1}>
                {images.map((image) => (
                  <StoreItemImageTile key={image.id} itemId={detail.id} imageId={image.id} name={detail.name} scope="staff" aspect="square" />
                ))}
              </Grid>
            </Show>
            <Show when={images.length === 0}>
              <StoreItemImageTile itemId={detail.id} imageId={null} name={detail.name} scope="staff" aspect="square" />
            </Show>
          </Stack>
          <Stack gap={4}>
            <Row gap={2} wrap>
              <StoreAvailabilityBadge availabilityId={detail.availabilityId} />
              <StorePublishBadge publishStatus={detail.publishStatus} />
            </Row>
            <Show when={detail.code}>
              <Text id="txtStoreItemStaffCode" size="xs" tone="subtle">{`Item Code: ${detail.code ?? ''}`}</Text>
            </Show>
            <Show when={detail.fullDescription}>
              <Text id="txtStoreItemStaffDescription">{detail.fullDescription}</Text>
            </Show>
            <Text id="txtStoreItemStaffQuantity">{`Quantity Available: ${quantityText(detail.quantity, detail.unitName)}`}</Text>
            <Show when={detail.lowStockLevel !== null}>
              <Text id="txtStoreItemStaffLowStock">{`Low Stock Level: ${String(detail.lowStockLevel)}`}</Text>
            </Show>
            <Text id="txtStoreItemStaffPrice" weight="semibold">{detail.price === null ? 'No Price' : priceText(detail.price, currency, detail.priceNote)}</Text>
            <Text id="txtStoreItemStaffUpdated" size="xs" tone="subtle">{`Last Updated ${formatUsDateTime(detail.lastUpdated)}`}</Text>
            <Text id="txtStoreItemStaffCreated" size="xs" tone="subtle">{`Created ${formatUtcDateTime(detail.createdAt)}`}</Text>
          </Stack>
        </Grid>
      </PrimaryCard>
      <StoreItemHistoryCard itemId={detail.id} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
