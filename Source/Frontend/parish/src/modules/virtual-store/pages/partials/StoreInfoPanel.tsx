import { Clock, ExternalLink, Mail, MapPin, Phone } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, PrimaryCard } from '@app/components/ui'
import { openInNewTab } from '@app/utilities/openInNewTab'
import type { StoreCatalogBanner } from '../../types/VirtualStore.types'
import { storeHoursLines } from '../../utils/virtualStoreUtils'

/** The note of the Purchase In Person Only panel: the store informs, nothing is bought online. */
export const STORE_PURCHASE_NOTE = 'This is a virtual catalogue to help you view items available at our Parish Store. All purchases must be made in person at the parish store during store hours.'

export interface StoreInfoPanelProps {
  banner: StoreCatalogBanner
}

/** The side of the member page: Our Parish Store (the hours of the week, the location, the phone and the e-mail) and the Purchase In Person Only note. */
export function StoreInfoPanel({ banner }: StoreInfoPanelProps) {
  //#region Render
  const hoursLines = storeHoursLines(banner.hours)
  return (
    <Stack gap={4}>
      <PrimaryCard id="cardOurParishStore" title="Our Parish Store" description="Visit our physical store to see and purchase these items.">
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
      <PrimaryCard id="cardPurchaseInPersonOnly" title="Purchase In Person Only">
        <Text id="txtStorePurchaseNote">{STORE_PURCHASE_NOTE}</Text>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
