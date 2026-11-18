import { Row, Stack, Text } from '@app/components/layout'
import { Avatar } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useCardSpeakerPhoto, useCardSponsorLogo } from '../../hooks/useDashboard'
import type { DashboardCardSpeaker, DashboardCardSponsor } from '../../types/Dashboard.types'

/** A sponsor under an event card: its logo (fetched as a blob, the image needs the bearer token), else the initials of its name, then the name. */
export function DashboardSponsorTile({ sponsor }: { sponsor: DashboardCardSponsor }) {
  //#region Hooks
  const file = useCardSponsorLogo(sponsor.eventId, sponsor.id, sponsor.logoFileName)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return (
    <Row gap={2}>
      <Avatar name={sponsor.name} src={url} size="sm" />
      <Text id={`txtDashboardSponsor${String(sponsor.eventId)}x${String(sponsor.id)}`} size="sm">{sponsor.name}</Text>
    </Row>
  )
  //#endregion
}

/** A speaker under an event card: the photo (or the initials), the name and the e-mail address. */
export function DashboardSpeakerTile({ speaker }: { speaker: DashboardCardSpeaker }) {
  //#region Hooks
  const file = useCardSpeakerPhoto(speaker.eventId, speaker.id, speaker.logoFileName)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return (
    <Row gap={2}>
      <Avatar name={speaker.name} src={url} size="sm" />
      <Stack gap={0}>
        <Text id={`txtDashboardSpeaker${String(speaker.eventId)}x${String(speaker.id)}`} size="sm" weight="semibold">{speaker.name}</Text>
        <Text size="sm" tone="muted">{speaker.email}</Text>
      </Stack>
    </Row>
  )
  //#endregion
}
