import { Navigate, useLocation } from 'react-router-dom'
import { BookMarked, History } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, IdentityCard, PageHeader, PagePanel, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import { usePetition } from '../hooks/useMilestones'
import { MILESTONES_PATHS, milestoneName, petitionTone, sponsorTypeName, statusName } from '../utils/milestonesUtils'
import { ChecksCard } from './partials/ChecksCard'
import { DecisionCard } from './partials/DecisionCard'
import { VotesCard } from './partials/VotesCard'

const PAGE_TITLE = 'Petition Details'

/**
 * One milestone petition: the letter, the canonical checks with the facts they need, the votes of the formation team, the Admin's recommendation and
 * Send To Sponsor, the sponsor's decision and the ceremony. Decision buttons need the Formation Decisions group.
 */
export default function PetitionDetailsPage() {
  //#region Hooks
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data, isLoading, error } = usePetition(id)
  //#endregion

  //#region Render
  if (!id) return <Navigate to={MILESTONES_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const petition = data?.petition ?? null
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={petition ? `${milestoneName(petition.milestone)} · ${petition.seminarianName}` : PAGE_TITLE}
        breadcrumbs={[{ label: 'Milestones', to: MILESTONES_PATHS.list }, { label: PAGE_TITLE }]}
        actions={petition && !petition.canDecide ? <Badge tone="neutral">Decisions Need Formation Decisions</Badge> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {data && petition ? (
        <>
          <PagePanel>
            <IdentityCard
              id="cardPetition"
              title={petition.seminarianName}
              subtitle={`Petition for ${milestoneName(petition.milestone)}`}
              icon={<Icon as={BookMarked} size="lg" />}
              facts={[
                { label: 'Sponsor', value: `${petition.sponsorName ?? '-'} (${sponsorTypeName(petition)})` },
                { label: 'Petition Date', value: formatDate(petition.petitionDate) },
                { label: 'Planned Date', value: formatDate(petition.plannedDate) },
              ]}
              aside={<Badge tone={petitionTone(petition.status)} dot>{statusName(petition.status)}</Badge>}
            />
            <Grid cols="2-1">
              <Stack gap={4}>
                <SecondaryCard id="cardPetitionLetter" title="Petition Letter" description="Written by the seminarian; read only.">
                  <Stack gap={3}>
                    <Fact id="txtPetitionLetter" label="Letter" value={petition.petitionLetter} multiline />
                    <Grid cols={2}>
                      <Fact id="txtPetitionDate" label="Petition Date" value={formatDate(petition.petitionDate)} />
                      <Fact id="txtPlannedDate" label="Planned Date" value={formatDate(petition.plannedDate)} />
                    </Grid>
                  </Stack>
                </SecondaryCard>
                <ChecksCard petition={petition} checks={data.checks} />
                <DecisionCard petition={petition} checks={data.checks} />
              </Stack>
              <Stack gap={4}>
                <VotesCard petition={petition} votes={data.votes} />
                <SecondaryCard id="cardPetitionActivity" title="Activity" actions={<Icon as={History} />}>
                  <Stack gap={3}>
                    <Show when={data.history.length === 0}><Text tone="muted">No activity yet.</Text></Show>
                    {data.history.map((entry) => (
                      <Stack key={`${entry.at}${entry.text ?? ''}`} gap={0}>
                        <Text>{entry.text ?? '-'}</Text>
                        <Text size="xs" tone="muted">{entry.by ?? '-'} · {formatDateTimeMedium(entry.at)}</Text>
                      </Stack>
                    ))}
                  </Stack>
                </SecondaryCard>
              </Stack>
            </Grid>
          </PagePanel>
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}
