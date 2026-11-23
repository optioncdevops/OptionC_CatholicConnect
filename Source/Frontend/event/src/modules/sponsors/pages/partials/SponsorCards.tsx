import { Eye, Pencil, Trash2 } from 'lucide-react'
import { Grid, Row, Stack, Text } from '@app/components/layout'
import { Badge, Icon, IconButton, TertiaryCard } from '@app/components/ui'
import { useEventCurrency } from '@modules/event-context'
import { SponsorLogoTile } from '../../components/SponsorLogo'
import type { Sponsor } from '../../types/Sponsor.types'
import { donationLabel, donationText, sponsorshipLabel } from '../../utils/sponsorUtils'

export interface SponsorCardsProps {
  eventId: number
  items: readonly Sponsor[]
  /** False for a Read Only role, a Completed event or a switched-off module: the actions are View only. */
  canChange: boolean
  onEdit: (sponsor: Sponsor) => void
  onDelete: (sponsor: Sponsor) => void
}

/** The sponsors as cards, like the legacy page: the logo large, the name, the type of sponsorship and the donation, then View or Edit and Delete. */
export function SponsorCards({ eventId, items, canChange, onEdit, onDelete }: SponsorCardsProps) {
  const currency = useEventCurrency(eventId)
  //#region Render
  return (
    <Grid cols={4}>
      {items.map((sponsor) => {
        const key = String(sponsor.id)
        return (
          <TertiaryCard key={sponsor.id} id={`cardSponsor${key}`}>
            <Stack gap={3}>
              <SponsorLogoTile eventId={eventId} sponsor={sponsor} />
              <Text id={`txtSponsor${key}Name`} weight="semibold">{sponsor.name}</Text>
              <Row wrap gap={2}>
                <Badge tone="primary">{sponsorshipLabel(sponsor)}</Badge>
                <Text id={`txtSponsor${key}Donation`} size="sm" tone="muted">{`${donationLabel(sponsor)}: ${donationText(sponsor, currency)}`}</Text>
              </Row>
              <Row gap={1}>
                <IconButton id={`ibtnEditSponsor${key}`} label={canChange ? 'Edit' : 'View'} icon={<Icon as={canChange ? Pencil : Eye} />} onClick={() => { onEdit(sponsor) }} />
                {canChange && <IconButton id={`ibtnDeleteSponsor${key}`} label="Delete" tone="danger" icon={<Icon as={Trash2} />} onClick={() => { onDelete(sponsor) }} />}
              </Row>
            </Stack>
          </TertiaryCard>
        )
      })}
    </Grid>
  )
  //#endregion
}
