import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, PageSpinner, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { StepTrack } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { useMyFormation } from '../hooks/useMyPortal'
import { religiousSteps, stageSteps } from '../utils/myPortalUtils'
import { ConsentCard } from './partials/ConsentCard'
import { InternshipLogCard } from './partials/InternshipLogCard'
import { PetitionsCard } from './partials/PetitionsCard'

const PAGE_TITLE = 'My Formation'

/** His stage in formation and its history, the congregation's path when he is religious, his internship log, his petitions and the consent form. */
export default function MyFormationPage() {
  //#region Hooks
  const { data, isLoading, error } = useMyFormation()
  //#endregion

  //#region Render
  if (isLoading) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {data ? (
        <>
          <PrimaryCard id="cardMyStages" title="Stage Timeline" description={`${data.stage} · ${data.yearLevel}`}>
            <Stack gap={4}>
              <Show when={data.stage !== 'Minor Seminary Pathway'} fallback={<Badge tone="info">Minor Seminary Pathway</Badge>}>
                <StepTrack id="trackMyStages" label="Formation Stages" steps={stageSteps(data)} />
              </Show>
              <Stack gap={2}>
                {[...data.history].reverse().map((entry) => (
                  <Row key={`${entry.stage}${entry.start}`} justify="between" gap={3} wrap>
                    <Stack gap={0}>
                      <Text weight={entry.end ? 'normal' : 'semibold'}>{entry.stage} · {entry.yearLevel}</Text>
                      <Text size="xs" tone="muted">{formatDate(entry.start)} To {entry.end ? formatDate(entry.end) : 'Now'}</Text>
                    </Stack>
                    <Show when={!entry.end}><Badge tone="primary" dot>Current</Badge></Show>
                  </Row>
                ))}
              </Stack>
              <Show when={data.religiousPath}>
                <SecondaryCard id="cardReligiousPath" title={`Religious Formation (${data.congregation ?? 'Congregation'})`} description="Managed by the congregation; read only here.">
                  <StepTrack id="trackReligiousPath" label="Religious Formation" steps={religiousSteps(data)} />
                </SecondaryCard>
              </Show>
            </Stack>
          </PrimaryCard>
          <InternshipLogCard placement={data.placement} />
          <Grid cols={2}>
            <PetitionsCard formation={data} />
            <ConsentCard formation={data} />
          </Grid>
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}
