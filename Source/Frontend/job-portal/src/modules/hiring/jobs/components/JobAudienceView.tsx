import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, PrimaryCard, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { AudienceView } from '../types/Job.types'

export interface JobAudienceViewProps {
  /** The prefix of the ids (`jobDetails`, `jobPreview`), so the view can sit on two pages without clashing ids. */
  idPrefix: string
  view: AudienceView
  /** `primary` on a page (the default); `secondary` inside a card of the page (the Preview step). */
  level?: 'primary' | 'secondary'
}

/** The Groups line of a job that is not limited to groups (JP8 D8-16). */
const NO_GROUPS = 'Anyone In These Places'

/**
 * Who can see a job, read only: Everyone, or the chosen places with their kind (Diocese, Deanery, Parish) and the place they belong to, whether the job is
 * also open to people who want to work there, and the Groups line (JP8: the chosen groups, or "Anyone In These Places"). Used by Job Details and the Preview
 * step of the job form.
 */
export function JobAudienceView({ idPrefix, view, level = 'primary' }: JobAudienceViewProps) {
  //#region Render
  const prefix = toPascalCase(idPrefix)
  const SectionCard = level === 'primary' ? PrimaryCard : SecondaryCard
  const PlaceCard = level === 'primary' ? SecondaryCard : TertiaryCard
  return (
    <SectionCard id={`card${prefix}Audience`} title="Who Can See It">
      <Stack gap={4}>
        <Grid cols={2}>
          <Fact id={`txt${prefix}AudienceScope`} label="Who Can See It" value={view.everyone ? 'Everyone' : 'Chosen Places'} />
          <Fact id={`txt${prefix}OpenToMovers`} label="Also Open To People Who Want To Work Here" value={view.openToMovers ? 'Yes' : 'No'} />
          <Fact id={`txt${prefix}AudienceGroups`} label="Groups" value={view.groups === '' ? NO_GROUPS : view.groups} />
        </Grid>
        <Show when={!view.everyone}>
          <Show when={view.places.length > 0} fallback={<Text id={`txt${prefix}NoAudience`} tone="muted">No places chosen yet. The job cannot be published until it has an audience.</Text>}>
            <Stack gap={2}>
              {view.places.map((place) => (
                <PlaceCard key={place.key} id={`card${prefix}AudiencePlace${place.key}`} title={place.name} actions={<Row gap={2}><Badge tone="primary">{place.kindName}</Badge></Row>}>
                  <Show when={place.parentName}>
                    <Text id={`txt${prefix}AudiencePlace${place.key}Parent`} tone="muted" breakWords>{place.parentName}</Text>
                  </Show>
                </PlaceCard>
              ))}
            </Stack>
          </Show>
        </Show>
      </Stack>
    </SectionCard>
  )
  //#endregion
}
