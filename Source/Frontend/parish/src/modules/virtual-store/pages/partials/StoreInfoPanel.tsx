import { Clock, ExternalLink, Mail, MapPin, Phone } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, PrimaryCard } from '@app/components/ui'
import { openInNewTab } from '@app/utilities/openInNewTab'
import type { StoreCatalogBanner } from '../../types/VirtualStore.types'
import { storeHoursLines } from '../../utils/virtualStoreUtils'

/** The note of the panel while ordering is not available: the store only informs. */
export const STORE_PURCHASE_NOTE = 'You can browse the items of the parish store here. Online ordering and payment are not available yet.'

/** The note of the panel while the parish takes online orders paid by card. */
export const STORE_ONLINE_PAYMENT_PANEL_NOTE = 'Add items to your cart and pay securely by card online. We hold your items for you while you pay, then you collect them from the parish.'

/** The note of the panel while the parish also delivers orders. */
export const STORE_ONLINE_PAYMENT_DELIVERY_PANEL_NOTE = 'Add items to your cart and pay securely by card online. Choose to collect your order at the parish store or to have it delivered.'

export interface StoreInfoPanelProps {
  banner: StoreCatalogBanner
  /** True while the parish takes member orders (reserve and collect): the panel then explains that instead of saying purchases are in person only. */
  orderingEnabled?: boolean
  /** True while the parish also delivers orders: the panel then explains pickup or delivery. */
  deliveryEnabled?: boolean
  /** True while the parish also takes online card payment: the panel then explains paying online. */
  onlinePaymentEnabled?: boolean
}

/** The title of the note panel for the way the store works now: orders are taken online and paid by card, so ordering counts only while online payment is on. */
const panelTitle = (orderingEnabled: boolean, deliveryEnabled: boolean, onlinePaymentEnabled: boolean): string => {
  if (!orderingEnabled || !onlinePaymentEnabled) return 'Online Ordering Not Available Yet'
  return deliveryEnabled ? 'Order Online, Collect Or Delivery' : 'Order Online And Collect'
}

/** The text of the note panel for the way the store works now. */
const panelNote = (orderingEnabled: boolean, deliveryEnabled: boolean, onlinePaymentEnabled: boolean): string => {
  if (!orderingEnabled || !onlinePaymentEnabled) return STORE_PURCHASE_NOTE
  return deliveryEnabled ? STORE_ONLINE_PAYMENT_DELIVERY_PANEL_NOTE : STORE_ONLINE_PAYMENT_PANEL_NOTE
}

/** The side of the member page: Our Parish Store (the hours of the week, the location, the phone and the e-mail) and the note on how members order. */
export function StoreInfoPanel({ banner, orderingEnabled = false, deliveryEnabled = false, onlinePaymentEnabled = false }: StoreInfoPanelProps) {
  //#region Render
  const hoursLines = storeHoursLines(banner.hours)
  return (
    <Stack gap={4}>
      <PrimaryCard id="cardOurParishStore" title="Our Parish Store" description="Visit our parish store to see these items.">
        <Stack gap={4}>
          <Row gap={3} align="start">
            <Icon as={Clock} />
            <Stack gap={1}>
              <Text size="xs" tone="muted" weight="semibold">Store Hours</Text>
              {hoursLines.map((line, index) => <Text key={line} id={`txtStorePanelHours${String(index + 1)}`}>{line}</Text>)}
              <Show when={banner.hoursNote}>
                <Text tone="muted">{banner.hoursNote}</Text>
              </Show>
            </Stack>
          </Row>
          <Show when={banner.location}>
            <Row gap={3} align="start">
              <Icon as={MapPin} />
              <Stack gap={1}>
                <Text size="xs" tone="muted" weight="semibold">Location</Text>
                <Text id="txtStorePanelLocation">{banner.location}</Text>
                <Show when={banner.mapLink}>
                  <Button id="btnStorePanelMapLink" variant="outline" size="sm" startIcon={<Icon as={ExternalLink} />} onClick={() => { openInNewTab(banner.mapLink ?? '') }}>Open Map</Button>
                </Show>
              </Stack>
            </Row>
          </Show>
          <Show when={banner.contactPhone}>
            <Row gap={3} align="start">
              <Icon as={Phone} />
              <Stack gap={1}>
                <Text size="xs" tone="muted" weight="semibold">Contact</Text>
                <Text id="txtStorePanelPhone">{banner.contactPhone}</Text>
              </Stack>
            </Row>
          </Show>
          <Show when={banner.contactEmail}>
            <Row gap={3} align="start">
              <Icon as={Mail} />
              <Stack gap={1}>
                <Text size="xs" tone="muted" weight="semibold">Email</Text>
                <Text id="txtStorePanelEmail" breakWords>{banner.contactEmail}</Text>
              </Stack>
            </Row>
          </Show>
        </Stack>
      </PrimaryCard>
      <PrimaryCard id="cardPurchaseInPersonOnly" title={panelTitle(orderingEnabled, deliveryEnabled, onlinePaymentEnabled)}>
        <Text id="txtStorePurchaseNote">{panelNote(orderingEnabled, deliveryEnabled, onlinePaymentEnabled)}</Text>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
