import { Navigate, useLocation } from 'react-router-dom'
import { BookMarked, History } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, IdentityCard, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import { usePetition } from '../hooks/useMilestones'
import { MILESTONES_PATHS, PETITION_TONE } from '../utils/milestonesUtils'
import { ChecksCard } from './partials/ChecksCard'
import { DecisionCard } from './partials/DecisionCard'
import { VotesCard } from './partials/VotesCard'

const PAGE_TITLE = 'Petition Details'

/**
 * One milestone petition: the letter, the canonical checks with the documents, the votes of the formation team, the Admin's recommendation and Send To
 * Sponsor, the sponsor's decision and the ceremony. Decision buttons need the Formation Decisions group.
 */
export default function PetitionDetailsPage() {
  //#region Hooks
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data: petition, isLoading, error } = usePetition(id)
  //#endregion

  //#region Render
  if (!id) return <Navigate to={MILESTONES_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={petition ? `${petition.milestone} · ${petition.seminarian}` : PAGE_TITLE}
        breadcrumbs={[{ label: 'Milestones', to: MILESTONES_PATHS.list }, { label: PAGE_TITLE }]}
        actions={petition && !petition.canDecide ? <Badge tone="neutral">Decisions Need Formation Decisions</Badge> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {petition ? (
        <>
          <IdentityCard
            id="cardPetition"
            title={petition.seminarian}
            subtitle={`Petition for ${petition.milestone}`}
            icon={<Icon as={BookMarked} size="lg" />}
            facts={[{ label: 'Sponsor', value: `${petition.sponsor} (${petition.sponsorType})` }, { label: 'Petition Date', value: formatDate(petition.petitionDate) }, { label: 'Planned Date', value: formatDate(petition.plannedDate) }]}
            aside={<Badge tone={PETITION_TONE[petition.status]} dot>{petition.status}</Badge>}
          />
          <Grid cols="2-1">
            <Stack gap={4}>
              <PrimaryCard id="cardPetitionLetter" title="Petition Letter" description="Written by the seminarian; read only.">
                <Stack gap={3}>
                  <Text>{petition.letter}</Text>
                  <Grid cols={2}>
                    <Fact id="txtPetitionDate" label="Petition Date" value={formatDate(petition.petitionDate)} />
                    <Fact id="txtPlannedDate" label="Planned Date" value={formatDate(petition.plannedDate)} />
                  </Grid>
                </Stack>
              </PrimaryCard>
              <ChecksCard petition={petition} />
              <DecisionCard petition={petition} />
            </Stack>
            <Stack gap={4}>
              <VotesCard petition={petition} />
              <PrimaryCard id="cardPetitionActivity" title="Activity" actions={<Icon as={History} />}>
                <Stack gap={3}>
                  <Show when={petition.activity.length === 0}><Text tone="muted">No activity yet.</Text></Show>
                  {[...petition.activity].reverse().map((entry) => (
                    <Stack key={`${entry.at}${entry.text}`} gap={0}>
                      <Text>{entry.text}</Text>
                      <Text size="xs" tone="muted">{entry.by} · {formatDateTimeMedium(entry.at)}</Text>
                    </Stack>
                  ))}
                </Stack>
              </PrimaryCard>
            </Stack>
          </Grid>
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}
