import { Clock, ExternalLink, MapPin, Phone } from '@app/components/icons/fontAwesome'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PrimaryCard } from '@app/components/ui'
import { openInNewTab } from '@app/utilities/openInNewTab'
import type { StoreCatalogBanner } from '../../types/VirtualStore.types'
import { storeHoursLines, todaysHoursText } from '../../utils/virtualStoreUtils'

/** The note every member page shows while ordering is not available: the store only informs. */
export const STORE_IN_PERSON_NOTE = 'Online Ordering Is Not Available Yet. You Can Browse The Items Of The Parish Store Here.'

/** The note shown while the parish takes member orders and online card payment. */
export const STORE_ONLINE_PAYMENT_NOTE = 'Members Can Order Items Online, Pay By Card, And Collect Them At The Parish Store.'

/** The note shown while the parish takes orders and card payment and delivers them too. */
export const STORE_ONLINE_PAYMENT_DELIVERY_NOTE = 'Members Can Order Items Online And Pay By Card, Then Collect Them At The Parish Store Or Have Them Delivered.'

/** The note for the store: orders are taken online and paid by card only, so ordering counts only while online payment is on; delivery is added while it is on. */
export const storePurchaseNote = (orderingEnabled: boolean, deliveryEnabled = false, onlinePaymentEnabled = false): string => {
  if (!orderingEnabled || !onlinePaymentEnabled) return STORE_IN_PERSON_NOTE
  return deliveryEnabled ? STORE_ONLINE_PAYMENT_DELIVERY_NOTE : STORE_ONLINE_PAYMENT_NOTE
}

/** The title of the note: Online Ordering Not Available Yet, or Order Online And Collect, with delivery when it is on. */
export const storePurchaseNoteTitle = (orderingEnabled: boolean, deliveryEnabled = false, onlinePaymentEnabled = false): string => {
  if (!orderingEnabled || !onlinePaymentEnabled) return 'Online Ordering Not Available Yet'
  return deliveryEnabled ? 'Order Online, Collect Or Delivery' : 'Order Online And Collect'
}

export interface StoreBannerProps {
  banner: StoreCatalogBanner
  /** True while members can place orders: the note changes from in person only to reserve and collect. */
  orderingEnabled?: boolean
  /** True while the parish also delivers orders: the note says so. */
  deliveryEnabled?: boolean
  /** True while the parish also takes online card payment: the note says so. */
  onlinePaymentEnabled?: boolean
}

/** The top of the member page: the store name, today's hours and the hours of the week, the location and the contact, the temporary notice and the in-person note. */
export function StoreBanner({ banner, orderingEnabled = false, deliveryEnabled = false, onlinePaymentEnabled = false }: StoreBannerProps) {
  //#region Render
  return (
    <PrimaryCard id="cardStoreBanner" title={banner.storeName} description={todaysHoursText(banner)}>
      <Stack gap={5}>
        <Show when={banner.noticeText}>
          <Alert tone="warning" title="Notice">{banner.noticeText}</Alert>
        </Show>
        <Show when={banner.about}>
          <Text id="txtStoreAbout">{banner.about}</Text>
        </Show>
        <Grid cols={3} gap={6}>
          <Row gap={3} align="start">
            <Icon as={Clock} />
            <Stack gap={1}>
              <Text size="xs" tone="muted" weight="semibold">Opening Hours</Text>
              {storeHoursLines(banner.hours).map((line, index) => (
                <Text key={line} id={`txtStoreHours${String(index + 1)}`}>{line}</Text>
              ))}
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
                <Text id="txtStoreLocation">{banner.location}</Text>
                <Show when={banner.mapLink}>
                  <Button id="btnStoreMapLink" variant="outline" size="sm" startIcon={<Icon as={ExternalLink} />} onClick={() => { openInNewTab(banner.mapLink ?? '') }}>Open Map</Button>
                </Show>
              </Stack>
            </Row>
          </Show>
          <Show when={banner.contactPhone ?? banner.contactEmail}>
            <Row gap={3} align="start">
              <Icon as={Phone} />
              <Stack gap={1}>
                <Text size="xs" tone="muted" weight="semibold">Contact</Text>
                <Show when={banner.contactPhone}>
                  <Text id="txtStorePhone">{banner.contactPhone}</Text>
                </Show>
                <Show when={banner.contactEmail}>
                  <Text id="txtStoreEmail" breakWords>{banner.contactEmail}</Text>
                </Show>
              </Stack>
            </Row>
          </Show>
        </Grid>
        <Alert tone="info" title={storePurchaseNoteTitle(orderingEnabled, deliveryEnabled, onlinePaymentEnabled)}>{storePurchaseNote(orderingEnabled, deliveryEnabled, onlinePaymentEnabled)}</Alert>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
