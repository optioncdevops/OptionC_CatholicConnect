import { Eye, Pencil } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Card, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { MyMinistryCard } from '../../types/MyMinistry.types'
import { myMinistryKind } from '../../utils/myMinistryUtils'

/**
 * One card of the Groups page (legacy card of `MinistriesGroups`): the kind, the status, the name, the user's roles, the description and the counts; View
 * opens the read-only detail; Edit opens the ministry form only for a role with the write right on that kind and an active ministry (the form checks again).
 */
export function MyMinistryCardView({ card }: { card: MyMinistryCard }) {
  //#region Hooks
  const navigate = useNavigate()
  const kind = myMinistryKind(card.kind)
  const access = useFeatureAccess(kind.listPath)
  //#endregion

  //#region Render
  return (
    <Card
      title={card.name}
      description={card.myRoles ? `${kind.label} · ${card.myRoles}` : kind.label}
      actions={<Badge tone={card.isActive ? 'success' : 'danger'} dot>{card.isActive ? 'Active' : 'Inactive'}</Badge>}
      footer={
        <Row gap={2} justify="end">
          <Button id={`btnViewGroup${String(card.id)}`} variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { void navigate('/ministry-group', { state: { ministryId: card.id } }) }}>View</Button>
          <Show when={access.canWrite && card.isActive}>
            <Button id={`btnEditGroup${String(card.id)}`} startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(kind.editPath, { state: { id: card.id } }) }}>Edit</Button>
          </Show>
        </Row>
      }
    >
      <Stack gap={4}>
        <Text tone="muted">{card.description ?? 'No description.'}</Text>
        <Grid cols={3} gap={3}>
          <Fact id={`txtGroupMembers${String(card.id)}`} label="Members" value={card.memberCount} />
          <Fact id={`txtGroupActivities${String(card.id)}`} label="Activities" value={card.activityCount} />
          <Fact id={`txtGroupMeetings${String(card.id)}`} label="Meetings" value={card.meetingCount} />
        </Grid>
      </Stack>
    </Card>
  )
  //#endregion
}
