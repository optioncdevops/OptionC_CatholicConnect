import { Eye, Pencil, Trash2 } from 'lucide-react'
import { Grid, Row, Stack, Text } from '@app/components/layout'
import { Icon, IconButton, TertiaryCard } from '@app/components/ui'
import { SpeakerLogoTile } from '../../components/SpeakerLogo'
import type { Speaker } from '../../types/Speaker.types'
import { profileExcerpt, speakerName } from '../../utils/speakerUtils'

export interface SpeakerCardsProps {
  eventId: number
  items: readonly Speaker[]
  /** False for a Read Only role, a Completed event or a switched-off module: the actions are View only. */
  canChange: boolean
  onEdit: (speaker: Speaker) => void
  onDelete: (speaker: Speaker) => void
}

/** The speakers as cards, like the legacy page: the photo large, the name, the job title and organization, the email and a short profile, then View or Edit and Delete. */
export function SpeakerCards({ eventId, items, canChange, onEdit, onDelete }: SpeakerCardsProps) {
  //#region Render
  return (
    <Grid cols={4}>
      {items.map((speaker) => {
        const key = String(speaker.id)
        return (
          <TertiaryCard key={speaker.id} id={`cardSpeaker${key}`}>
            <Stack gap={3}>
              <SpeakerLogoTile eventId={eventId} speaker={speaker} />
              <Text id={`txtSpeaker${key}Name`} weight="semibold">{speakerName(speaker)}</Text>
              <Text id={`txtSpeaker${key}Role`} size="sm" tone="muted">{[speaker.jobTitle, speaker.organization].filter(Boolean).join(', ')}</Text>
              <Text id={`txtSpeaker${key}Email`} size="sm" tone="muted" breakWords>{speaker.email}</Text>
              {speaker.profile && <Text id={`txtSpeaker${key}Profile`} size="sm">{profileExcerpt(speaker.profile)}</Text>}
              <Row gap={1}>
                <IconButton id={`ibtnEditSpeaker${key}`} label={canChange ? 'Edit' : 'View'} icon={<Icon as={canChange ? Pencil : Eye} />} onClick={() => { onEdit(speaker) }} />
                {canChange && <IconButton id={`ibtnDeleteSpeaker${key}`} label="Delete" tone="danger" icon={<Icon as={Trash2} />} onClick={() => { onDelete(speaker) }} />}
              </Row>
            </Stack>
          </TertiaryCard>
        )
      })}
    </Grid>
  )
  //#endregion
}
