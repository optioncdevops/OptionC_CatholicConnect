import { ExternalLink } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PrimaryCard } from '@app/components/ui'
import { openInNewTab } from '@app/utilities/openInNewTab'
import type { StoreCatalogBanner } from '../../types/VirtualStore.types'
import { STORE_WEEKDAYS, hoursText, todaysHoursText } from '../../utils/virtualStoreUtils'

/** The note every member page shows: the store only informs, nothing is bought online. */
export const STORE_IN_PERSON_NOTE = 'Items Are Available For Purchase In Person At The Parish Store Only.'

export interface StoreBannerProps {
  banner: StoreCatalogBanner
}

/** The top of the member page: the store name, today's hours and the hours of the week, the location and the contact, the temporary notice and the in-person note. */
export function StoreBanner({ banner }: StoreBannerProps) {
  //#region Render
  return (
    <PrimaryCard id="cardStoreBanner" title={banner.storeName} description={todaysHoursText(banner)}>
      <Stack gap={4}>
        <Alert tone="info" title="In Person Only">{STORE_IN_PERSON_NOTE}</Alert>
        <Show when={banner.noticeText}>
          <Alert tone="warning" title="Notice">{banner.noticeText}</Alert>
        </Show>
        <Show when={banner.about}>
          <Text id="txtStoreAbout">{banner.about}</Text>
        </Show>
        <Row gap={6} wrap align="start">
          <Show when={banner.location}>
            <Stack gap={1}>
              <Text size="xs" tone="muted" weight="semibold">Location</Text>
              <Text id="txtStoreLocation">{banner.location}</Text>
              <Show when={banner.mapLink}>
                <Button id="btnStoreMapLink" variant="outline" size="sm" startIcon={<Icon as={ExternalLink} />} onClick={() => { openInNewTab(banner.mapLink ?? '') }}>Open Map</Button>
              </Show>
            </Stack>
          </Show>
          <Show when={banner.contactPhone ?? banner.contactEmail}>
            <Stack gap={1}>
              <Text size="xs" tone="muted" weight="semibold">Contact</Text>
              <Show when={banner.contactPhone}>
                <Text id="txtStorePhone">{banner.contactPhone}</Text>
              </Show>
              <Show when={banner.contactEmail}>
                <Text id="txtStoreEmail" breakWords>{banner.contactEmail}</Text>
              </Show>
            </Stack>
          </Show>
          <Stack gap={1}>
            <Text size="xs" tone="muted" weight="semibold">Opening Hours</Text>
            {STORE_WEEKDAYS.map((day, index) => (
              <Text key={day} id={`txtStoreHours${String(index + 1)}`}>{`${day}: ${hoursText(banner.hours.find((hour) => hour.dayOfWeek === index + 1))}`}</Text>
            ))}
            <Show when={banner.hoursNote}>
              <Text tone="muted">{banner.hoursNote}</Text>
            </Show>
          </Stack>
        </Row>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
